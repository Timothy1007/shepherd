using UnityEngine;
using static PetProto.PetRiver;

namespace PetProto
{
    public sealed partial class PetGame
    {
        const string LeapPrompt = "E \u84c4\u529b\u8df3\u8e8d";
        // The HUD reads leapHold / LongLeap, so each target gets its own fill duration.
        float LongLeap => .16f + .16f * leapDistance;
        bool aimingLeap, hasLeapTarget;
        float leapHold, leapTime, leapDuration, leapDistance;
        int launch, destination;
        const float ValleyReach = 1.24f, BankReach = .68f;
        const float TargetRange=5.05f; // Covers a diagonal to the next stone, never the full ford.
        const float FacingAngle=60f;
        const float MaxAssistAngle=24f; // A wide nearby cap is still ahead at a shallow diagonal.
        const float CapFraction=.58f; // Leave room for the bevel and the player's feet.
        const float BankInset=.5f; // Stay on the flat apron and inside the next jump prompt.
        Vector3 riverDirection, dryFooting;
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
            var local = Lc(feet);
            if (aimingLeap && launch < 0) return AimFreeJump(input, free, dt, feet);
            if (!AtFishingPier && local.x >= Downstream && local.x < Dock-2
                && Mathf.Abs(local.z) <= Width(local.x)+(local.z>0 ? ValleyReach : BankReach))
            {
                // Context actions on the shore still get first use of E.
                if (StepRiverActs(input,free)) return true;
                if (StepFireActs(input,free)) return true;
                return AimFreeJump(input,free,dt,feet);
            }
            int site = aimingLeap ? launch : StoneAt(local);
            if(site<0 || site==HighTorch || (site==LowTorch && !riverFires[0].Lit)) return false;
            if(site>=Pier && journey!=Journey.Climb) return false;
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
                destination=site+1;
                leapHold=0;
            }
            if(!aimingLeap) return true;
            return ChargeJump(input,dt,feet,W(Stones[destination]));
        }

        void StopAimingLeap()
        {
            aimingLeap=hasLeapTarget=false;
            leapHold=0;
        }

        bool AimFreeJump(PetInput input,bool free,float dt,Vector3 feet)
        {
            if(!aimingLeap && (!free || !Player.Controller.isGrounded)) return false;
            bool turn=input.Move.sqrMagnitude>.04f && (!aimingLeap || input.GrabHeld);
            var facing=turn ? (MoveRotation*new Vector3(input.Move.x,0,input.Move.y)).normalized :
                aimingLeap ? riverDirection : Player.transform.forward;
            if(!aimingLeap && !FindLanding(feet,facing,out _)) return false;
            Prompt=LeapPrompt;
            promptAt=feet+Vector3.up*(Trio.Height+.38f);
            if(!aimingLeap)
            {
                if(!input.Grab) return true;
                if(!Trio.AllTogether) { Banner("按 Q 集合三顆球再起跳。",3); return true; }
                launch=-1;
                aimingLeap=true;
                riverDirection=facing;
            }

            // Keep the selected point when the direction key is released before E.
            if(!hasLeapTarget || Vector3.Dot(facing,riverDirection)<.999f)
            {
                riverDirection=facing;
                if(!FindLanding(feet,facing,out var target))
                {
                    hasLeapTarget=false;
                    leapHold=0;
                    Player.transform.rotation=Quaternion.LookRotation(facing);
                    if(!input.GrabHeld)
                    {
                        StopAimingLeap();
                        Banner("前方沒有能落腳的地方，試著轉向附近的河石或岸邊。",2);
                    }
                    return true;
                }
                return ChargeJump(input,dt,feet,target);
            }
            return ChargeJump(input,dt,feet,leapTo);
        }

        bool FindLanding(Vector3 feet,Vector3 facing,out Vector3 target)
        {
            var start=Lc(feet);
            var heading=Lc(feet+facing)-start;
            int standing=-1;
            float closest=float.PositiveInfinity;
            for(int i=0;i<Rapids.Length;i++)
            {
                var rock=Rapids[i];
                float distance=Vector2.Distance(new Vector2(rock.x,rock.z),new Vector2(start.x,start.z));
                if(distance>rock.w*1.2f || distance>=closest || Mathf.Abs(rock.y-start.y)>.45f) continue;
                standing=i;
                closest=distance;
            }

            float best=float.NegativeInfinity;
            var choice=Vector3.zero;
            void Consider(Vector3 point,bool bank,float radiusOfRock=0)
            {
                var delta=point-start;
                delta.y=0;
                float distance=delta.magnitude;
                float inset = Mathf.Max(0, distance - TargetRange);
                if(distance<.5f || inset>radiusOfRock*CapFraction) return;
                var direction=delta/distance;
                float alignment=Vector3.Dot(direction,heading);
                float allowance=Mathf.Min(MaxAssistAngle,Mathf.Atan2(radiusOfRock*.86f,distance)*Mathf.Rad2Deg);
                if(alignment<Mathf.Cos((FacingAngle+allowance)*Mathf.Deg2Rad)) return;
                // Prefer a nearer stone when two candidates are nearly in line.
                float score=alignment-.035f*distance-(bank ? .07f : 0);
                if(score<=best) return;
                // Keep the centre when reachable. At maximum reach use the near side of the flat top.
                var world=W(point-direction*inset);
                if(bank)
                {
                    var body=Player.Controller;
                    float radius=body.radius;
                    var bottom=world+Vector3.up*(radius+.08f);
                    var top=world+Vector3.up*(body.height-radius);
                    if(Physics.CheckCapsule(bottom,top,radius,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) return;
                }
                choice=world;
                best=score;
            }
            for(int i=0;i<Rapids.Length;i++)
                if(i!=standing) Consider(Rapids[i],false,Rapids[i].w);

            // Only offer a beach from a rock. Sample nearby clear ground around trees and cliffs.
            if(standing>=0 && Mathf.Abs(heading.z)>.32f)
            {
                float side=Mathf.Sign(heading.z);
                const float spacing=.65f;
                for(int i=-3;i<=3;i++)
                {
                    float x=start.x+i*spacing;
                    Consider(new Vector3(x,BankHeight,side*(Width(x)+BankInset)),true);
                }
            }
            target=choice;
            return !float.IsNegativeInfinity(best);
        }

        bool ChargeJump(PetInput input,float dt,Vector3 feet,Vector3 target)
        {
            if(!hasLeapTarget || (target-leapTo).sqrMagnitude>.001f)
            {
                hasLeapTarget=true;
                leapTo=target;
                leapDistance=PetPhys.FlatDist(feet,target);
                leapHold=0;
            }
            Player.transform.rotation=Quaternion.LookRotation(PetPhys.Flat(leapTo-feet));
            if(input.GrabHeld)
            {
                leapHold=Mathf.Min(LongLeap,leapHold+dt);
                return true;
            }
            bool ready=leapHold>=LongLeap;
            StopAimingLeap();
            if(!ready) return true;
            leapFrom=feet;
            leapTime=0;
            leapDuration=.42f+.115f*leapDistance;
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
            if(launch<0)
            {
                var landing=Lc(Player.transform.position);
                if(landing.z<=-Width(landing.x) && woodCount==0)
                    Banner("找三捆綁著黃繩的漂流木，帶到上游一點的造筏灘。",5);
                return;
            }
            Player.Teleport(leapTo+Vector3.up*.06f,Rig.Yaw);
            safeStone=destination;
            if(destination==LowTorch || destination==HighTorch) Banner("按 E 把身上的火傳給火把。",3);
        }
    }
}
