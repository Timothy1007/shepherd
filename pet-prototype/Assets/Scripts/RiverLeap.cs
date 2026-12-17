using UnityEngine;
using static PetProto.PetRiver;

namespace PetProto
{
    public sealed partial class PetGame
    {
        const string LeapPrompt = "E \u84c4\u529b\u8df3\u8e8d";
        const float LongLeap = 1.15f;
        bool aimingLeap, missedStone;
        RiverLandingStar landingStar;

        void PreviewLanding(Vector3 point)
        {
            if(!landingStar) landingStar=RiverLandingStar.Create(riverRoot);
            landingStar.transform.position=point;
            landingStar.gameObject.SetActive(true);
        }

        void StopAimingLeap()
        {
            aimingLeap=false;
            if(landingStar) landingStar.gameObject.SetActive(false);
        }
        float leapHold, leapTime, leapDuration;
        int launch, destination;
        // The widest ford stones are reachable from dry ground, but not the far side in one leap.
        // The valley approach needs room to stop before the camera finishes turning.
        const float ValleyReach = 1.24f, BankReach = .68f;
        const float MaxJump = 4.35f, MinJump = .85f;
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
            if(input.GrabHeld) leapHold=Mathf.Min(LongLeap,leapHold+dt);
            leapFrom=feet;
            var target=W(Stones[destination])+Vector3.up*.055f;
            var delta=target-feet;
            delta.y=0;
            float reach=Mathf.Lerp(.58f,Mathf.Max(3.1f,delta.magnitude),leapHold/LongLeap);
            missedStone=Mathf.Abs(delta.magnitude-reach)>.72f;
            leapTo=missedStone ? feet+delta.normalized*reach : target;
            if(missedStone) leapTo.y=Origin.y+Water;
            if(input.GrabHeld)
            {
                PreviewLanding(missedStone ? SurfaceBelow(leapTo,target.y) : target);
                return true;
            }
            StopAimingLeap();
            leapTime=0;
            leapDuration=.42f+.115f*reach;
            promptAt=null;
            return true;
        }

        bool AimFreeJump(PetInput input, bool free, float dt, Vector3 feet)
        {
            if (!aimingLeap && (!free || !Player.Controller.isGrounded)) return false;
            Prompt=LeapPrompt;
            promptAt=feet+Vector3.up*(Trio.Height+.38f);
            if (!aimingLeap && input.Grab)
            {
                if (!Trio.AllTogether) { Banner("按 Q 集合三顆球再起跳。",3); return true; }
                riverDirection=Player.transform.forward;
                launch=-1;
                aimingLeap=true;
                leapHold=0;
            }
            if (!aimingLeap) return true;
            if (input.Move.sqrMagnitude>.04f)
                riverDirection=(MoveRotation*new Vector3(input.Move.x,0,input.Move.y)).normalized;
            // Keep the last turn when the player releases movement before releasing E.
            Player.transform.rotation=Quaternion.LookRotation(riverDirection);
            if(input.GrabHeld) leapHold=Mathf.Min(LongLeap,leapHold+dt);
            leapFrom=feet;
            float reach=Mathf.Lerp(MinJump,MaxJump,leapHold/LongLeap);
            leapTo=AssistRiverLanding(feet,riverDirection*reach);
            float duration=.44f+.081f*reach;
            if(input.GrabHeld)
            {
                // A higher shelf catches the descending player before the full horizontal travel.
                float rise=PetPlayer.Gravity*duration*duration/8f;
                var point=SurfaceBelow(leapTo,feet.y+rise);
                if(point.y>feet.y)
                {
                    float fraction=.5f+.5f*Mathf.Sqrt(Mathf.Clamp01(1-(point.y-feet.y)/rise));
                    var early=SurfaceBelow(Vector3.Lerp(feet,leapTo,fraction),feet.y+rise);
                    if(early.y>=feet.y) point=early;
                }
                PreviewLanding(point);
                return true;
            }
            StopAimingLeap();
            leapTime=0;
            leapDuration=duration;
            promptAt=null;
            return true;
        }

        // Water is a rendered mesh without collision. Ignore the submerged bed and trigger volumes.
        static Vector3 SurfaceBelow(Vector3 point,float ceiling)
        {
            float water=Origin.y+Water;
            point.y=ceiling;
            if(Physics.Raycast(point,Vector3.down,out var hit,ceiling-water,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                return hit.point;
            point.y=water;
            return point;
        }

        // Nudge only the last fraction of a near miss. Keep clean jumps, short hops and the launch rock untouched.
        static Vector3 AssistRiverLanding(Vector3 feet,Vector3 travel)
        {
            const float maxNudge=.46f, maxFraction=.14f, safeRadius=.65f;
            float limit=Mathf.Min(maxNudge,travel.magnitude*maxFraction);
            var start=Lc(feet);
            var end=Lc(feet+travel);
            var direction=end-start;
            var correction=Vector3.zero;
            float nearest=float.PositiveInfinity;
            foreach(var rock in Rapids)
            {
                var toward=new Vector3(rock.x-start.x,0,rock.z-start.z);
                if(toward.magnitude<=rock.w || Vector3.Dot(toward.normalized,direction.normalized)<.84f) continue;
                var offset=toward-direction;
                float gap=offset.magnitude-rock.w*safeRadius;
                if(gap<=0) return feet+travel;
                if(gap>limit+.12f || gap>=nearest) continue;
                nearest=gap;
                correction=offset.normalized*Mathf.Min(limit,gap);
            }
            // Help the last step onto the beach only when travelling out of the channel.
            if(float.IsPositiveInfinity(nearest) && Mathf.Abs(start.z)<Width(start.x) && direction.z*end.z>0)
            {
                float gap=Width(end.x)+.18f-Mathf.Abs(end.z);
                if(gap>0 && gap<=limit) correction.z=Mathf.Sign(end.z)*gap;
            }
            return W(end+correction);
        }

        // The controller tests actual rock faces and ground. Never snap a bank jump to a named target.
        void FlyFreeJump(float dt)
        {
            float last=leapTime;
            leapTime+=dt;
            float elapsed=Mathf.Min(leapTime,leapDuration)-Mathf.Min(last,leapDuration);
            Vector3 step=(leapTo-leapFrom)*(elapsed/leapDuration);
            step.y=.5f*PetPlayer.Gravity*dt*(leapDuration-last-leapTime);
            var contact=Player.Controller.Move(step);
            if (step.y>=0) return;
            var feet=Player.transform.position;
            if ((contact & CollisionFlags.Below)==0 && Lc(feet).y>Water && leapTime<leapDuration+1) return;
            leapDuration=0;
            if (Lc(feet).y<=Water+.04f && InTrench(feet,.3f)) return;
            var landing=Lc(feet);
            if (Lc(leapFrom).z>landing.z && landing.z<=-Width(landing.x) && woodCount==0)
                Banner("找三捆綁著黃繩的漂流木，帶到上游一點的造筏灘。",5);
        }

        void FlyRiverLeap(float dt)
        {
            if (launch<0) { FlyFreeJump(dt); return; }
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
            if(landing==LowTorch || landing==HighTorch) Banner("\u6309 E \u628a\u8eab\u4e0a\u7684\u706b\u50b3\u7d66\u706b\u628a\u3002",3);
        }
    }
}
