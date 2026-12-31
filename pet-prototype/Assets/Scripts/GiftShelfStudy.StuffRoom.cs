using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    // One room holding a whole loop: fight and search for scraps, sew them in at the bench, then reach
    // something that was visible but out of reach before. Nothing is saved, and no door leads in or out.
    public sealed partial class GiftShelfStudy
    {
        public const int StuffRoom=7;
        public const float StuffLeft=StuffRoom*32, StuffWidth=36;
        // Tall enough to show the treasure under the floor from the start.
        const float StuffView=8.6f, StuffBelow=2.6f, WallTop=18;

        // All positions below are measured from the left wall.
        const float BenchX=2.2f, HoleStart=13.4f, HoleEnd=15.8f, CellarStart=10, CellarEnd=20, CellarFloor=-2.4f, Slab=.4f;
        public const float TreasureTop=10.6f;
        const float TreasureX=31;
        // The lilac door sits between two houses. Keep its return prompt clear of the sewing bench.
        const float WorkshopDoor=Town+13.5f, WorkshopReturn=StuffLeft+.72f;
        bool ByReturnDoor => Near(WorkshopReturn,0,.48f);
        const int LidPower=3, SlamCost=5, FlightCost=6;
        const float PickReach=.6f, MouseReturn=8, MouseReturnGap=4.5f, NoticeSeconds=2.6f;

        // Without upgrades every shelf but the last can be reached from the one before it.
        static readonly Ledge[] trialLedges=
        {
            new Ledge(5,7.6f,2.4f), new Ledge(8.6f,11.2f,4.6f), new Ledge(17.6f,20.8f,3),
            new Ledge(23,25.8f,5), new Ledge(29,33,TreasureTop),
        };

        sealed class Scrap
        {
            public SpriteRenderer art;
            public Vector2 at;
            public bool here, atStart;
        }

        sealed class TrialCrate
        {
            public SpriteRenderer art;
            public Vector2 at;
            public Scrap inside;
            public bool broken;
        }

        readonly List<BoxCollider> trialBoards=new List<BoxCollider>();
        readonly List<Scrap> scraps=new List<Scrap>();
        readonly List<TrialCrate> crates=new List<TrialCrate>();
        readonly Dictionary<ClockMouse,Scrap> mouseScraps=new Dictionary<ClockMouse,Scrap>();
        readonly Dictionary<ClockMouse,float> mouseGone=new Dictionary<ClockMouse,float>();
        BoxCollider lid;
        Transform lidArt;
        SpriteRenderer treasure;
        float trialNotice;
        string trialMessage="";

        public int Scraps { get; private set; }
        public bool SlamUpgraded { get; private set; }
        public bool FlightUpgraded { get; private set; }
        public bool LidBroken => !lid.enabled;
        public bool StuffDone { get; private set; }

        void BuildStuffRoom()
        {
            BuildFilling();
            Passage(WorkshopReturn,0,Lilac);
            var stone=new Color(.25f,.21f,.38f);
            var gold=new Color(.94f,.69f,.41f);
            Rail(StuffLeft+StuffWidth*.5f,4,StuffWidth+30,40,new Color(.12f,.1f,.21f),-80);
            for(int i=0;i<8;i++) Rail(StuffLeft+2+i*5,4,.3f,30,new Color(.16f,.135f,.27f),-70);

            Block(-8,0,-9,WallTop);
            Block(StuffWidth,StuffWidth+8,-9,WallTop);
            Block(0,CellarStart,-9,0);
            Block(CellarEnd,StuffWidth,-9,0);
            Block(CellarStart,CellarEnd,-9,CellarFloor);
            Block(CellarStart,HoleStart,-Slab,0);
            Block(HoleEnd,CellarEnd,-Slab,0);
            lid=Solid("Thick lid",StuffLeft+(HoleStart+HoleEnd)*.5f,-Slab*.5f,HoleEnd-HoleStart,Slab);
            lidArt=Group("Thick lid",lid.transform.position.x,0);
            Rail(0,-Slab*.5f,HoleEnd-HoleStart,Slab,new Color(.72f,.5f,.34f),-20,lidArt);
            foreach(float x in new[]{-.8f,-.1f,.55f}) Rail(x,-Slab*.5f,.04f,Slab,Ink,-19,lidArt,x*40);

            foreach(var ledge in trialLedges)
            {
                float x=StuffLeft+(ledge.left+ledge.right)*.5f, width=ledge.right-ledge.left;
                trialBoards.Add(Solid("Trial shelf",x,ledge.top-.09f,width,.18f));
                Deck(x,ledge.top,width);
            }
            Rail(StuffLeft+BenchX,.35f,1.2f,.7f,stone,-14);
            Rail(StuffLeft+BenchX,.72f,1.36f,.09f,gold,-13);
            Piece(cog,1,-12,StuffLeft+BenchX,1.02f,.5f,.5f,gold);

            foreach(var at in new[]{new Vector2(6.3f,2.4f),new Vector2(9.9f,4.6f),new Vector2(19.2f,3),new Vector2(24.4f,5),
                new Vector2(11.2f,CellarFloor),new Vector2(12.4f,CellarFloor),new Vector2(17.6f,CellarFloor),new Vector2(18.8f,CellarFloor)})
                AddScrap(at,true);
            foreach(var at in new[]{new Vector2(4,0),new Vector2(22,0),new Vector2(10.7f,CellarFloor)})
            {
                var world=new Vector2(StuffLeft+at.x,at.y);
                var art=OnSurface(closedArt,-9,world.x,world.y,.62f,.56f,Color.white);
                crates.Add(new TrialCrate { art=art, at=world, inside=AddScrap(at,false) });
            }
            foreach(var mouse in mice)
                if(mouse.room==StuffRoom) mouseScraps[mouse]=AddScrap(Vector2.zero,false);
            treasure=Piece(patch,1,-10,StuffLeft+TreasureX,TreasureTop+.75f,1.2f,1.2f,Color.white);
            BuildThings();

            void Block(float from,float to,float bottom,float top)
            {
                float x=StuffLeft+(from+to)*.5f, y=(bottom+top)*.5f;
                Solid("Trial block",x,y,to-from,top-bottom);
                Rail(x,y,to-from,top-bottom,stone,-26);
                Rail(x,top-.03f,to-from,.06f,Rim,-25);
            }
        }

        Scrap AddScrap(Vector2 at,bool atStart)
        {
            var item=new Scrap { at=new Vector2(StuffLeft+at.x,at.y), atStart=atStart,
                art=Piece(patch,1,-8,0,0,.4f,.4f,Color.white) };
            scraps.Add(item);
            return item;
        }

        void ResetStuffRoom()
        {
            ResetStuffing();
            ResetThings();
            Scraps=0;
            SlamUpgraded=FlightUpgraded=StuffDone=false;
            trialNotice=0;
            foreach(var item in scraps) item.here=item.atStart;
            foreach(var crate in crates) crate.broken=false;
            mouseGone.Clear();
            lid.enabled=true;
            lidArt.gameObject.SetActive(true);
        }

        /// <summary>Test entry. Mofu is already free here, whatever the save says, and the save is not touched.</summary>
        public void EnterStuffRoom()
        {
            Wide=false;
            ResetSide();
            enteringChute=false;
            passedSortingDesk=true;
            Rescued=true;
            EnterRoom(StuffRoom);
        }

        void Announce(string message)
        {
            trialMessage=message;
            trialNotice=NoticeSeconds;
        }

        void StepStuffRoom(SideInput input,float dt)
        {
            trialNotice=Mathf.Max(0,trialNotice-dt);
            // Losing the last stitch would normally wake at the saved lamp, which would end the trial.
            if(Vitals && Vitals.Life.Empty)
            {
                Vitals.Restarted();
                PlaceAt(StuffLeft+BenchX+1,0,1);
                Announce("縫好了，再來一次");
            }
            float feet=Player.transform.position.y;
            for(int i=0;i<trialBoards.Count;i++) trialBoards[i].enabled=feet+.035f>=trialLedges[i].top;
            StepThings(dt);
            StepBody(input,dt);
            StepTrialMice(dt);
            var foot=Player.transform.position;
            foreach(var item in scraps)
            {
                if(!item.here || Mathf.Abs(item.at.x-foot.x)>PickReach || Mathf.Abs(item.at.y-foot.y)>PickReach+.3f) continue;
                item.here=false;
                Scraps++;
                Route.Feedback(FactorySound.Grab);
            }
            if(input.Use && Player.Grounded)
            {
                if(ByReturnDoor || (StuffDone && Near(StuffLeft+TreasureX,TreasureTop))) destination=5;
                else if(AtBench(foot)) Sew();
            }
            if(!StuffDone && Player.Grounded && foot.y>TreasureTop-.1f && Mathf.Abs(foot.x-StuffLeft-TreasureX)<.9f)
            {
                StuffDone=true;
                Route.Feedback(FactorySound.Success);
            }
        }

        static bool AtBench(Vector3 foot) => foot.y<.2f && foot.y>-.2f && Mathf.Abs(foot.x-StuffLeft-BenchX)<1;

        void Sew()
        {
            int cost=SlamUpgraded?FlightCost:SlamCost;
            if(FlightUpgraded || Scraps<cost)
            {
                Route.Feedback(FactorySound.Refuse);
                return;
            }
            Scraps-=cost;
            if(!SlamUpgraded) { SlamUpgraded=true; Announce("砸得更重了！　那塊厚木板應該擋不住了"); }
            else { FlightUpgraded=true; Announce("毛球飛得更久了！　最高的地方應該到得了"); }
            Route.Feedback(FactorySound.Success);
        }

        // Beaten mice come back once the hero has moved on, so there is always something to land on.
        void StepTrialMice(float dt)
        {
            foreach(var pair in mouseScraps)
            {
                var mouse=pair.Key;
                if(mouse.shells>0) { mouseGone.Remove(mouse); continue; }
                if(!mouseGone.TryGetValue(mouse,out float gone))
                {
                    pair.Value.at=new Vector2(mouse.x,0);
                    pair.Value.here=true;
                }
                mouseGone[mouse]=gone+dt;
                float middle=(mouse.left+mouse.right)*.5f;
                if(gone>MouseReturn && Mathf.Abs(Player.transform.position.x-middle)>MouseReturnGap) mouse.Reset();
            }
        }

        /// <summary>Everything a slam reaches. Returns whether something broke.</summary>
        bool SlamHits(Vector3 foot,float reach,int power)
        {
            bool broke=false;
            foreach(var mouse in mice)
            {
                if(mouse.room!=Room || mouse.shells<=0 || Mathf.Abs(foot.y-mouse.lift)>.3f || Mathf.Abs(mouse.x-foot.x)>reach) continue;
                direction=mouse.x>=foot.x?1:-1;
                mouse.shells=Mathf.Max(1,mouse.shells-power+1);
                HitMouse(mouse);
            }
            foreach(var crate in crates)
                if(Mathf.Abs(crate.at.y-foot.y)<.7f && Mathf.Abs(crate.at.x-foot.x)<reach) broke|=OpenCrate(crate);
            float x=foot.x-StuffLeft;
            if(!lid.enabled || Mathf.Abs(foot.y)>.2f || x<HoleStart-.2f || x>HoleEnd+.2f) return broke;
            if(power<LidPower)
            {
                Announce(SlamUpgraded?"差一點　再飛高一點砸":"太厚了　要更重、從更高的地方掉下來");
                return broke;
            }
            lid.enabled=false;
            lidArt.gameObject.SetActive(false);
            impact=new Vector3(lid.transform.position.x,0,0);
            debris=.43f;
            return true;
        }

        bool OpenCrate(TrialCrate crate)
        {
            if(crate.broken) return false;
            crate.broken=true;
            crate.inside.here=true;
            Scatter(crate.at.x,crate.at.y+.3f,FactorySound.Wood);
            return true;
        }

        void SwatCrates(System.Func<float,float,bool> within)
        {
            foreach(var crate in crates)
                if(!crate.broken && within(crate.at.x,crate.at.y)) OpenCrate(crate);
            PushBoxes(within);
        }

        void StuffCamera(ref Vector3 focus,float dt,float half)
        {
            float feet=Player.transform.position.y;
            // While falling the view goes ahead of the hero, so the landing is seen before it happens.
            float target=Player.Grounded?feet:slamming?feet-1:Mathf.Clamp(roomY,feet-2.6f,feet+.25f);
            target=Mathf.Clamp(target,CellarFloor,TreasureTop);
            roomY=Mathf.SmoothDamp(roomY,target,ref roomVelocity,.2f,16,dt);
            float x=Mathf.Clamp(Player.transform.position.x+preview,StuffLeft+half-1,StuffLeft+StuffWidth+1-half);
            roomX=Mathf.Lerp(roomX,x,1-Mathf.Exp(-13*dt));
            focus.x=roomX;
            focus.y=roomY+StuffView*.5f-StuffBelow;
        }

        void DrawStuffRoom()
        {
            DrawFillings();
            DrawThings();
            foreach(var item in scraps)
            {
                item.art.enabled=Room==StuffRoom && item.here;
                item.art.transform.localPosition=new Vector3(item.at.x,item.at.y+.42f+.06f*Mathf.Sin(clock*3+item.at.x),0);
            }
            foreach(var crate in crates) crate.art.enabled=!crate.broken;
            treasure.enabled=!StuffDone;
            treasure.transform.localRotation=Quaternion.Euler(0,0,clock*20);
        }

        string StuffHint()
        {
            string count="布章 "+Scraps+"　　";
            if(ByReturnDoor) return "E　返回玩偶聚落";
            if(StuffDone && Near(StuffLeft+TreasureX,TreasureTop)) return "拿到寶物了！　E　返回玩偶聚落";
            if(StuffDone) return "從左側紫門返回玩偶聚落";
            if(trialNotice>0) return trialMessage;
            var foot=Player.transform.position;
            if(AtBench(foot))
                return FlightUpgraded ? count+"都縫好了，去最高的地方看看"
                    : SlamUpgraded ? count+"E　縫上 "+FlightCost+" 片：飛得更久"
                    : count+"E　縫上 "+SlamCost+" 片：砸得更重";
            if(!SlamUpgraded && Scraps>=SlamCost || SlamUpgraded && !FlightUpgraded && Scraps>=FlightCost)
                return count+"布章夠了，回最左邊的縫紉台";
            if(popLeft>0 && stuffing==Stuffing.Button) return count+"K　變輕，彈起來";
            string toss=TossHint();
            if(toss!=null) return count+toss;
            if(!Player.Grounded && stuffing==Stuffing.Cotton) return count+"K　變重，砸下去";
            return count+(stuffing==Stuffing.Button?"K　換回棉花":"跳起來按住空白鍵，飛高再按 K");
        }
    }
}