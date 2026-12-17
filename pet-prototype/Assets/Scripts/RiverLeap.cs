using UnityEngine;
using static PetProto.PetRiver;

namespace PetProto
{
    public sealed partial class PetGame
    {
        const string LeapPrompt = "E \u84c4\u529b\u8df3\u8e8d";
        const float LongLeap = 1.15f;
        bool aimingLeap, missedStone;
        float leapHold, leapTime, leapDuration;
        int launch, destination, crossingDirection = 1;
        Vector3 leapFrom, leapTo;
        bool InFlight => leapDuration>0;

        static int StoneAt(Vector3 position)
        {
            for(int i=0;i<Stones.Length;i++)
            {
                var offset = position - Stones[i];
                if(Mathf.Abs(offset.y)<.36f && Mathf.Abs(offset.x)<.91f && Mathf.Abs(offset.z)<1f) return i;
            }
            return -1;
        }

        bool OnBrazierShelf(int which, Vector3 feet)
        {
            return !InFlight && StoneAt(Lc(feet)) == (which==0 ? LowTorch : HighTorch)
                && (which==0 || riverFires[0].Lit);
        }

        bool AimRiverLeap(PetInput input,bool free,float dt)
        {
            if(!RiverOn || FireActLock || InFlight || RiverTravelling) return false;
            var feet = Player.transform.position;
            int site = aimingLeap ? launch : StoneAt(Lc(feet));
            if(site<0 || site==HighTorch || (site==LowTorch && !riverFires[0].Lit)) return false;
            if(site>=Pier && journey!=Journey.Climb) return false;
            if(site==0) crossingDirection=1;
            if(site==EastBank) crossingDirection=-1;
            Prompt=LeapPrompt;
            promptAt=feet+Vector3.up*(Trio.Height+.38f);
            if(input.Grab && free && Player.Controller.isGrounded)
            {
                if(!Trio.AllTogether) { Banner("\u6309 Q \u96c6\u5408\u4e09\u9846\u7403\u518d\u8d77\u8df3\u3002",3); return true; }
                if(site==Pier && Trio.GroupFire(Trio.Active)<(riverFires[0].Lit ? 1 : 2))
                {
                    Banner("\u5230\u68e7\u6a4b\u7684\u706b\u5806\u6309\u4f4f E \u88dc\u706b\uff0c\u6bcf\u76de\u706b\u628a\u9700\u8981\u4e00\u4efd\u3002",4);
                    return true;
                }
                aimingLeap=true;
                launch=site;
                destination=site+(site<=EastBank ? crossingDirection : 1);
                leapHold=0;
            }
            if(!aimingLeap) return true;
            if(input.GrabHeld) { leapHold=Mathf.Min(LongLeap,leapHold+dt); return true; }
            aimingLeap=false;
            leapFrom=feet;
            var target=W(Stones[destination])+Vector3.up*.055f;
            var delta=target-feet;
            delta.y=0;
            float reach=Mathf.Lerp(.58f,Mathf.Max(3.1f,delta.magnitude),leapHold/LongLeap);
            missedStone=Mathf.Abs(delta.magnitude-reach)>.72f;
            leapTo=missedStone ? feet+delta.normalized*reach : target;
            if(missedStone) leapTo.y=Origin.y+Water;
            leapTime=0;
            leapDuration=.42f+.115f*reach;
            promptAt=null;
            return true;
        }

        void FlyRiverLeap(float dt)
        {
            leapTime=Mathf.Min(leapDuration,leapTime+dt);
            float t=leapTime/leapDuration;
            var next=Vector3.Lerp(leapFrom,leapTo,t)+Vector3.up*(.5f*PetPlayer.Gravity*leapTime*(leapDuration-leapTime));
            Player.Controller.Move(next-Player.transform.position);
            if(t<1) return;
            leapDuration=0;
            // Keep the last safe ledge even when a short jump catches a lower wall.
            int landing=missedStone ? launch : destination;
            Player.Teleport(W(Stones[landing])+Vector3.up*.06f,Rig.Yaw);
            if(missedStone) { Banner("\u6c92\u8df3\u7a69\uff0c\u56de\u5230\u8d77\u8df3\u8655\u3002",2); return; }
            safeStone=landing;
            if(landing==EastBank && woodCount==0) Banner("\u627e\u4e09\u6346\u7d81\u8457\u9ec3\u7e69\u7684\u6f02\u6d41\u6728\uff0c\u5e36\u5230\u4e0a\u6e38\u4e00\u9ede\u7684\u9020\u7b4f\u7058\u3002",6);
            if(landing==LowTorch || landing==HighTorch) Banner("\u6309 E \u628a\u8eab\u4e0a\u7684\u706b\u50b3\u7d66\u706b\u628a\u3002",3);
        }
    }
}
