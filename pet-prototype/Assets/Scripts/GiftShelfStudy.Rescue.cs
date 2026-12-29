using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    // 01-C, the stopped lift shaft between the packing room and the counterweight room.
    // The hero arrives alone, frees Mofu from the threads and leaves with a short flight.
    // From then on Mofu follows and the flight works in every room. F9 starts here directly.
    // Design: docs/design/TOY_SIDE_RESCUE.md
    public sealed partial class GiftShelfStudy
    {
        public const int WellRoom=6;
        public const float WellLeft=WellRoom*32, WellWidth=9, WellMiddle=WellLeft+WellWidth*.5f, WellExit=11;
        const string RescueKey="mofu";
        // Doorways, measured from the left wall. The upper one opens on the counterweight room.
        const float LowerDoor=.45f, LowerArrival=.9f, UpperDoor=WellWidth+3.2f, UpperArrival=WellWidth+2.4f;

        // Flight. One full charge carries the hero about two hero heights above a normal jump.
        public const float FlightSeconds=.9f;
        const float FlightRise=2.1f, FlightGrip=26;
        // Held from the ground, the lift takes over just before the top of the jump instead of cutting it short.
        const float TakeOverSpeed=1.4f;

        // Mofu hangs too high to reach until both side threads are cut.
        const float BoundHeight=2.7f, HalfFreeHeight=2.25f, LowHeight=.72f;
        const int KnotHits=3;
        const float SideThreadY=1.2f, FreedSeconds=1.5f, WellHintSeconds=7;

        struct Ledge
        {
            public float left, right, top;
            public Ledge(float left,float right,float top) { this.left=left; this.right=right; this.top=top; }
        }

        // The first four are reachable by jumping. Every later one needs the flight.
        static readonly Ledge[] wellLedges=
        {
            new Ledge(1.7f,3,.6f), new Ledge(0,1.6f,SideThreadY),
            new Ledge(6,7.3f,.6f), new Ledge(7.4f,9,SideThreadY),
            new Ledge(0,2.1f,3.1f), new Ledge(3.7f,5.6f,4.9f), new Ledge(7,9,6.5f),
            new Ledge(0,2.2f,7.6f), new Ledge(3.9f,5.5f,9.4f),
        };

        readonly List<BoxCollider> wellBoards=new List<BoxCollider>();
        readonly Transform[] boundThreads=new Transform[3];   // left wall, right wall, overhead
        readonly bool[] threadCut=new bool[2];
        SpriteRenderer mofuKnot;
        Transform wellLift;
        int knotHits;
        float freedTime, flightLeft, flightLean, threadTug, wellHint, wellSpeed;
        Vector2 mofuAt, mofuSpeed;
        bool holdingJump;
        Vector3 haloSize;

        public bool Rescued { get; private set; }
        public bool Flying { get; private set; }
        /// <summary>Whether Mofu is on stage at all: caught in the shaft, or following after the rescue.</summary>
        public bool MofuPresent => Rescued || Room==WellRoom;

        // Where a room lies on the way through the kingdom. The shaft was added later, between 0 and 1.
        static float Stage(int room) => room==WellRoom ? .5f : room;

        void BuildWell()
        {
            Rail(WellMiddle,6,WellWidth+14,24,Ink,-60);
            PaintWell();

            Floor(WellLeft-1,WellLeft+WellWidth+1,0);
            Shaft(WellLeft-1.5f,-1,15);
            Shaft(WellLeft+WellWidth+1.5f,-1,WellExit-.1f);
            foreach(var ledge in wellLedges)
            {
                float x=WellLeft+(ledge.left+ledge.right)*.5f, width=ledge.right-ledge.left;
                wellBoards.Add(Solid("Shaft ledge",x,ledge.top-.09f,width,.18f));
                Deck(x,ledge.top,width);
            }
            // Way out: the right wall stops here.
            Floor(WellLeft+WellWidth,WellLeft+WellWidth+5,WellExit);
            Solid("Shaft end",WellLeft+WellWidth+5,WellExit+2,.4f,6);
            Doorway(WellLeft-.52f,0,new Color(.42f,.3f,.5f));
            Doorway(WellLeft+WellWidth+3.5f,WellExit,new Color(1,.73f,.36f));

            // The broken lift lies tilted on the floor. Only a picture, so it never blocks the last cut.
            wellLift=Group("Fallen lift",WellMiddle+.2f,.12f);
            wellLift.localRotation=Quaternion.Euler(0,0,-7);
            Rail(0,.02f,2.5f,.16f,Plank,-30,wellLift);
            foreach(float side in new[]{-1f,1f}) Rail(side*1.15f,.75f,.1f,1.4f,Plank,-31,wellLift);
            Rail(0,1.45f,2.4f,.1f,Plank,-31,wellLift);

            haloSize=aquaHalo.transform.localScale;
            // The flight reaches over the walls of the first two rooms, so close the space above them.
            foreach(float x in new[]{31.8f,44.6f,63.8f,82.2f}) Solid("Upper wall",x,9,.4f,8);

            void Doorway(float x,float y,Color light)
            {
                Rail(x,y+.68f,.94f,1.36f,Ink,-22);
                // Faint, or the middle of the glow burns out to a white spot.
                light.a=.3f;
                Piece(glint,1,-21,x,y+.6f,1.5f,1.7f,light).sharedMaterial=haze;
                foreach(float side in new[]{-1f,1f}) Rail(x+side*.5f,y+.7f,.09f,1.4f,Plank,-20);
                Rail(x,y+1.42f,1.2f,.12f,Plank,-20);
            }

            void Shaft(float x,float bottom,float top)
            {
                Solid("Shaft wall",x,(bottom+top)*.5f,3,top-bottom);
                Rail(x,(bottom+top)*.5f,3,top-bottom,Ink,-24);
                Rail(x+(x<WellMiddle?1.46f:-1.46f),(bottom+top)*.5f,.08f,top-bottom,Plank,-23);
            }
        }

        void ResetWell()
        {
            Rescued=Flying=holdingJump=false;
            threadCut[0]=threadCut[1]=false;
            knotHits=0;
            beatTime=0;
            for(int i=0;i<3;i++) cutAge[i]=0;
            freedTime=flightLean=threadTug=wellSpeed=wellHint=0;
            flightLeft=FlightSeconds;
            mofuAt=new Vector2(WellMiddle,BoundHeight);
            mofuSpeed=Vector2.zero;
        }

        // Saves from before the shaft existed have no key of their own, but anything beyond it implies the rescue.
        void RestoreRescue(ISet<string> keys)
        {
            foreach(string key in new[]{RescueKey,"curtain","lamp","sorter","shortcut","cookie"})
                Rescued|=keys.Contains(key);
            if(Rescued) for(int i=0;i<3;i++) cutAge[i]=PullbackTime+TailSettle;
        }

        /// <summary>Test entry: a fresh shaft with Mofu still caught.</summary>
        public void EnterWell()
        {
            Wide=false;
            ResetSide();
            enteringChute=false;
            passedSortingDesk=true;
            EnterRoom(WellRoom);
        }

        // The lower door comes from the packing room, the upper one from the counterweight room.
        Vector2 WellArrival(bool upper) => upper
            ? new Vector2(WellLeft+UpperArrival,WellExit) : new Vector2(WellLeft+LowerArrival,0);

        void SettleWell()
        {
            float feet=Player.transform.position.y;
            roomY=feet;
            wellSpeed=0;
            roomX=WellCentre(feet);
            OpenWellBoards(feet);
        }

        void OpenWellBoards(float feet)
        {
            for(int i=0;i<wellBoards.Count;i++) wellBoards[i].enabled=feet+.035f>=wellLedges[i].top;
        }

        /// <summary>The jump key as held, not just pressed. Only the flight reads it.</summary>
        public void HoldJump(bool held) => holdingJump=held;

        // Call right before Player.Step while the hero moves freely.
        void StepFlight(SideInput input,float dt)
        {
            if(Player.Grounded) flightLeft=FlightSeconds;
            bool wants=Rescued && holdingJump && !Player.Grounded && recoil<=0 && flightLeft>0;
            // Once it has started it runs on; otherwise wait until the jump itself has nearly run out.
            // A fresh key press is left to the jump, which still counts just after leaving an edge.
            Flying=wants && (Flying || (!input.Jump && Player.Velocity.y<TakeOverSpeed));
            if(!Flying) return;
            flightLeft=Mathf.Max(0,flightLeft-dt);
            Player.Lift(FlightRise,FlightGrip,dt);
        }

        void StepWell(SideInput input,float dt)
        {
            wellHint=Mathf.Max(0,wellHint-dt);
            freedTime=Mathf.Max(0,freedTime-dt);
            threadTug=Mathf.Max(0,threadTug-dt);
            if(input.X!=0) facing=input.X>0?1:-1;
            if(!Rescued) SwingMofu(dt);
            OpenWellBoards(Player.transform.position.y);
            StepFlight(input,dt);
            Player.Step(dt,Vector3.right*input.X,input.Jump && !Flying,SideSpeed);
            var foot=Player.transform.position;
            if(!Player.Grounded) return;
            if(input.X<0 && foot.y<.2f && foot.x<WellLeft+LowerDoor) destination=0;
            if(input.X>0 && foot.y>WellExit-.1f && foot.x>WellLeft+UpperDoor) destination=1;
        }

        // A loose spring, so each cut makes Mofu drop and sway instead of sliding.
        void SwingMofu(float dt)
        {
            int cut=(threadCut[0]?1:0)+(threadCut[1]?1:0);
            float side=cut==1?(threadCut[0]?.75f:-.75f):0;
            var rest=new Vector2(WellMiddle+side,cut==0?BoundHeight:cut==1?HalfFreeHeight:LowHeight);
            float step=Mathf.Min(dt,.033f);
            mofuSpeed+=((rest-mofuAt)*34-mofuSpeed*4.2f)*step;
            mofuAt+=mofuSpeed*step;
        }

        // Called at the moment the sleeve connects.
        void CutWellThreads(System.Func<float,float,bool> within)
        {
            if(Rescued) return;
            for(int i=0;i<threadCut.Length;i++)
            {
                float x=i==0?WellLeft+.45f:WellLeft+WellWidth-.45f;
                if(threadCut[i] || !within(x,SideThreadY)) continue;
                threadCut[i]=true;
                threadTug=.5f;
                // The remaining thread pulls Mofu across.
                mofuSpeed.x+=i==0?3:-3;
                Scatter(x,SideThreadY+.45f,FactorySound.Cloth);
                Strike(x,SideThreadY+.45f,FactorySound.Cloth,HitHold);
                return;
            }
            if(!threadCut[0] || !threadCut[1] || mofuAt.y>LowHeight+.35f || !within(mofuAt.x,0)) return;
            knotHits++;
            threadTug=.35f;
            mofuSpeed.x+=direction*2.4f;
            Flash(mofuKnot);
            bool last=knotHits>=KnotHits;
            Scatter(mofuAt.x,mofuAt.y,FactorySound.Cloth);
            Strike(mofuAt.x-direction*.2f,mofuAt.y,FactorySound.Cloth,last?BreakHold:HitHold);
            if(!last) return;
            Rescued=true;
            ProgressChanged(RescueKey);
            freedTime=FreedSeconds;
            wellHint=WellHintSeconds;
            hover=mofuAt;
            hoverVelocity=Vector2.zero;
            Route.Feedback(FactorySound.Success);
        }

        void PutMofu(Vector2 at,float angle)
        {
            companion.transform.position=new Vector3(at.x,at.y,companion.transform.position.z);
            companion.transform.rotation=Quaternion.Euler(0,0,angle);
            aquaHalo.transform.position=companion.transform.position;
        }

        float WellCentre(float feet) => WellMiddle+
            (feet>WellExit-1.5f?Mathf.Clamp(Player.transform.position.x-(WellLeft+WellWidth-1),0,3):0);

        void WellCamera(ref Vector3 focus,float dt)
        {
            // The shaft is narrower than the picture, so the view only travels up and down until the way out.
            float feet=Player.transform.position.y;
            float target=Player.Grounded?feet:Mathf.Clamp(roomY,feet-1.15f,feet+.25f);
            // Before the rescue Mofu must stay in the picture, also when it drops to the floor.
            if(!Rescued) target=Mathf.Min(target,.3f);
            roomY=Mathf.SmoothDamp(roomY,target,ref wellSpeed,.2f,14,dt);
            roomX=Mathf.Lerp(roomX,WellCentre(feet),1-Mathf.Exp(-6*dt));
            if(roomX<WellMiddle) roomX=WellMiddle;
            focus.x=roomX;
            focus.y=CameraRise+roomY;
        }

        string WellHint()
        {
            if(caption>0) return "停擺的升降井";
            if(!Rescued)
            {
                if(!threadCut[0] || !threadCut[1]) return "J　打斷拉住毛球的線";
                return "J　解開毛球身上的線結";
            }
            if(wellHint>0) return "跳起來後按住空白鍵　毛球帶你往上飛";
            return "";
        }
    }
}
