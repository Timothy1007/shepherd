using System.Collections.Generic;
using UnityEngine;
using static PetProto.PetRiver;

namespace PetProto
{
    public sealed partial class PetGame
    {
        enum Journey { Gather, Ready, Upstream, Climb, Glide, Moored, Downstream, Home }
        Journey journey;
        const float RaftSpeed=2.25f, SteeringSpeed=3.5f, GlideSeconds=3.4f;
        readonly List<PetFireSpot> riverFires=new List<PetFireSpot>();
        int woodCount, safeStone;
        float fordView;
        float riverClearT=-1, rideTime, cameraBlend, glideDrift, bankYaw, bankPitch;
        bool fordSeen, shoreSeen, climbSeen;
        public bool RiverOn { get; private set; }
        public bool RiverCleared => riverClearT>=0;
        bool RiverTravelling => journey==Journey.Upstream || journey==Journey.Downstream || journey==Journey.Glide;
        public bool RiverBusy => InFlight || aimingLeap || RiverTravelling || FireActLock;
        public bool AtFishingPier => journey==Journey.Climb || journey==Journey.Moored;
        static void ClearRiverShader()
        {
            Shader.SetGlobalFloat("_PetVoidSegR",0);
            Shader.SetGlobalFloat("_PetRiverFade",0);
        }

        void SetupRiver()
        {
            var map=transform.Find("Map");
            BuildRiver(map);
            RiverOn=true;
            bankYaw=Rig.Yaw;
            bankPitch=Rig.Pitch;
            foreach(int site in new[]{LowTorch,HighTorch})
            {
                var fire=PetFire.Torch(map,W(Stones[site]+new Vector3(.34f,0,-.65f)),false);
                riverFires.Add(fire);
                fires.Add(fire);
            }
            fires.Add(PetFire.Campfire(map,W(Dock-.4f,2.17f,-5.6f)));
        }

        public void VisitRiverFord()
        {
            if(!RiverOn || RiverBusy || VistaPlaying || !Trio.AllTogether || Trio.Busy) return;
            if(AtFishingPier)
            {
                safeStone=Pier;
                Player.Teleport(W(Dock,2.3f,-4.7f),Rig.Yaw);
                Pet.PopTo(Player.transform.position+Vector3.up);
                Rig.Snap();
                Banner("木筏已繫在上游，回到釣魚棧橋。",3);
                return;
            }
            if(!revealShown) { Banner("\u5148\u8d70\u51fa\u6d1e\u53e3\u518d\u524d\u5f80\u6e21\u53e3\u3002",3); return; }
            dryFooting=W(Ford,BankHeight,Width(Ford)+.85f);
            Player.Teleport(dryFooting+Vector3.up*.08f,Yaw+180);
            Pet.PopTo(Player.transform.position+Vector3.up);
            Rig.Snap();
            Banner("\u7070\u6c34\u6b63\u5f80\u5c71\u4e0a\u6d41\u3002\u6309\u4f4f E\uff0c\u9b06\u958b\u8df3\u904e\u7a84\u6cb3\u3002",5);
        }

        void RiverCamera(float dt, Vector3 local)
        {
            bool onRoute=RiverTravelling || (AtFishingPier
                && local.x>Dock-3 && Mathf.Abs(local.z)<9);
            cameraBlend=Mathf.MoveTowards(cameraBlend,onRoute ? 1 : 0,dt/1.35f);
            float weight=Mathf.SmoothStep(0,1,cameraBlend);
            Rig.RiverView=weight;
            Rig.RiverClimb=Mathf.MoveTowards(Rig.RiverClimb,onRoute ? Mathf.InverseLerp(23,Dock,local.x) : 0,dt);
            // Face along the channel at the ford so the mural ridge cannot hide the takeoff.
            const float EnterShore=1.25f, LeaveShore=2.6f;
            float margin=Mathf.Abs(local.z)-Width(local.x);
            // The outer zoom buffer overlaps the narrow strip behind the mural. Only the actual
            // waterline may take over there. Keep all playable parts of the valley protected.
            float valleyDistance=PetMural.Dist(Player.transform.position);
            bool inValley=valleyDistance<=PetMural.FlatR ||
                (margin>1 && (muralWant || muralCamW>.01f || valleyDistance<=PetMural.ClearR));
            bool atFord=!inValley && Mathf.Abs(local.x-Ford)<10 && margin<(fordView>0 ? LeaveShore : EnterShore);
            if (!aimingLeap && !InFlight)
                fordView=Mathf.MoveTowards(fordView,atFord ? 1 : 0,dt*.62f);
            float turn=Mathf.SmoothStep(0,1,fordView);
            Rig.Yaw=Mathf.LerpAngle(bankYaw,Yaw+90,Mathf.Max(turn,weight));
            Rig.RiverReturn=Mathf.MoveTowards(Rig.RiverReturn,journey==Journey.Downstream ? 1 : 0,dt*.84f);
            float pitch=Mathf.Lerp(Mathf.Lerp(32,33,Rig.RiverClimb),62,Rig.RiverReturn);
            Rig.Pitch=Mathf.Lerp(Mathf.Lerp(bankPitch,53,turn),pitch,weight);
        }

        bool StepRiver(float dt,PetInput input)
        {
            if(!RiverOn) return false;
            var feet=Player.transform.position;
            var local=Lc(feet);
            if(!RiverCleared && riverFires[0].Lit && riverFires[1].Lit)
            {
                riverClearT=0;
                Banner("\u7011\u5e03\u6d41\u4e0b\u4f86\u4e86\uff01\u7b49\u6c34\u8272\u56de\u5230\u6cb3\u7063\uff0c\u6309 E \u5c55\u5e03\u6ed1\u56de\u68e7\u6a4b\u3002",6);
            }
            if(RiverCleared) riverClearT+=dt;
            int fuel=Trio.GroupFire(Trio.Active);
            flow.Draw(dt,riverClearT,feet,fuel>0 ? 1.6f+.17f*fuel : 0);
            RiverCamera(dt,local);
            if(RiverTravelling) { Prompt=null; promptAt=null; return true; }
            if(InFlight) return false;
            if(!muralWant && !fordSeen && Mathf.Abs(local.x-Ford)<4 && local.z>2 && local.z<8)
            {
                fordSeen=true;
                Banner("岸邊按住 E 蓄力，用方向鍵調整方向，放開跳躍。",5);
            }
            if(!muralWant && !shoreSeen && Mathf.Abs(local.x)<6 && local.z>3 && local.z<9)
            {
                shoreSeen=true;
                Banner("下游河面比較窄，找一塊露出水面的岩石落腳。",5);
            }
            if(!climbSeen && riverFires[0].Lit)
            {
                climbSeen=true;
                Banner("\u518d\u8df3\u5230\u4e0a\u9762\uff0c\u9ede\u4eae\u7b2c\u4e8c\u76de\u706b\u3002",4);
            }
            if(!AtFishingPier && Player.Controller.isGrounded && local.y>Water+.18f &&
                local.x<Dock-2 && Mathf.Abs(local.z)<=Width(local.x)+3)
                dryFooting=feet;
            if(InTrench(feet,.3f) && local.y<Water+.04f)
            {
                aimingLeap=false;
                var last=AtFishingPier ? W(Stones[safeStone]) : dryFooting;
                if(last==Vector3.zero) last=W(Ford,BankHeight,Width(Ford)+.85f);
                Player.Teleport(last+Vector3.up*.1f,Rig.Yaw);
                Banner("\u6c34\u6d41\u592a\u6025\uff0c\u56de\u5230\u4e0a\u4e00\u6b21\u7ad9\u7a69\u7684\u5730\u65b9\u3002",2);
            }
            return false;
        }

        bool StepRiverActs(PetInput input,bool free)
        {
            if(!RiverOn || !free) return false;
            var local=Lc(Player.transform.position);
            bool Action(Vector3 at,string prompt,float radius=1.45f)
            {
                if((local-at).magnitude>radius) return false;
                Prompt=prompt;
                promptAt=W(at)+Vector3.up*1.4f;
                return true;
            }
            if(journey==Journey.Gather)
            {
                for(int i=0;i<logs.Length;i++)
                {
                    if(!logs[i].activeSelf || !Action(Timber[i],"E \u62fe\u53d6\u6f02\u6d41\u6728")) continue;
                    if(input.Grab)
                    {
                        logs[i].SetActive(false);
                        woodCount++;
                        Banner(woodCount==logs.Length ? "\u6728\u6750\u9f4a\u4e86\uff0c\u5230\u5cb8\u908a\u7684\u77ed\u68e7\u6a4b\u9020\u7b4f\u3002" : "\u6f02\u6d41\u6728 "+woodCount+" / "+logs.Length,4);
                    }
                    return true;
                }
                if(!Action(Slip,"E \u9020\u6728\u7b4f "+woodCount+" / "+logs.Length,2.1f)) return false;
                if(input.Grab)
                {
                    if(woodCount<logs.Length) Banner("\u6cbf\u9019\u4e00\u5cb8\u627e\u9ec3\u7e69\u7d81\u4f4f\u7684\u6728\u6750\u3002",4);
                    else
                    {
                        journey=Journey.Ready;
                        raft.gameObject.SetActive(true);
                        Banner("\u518d\u6309 E \u4e0a\u7b4f\u3002\u7528 A\u3001D \u6216\u5de6\u53f3\u9375\u9583\u907f\u7901\u77f3\u3002",5);
                    }
                }
                return true;
            }
            if(journey==Journey.Ready && Action(Slip,"E \u642d\u7b4f\u9006\u6d41",2.1f))
            {
                if(input.Grab)
                {
                    if(!Trio.AllTogether) Banner("\u6309 Q \u53eb\u56de\u540c\u4f34\u3002",3);
                    else BeginRide(false);
                }
                return true;
            }
            if(journey==Journey.Climb && RiverCleared && riverClearT>2 && StoneAt(local)==HighTorch)
            {
                if(!Action(Stones[HighTorch],"E \u5c55\u5e03\u6ed1\u7fd4")) return false;
                if(input.Grab)
                {
                    if(!Trio.AllTogether) { Banner("\u6309 Q \u53eb\u56de\u540c\u4f34\u3002",3); return true; }
                    journey=Journey.Glide;
                    rideTime=glideDrift=0;
                    sail.gameObject.SetActive(true);
                }
                return true;
            }
            if(journey==Journey.Moored && Action(Stones[Pier],"E \u642d\u7b4f\u9806\u6d41\u56de\u53bb",2.3f))
            {
                if(input.Grab && Trio.AllTogether) BeginRide(true);
                else if(input.Grab) Banner("\u6309 Q \u53eb\u56de\u540c\u4f34\u3002",3);
                return true;
            }
            return false;
        }

        void BeginRide(bool returning)
        {
            journey=returning ? Journey.Downstream : Journey.Upstream;
            rideTime=0;
            tether.gameObject.SetActive(false);
            raft.localPosition=returning ? Mooring : new Vector3(Launch,Water,-2.5f);
            Banner("A ／ D 左右划，擦到岩石時木筏會減速繞開。",4);
        }

        void StepRiverTravel(float dt,float steering)
        {
            rideTime+=dt;
            if(journey==Journey.Glide)
            {
                float fraction=Mathf.Clamp01(rideTime/GlideSeconds);
                glideDrift=Mathf.Clamp(glideDrift+steering*dt*2,-1.8f,1.8f);
                var pos=Vector3.Lerp(Stones[HighTorch],Stones[Pier],fraction);
                pos+=new Vector3(0,2.3f,glideDrift)*Mathf.Sin(fraction*Mathf.PI);
                sail.localPosition=pos+Vector3.up*(Trio.Height+.42f);
                sail.localRotation=Quaternion.Euler(steering*12,0,0);
                Player.Teleport(W(pos)+Vector3.up*.08f,Yaw-90);
                if(fraction>=1)
                {
                    sail.gameObject.SetActive(false);
                    journey=Journey.Moored;
                    safeStone=Pier;
                    Banner("\u56de\u5230\u68e7\u6a4b\u4e86\uff0c\u6309 E \u9806\u6d41\u56de\u9020\u7b4f\u7058\u3002",4);
                }
                return;
            }

            bool returning=journey==Journey.Downstream;
            float sign=returning ? -1 : 1;
            float goal=returning ? Launch : Dock;
            var point=raft.localPosition;
            float distance=Mathf.Abs(goal-point.x);
            float speed=RaftSpeed*Mathf.Clamp(rideTime*1.5f,.2f,1)*Mathf.Clamp(distance/3,.24f,1);
            point.x=Mathf.MoveTowards(point.x,goal,dt*speed);
            float limit=Width(point.x)-1.1f;
            point.z=Mathf.Clamp(point.z-steering*dt*SteeringSpeed,-limit,limit);
            if(distance<3.45f)
                point.z=Mathf.MoveTowards(point.z,returning ? -2.5f : Mooring.z,dt*11);
            // A glancing hit slides past the rock, instead of sending the player back into it.
            foreach(var stone in Rapids)
            {
                float along=point.x-stone.x;
                float side=point.z-stone.z;
                float gap=stone.w+.74f;
                if(Mathf.Abs(along)>=gap+.4f) continue;
                float clearance=gap*Mathf.Sqrt(1-Mathf.Pow(along/(gap+.4f),2));
                if(Mathf.Abs(side)>=clearance) continue;
                float direction=Mathf.Abs(stone.z)+gap>limit ? -Mathf.Sign(stone.z) : (side<0 ? -1 : 1);
                point.z=stone.z+direction*clearance;
                point.x-=sign*dt*speed*.55f;
            }
            point.y=Water+.045f*Mathf.Sin(Clock*4);
            raft.localPosition=point;
            raft.localRotation=Quaternion.Euler(0,steering*sign*9,0);
            Player.Teleport(W(point)+Vector3.up*.27f,Yaw+sign*90);
            if(point.x!=goal) return;

            raft.localRotation=Quaternion.identity;
            tether.gameObject.SetActive(!returning);
            journey=returning ? Journey.Home : Journey.Climb;
            safeStone=Pier;
            if(returning) dryFooting=W(Slip);
            var landing=returning ? Slip : new Vector3(Dock,2.2f,-4.7f);
            Player.Teleport(W(landing)+Vector3.up*.08f,Rig.Yaw);
            Banner(returning ? "\u6cb3\u6c34\u6062\u5fa9\u4e86\u3002\u6cbf\u5cb8\u56de\u6e21\u53e3\uff0c\u4ecd\u53ef\u8df3\u77f3\u904e\u6cb3\u3002" :
                "\u6728\u7b4f\u5df2\u7e6b\u597d\uff0c\u6536\u4e0b\u6f01\u4eba\u7684\u6ed1\u7fd4\u5e03\u3002\u6309\u4f4f E \u88dc\u706b\uff0c\u518d\u5230\u68e7\u6a4b\u524d\u7aef\u8df3\u5ca9\u3002",6);
        }
    }
}
