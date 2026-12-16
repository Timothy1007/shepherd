using UnityEngine;

namespace PetProto
{
    public sealed partial class PetGame
    {
        const string LeapPrompt = "E 蓄力跳躍";
        const float LongLeap = 1.15f;
        bool aimingLeap, toldClimb;
        float leapHold, leapTime, leapDuration;
        int launch;
        Vector3 leapFrom, leapTo;
        bool InFlight => leapDuration>0;

        bool OnBrazierShelf(int which,Vector3 feet)
        {
            int site=which==0?PetRiver.Low:PetRiver.High;
            return !InFlight && PetRiver.Site(PetRiver.Lc(feet))==site &&
                (which==0 || riverFires[0].Lit);
        }

        bool AimRiverLeap(PetInput input,bool free,float dt)
        {
            if(!RiverOn || FireActLock || InFlight) return false;
            Vector3 feet=Player.transform.position;
            int site=aimingLeap ? launch : PetRiver.Site(PetRiver.Lc(feet));
            if(site<0 || site==PetRiver.Bank || site==PetRiver.Exit) return false;
            if((site==PetRiver.Low && !riverFires[0].Lit) || (site==PetRiver.High && !RiverCleared))
                return false;
            if(site==PetRiver.High && riverClearT<4f) return true;
            if(site>PetRiver.Low && !riverFires[0].Lit) return false;
            // A short exit jump can land on a lower shelf. Keep the route back up playable.
            if(RiverCleared && site<PetRiver.Low) return false;
            if(site==PetRiver.Base && !toldClimb)
            {
                toldClimb=true;
                Banner("沿著白岩往上跳。第一盞火喚醒岩壁，第二盞火喚醒瀑布。",7f);
            }
            if(site==PetRiver.Base && (!sluiceLatched || !Trio.AllTogether || Trio.GroupFire(Trio.Active)<2))
            {
                if(input.Grab) Banner(!sluiceLatched?"兩座石盤還沒鎖住。":
                    !Trio.AllTogether?"按 Q 叫回同伴，一起攀上瀑布。":"到水閘旁的火堆補火，兩座岩台各需要一份。",5f);
                Prompt="E 查看岩壁"; promptAt=feet+Vector3.up*1.1f;
                return true;
            }
            if(input.Grab && free && Player.Controller.isGrounded)
            {
                aimingLeap=true; launch=site; leapHold=0;
            }
            if(aimingLeap && input.GrabHeld) leapHold=Mathf.Min(LongLeap,leapHold+dt);
            var destination=PetRiver.W(PetRiver.Route[site+1]);
            var delta=destination-feet; delta.y=0;
            float range=delta.magnitude;
            float power=aimingLeap ? Mathf.Clamp01(leapHold/LongLeap) : 0;
            float reach=aimingLeap ? Mathf.Lerp(.68f,Mathf.Max(3.38f,range),power) : range;
            var end=feet+delta.normalized*reach;
            end.y=destination.y+.045f;
            bool aligned=Mathf.Abs(range-reach)<PetRiver.RadiusAt(site+1)*.85f;
            Prompt=LeapPrompt; promptAt=feet+Vector3.up*(Trio.Height+.38f);
            if(aimingLeap && !input.GrabHeld)
            {
                aimingLeap=false;
                leapFrom=feet;
                leapTo=aligned?destination+Vector3.up*.045f:end;
                leapTime=0;
                leapDuration=.49f+.093f*reach;
                promptAt=null;
            }
            return true;
        }

        void FlyRiverLeap(float dt)
        {
            leapTime=Mathf.Min(leapDuration,leapTime+dt);
            float t=leapTime/leapDuration;
            var next=Vector3.Lerp(leapFrom,leapTo,t)+Vector3.up*(.5f*PetPlayer.Gravity*leapTime*(leapDuration-leapTime));
            Player.Controller.Move(next-Player.transform.position);
            if(t>=1) leapDuration=0;
        }
    }

    public static partial class PetRiver
    {
        public const int Bank=3, Base=4, Low=7, High=13, Exit=14;
        public static readonly Vector3[] Route={
            new Vector3(3.58f,0,0),new Vector3(5.05f,-.37f,1.05f),new Vector3(6.92f,-.37f,-.85f),
            new Vector3(8.48f,0,0), new Vector3(Extension+13.43f,0,.12f),
            new Vector3(Extension+15.13f,.48f,-.9f),new Vector3(Extension+16.84f,1.03f,.56f),
            new Vector3(Extension+18.72f,1.73f,1.62f),new Vector3(Extension+19.28f,2.36f,-.35f),
            new Vector3(Extension+18.24f,3.02f,-2.02f),new Vector3(Extension+16.2f,3.68f,-1.7f),
            new Vector3(Extension+15.74f,4.29f,.65f),new Vector3(Extension+17.7f,4.95f,1.04f),
            new Vector3(Extension+19.15f,5.68f,-.88f),new Vector3(Extension+17.5f,2.82f,-4.43f)
        };
        public static float RadiusAt(int i)=>i==Low || i==High ? 1.01f : i==Exit ? .85f : .67f;
        public static int Site(Vector3 p)
        {
            for(int i=0;i<Route.Length;i++)
                if(Mathf.Abs(p.y-Route[i].y)<.23f && PetPhys.FlatDist(p,Route[i])<RadiusAt(i)+.18f) return i;
            return -1;
        }
    }
}
