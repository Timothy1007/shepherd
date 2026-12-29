using UnityEngine;

namespace PetProto.ToyFactory
{
    // The greybox course for the three bodies. Left to right: slot, high ledge, cracked lid, headwind,
    // pressure plate, wide gap, updraft. Each body is needed more than once and in a different way.
    // Nothing here is saved, and no door leads in or out.
    public sealed partial class GiftShelfStudy
    {
        public const int StuffRoom=7;
        public const float StuffLeft=StuffRoom*32, StuffWidth=49;
        const float StuffView=7.2f, WallTop=13;

        // All positions below are measured from the left wall.
        const float SlotStart=5, SlotEnd=6.6f, SlotHeight=.52f;
        // Out of reach for an empty hero with Mofu, comfortable with cotton.
        const float LedgeStart=11, LidStart=13.4f, LidEnd=15, LedgeTop=3.6f;
        const float ArchHeight=2.2f, GateWall=16;
        const float WindStart=18, WindEnd=22;
        const float PlateX=24, PlateHalf=.6f, GateX=27;
        // Wider than a jump plus a full flight, so the last part has to be glided.
        const float GapStart=29, GapEnd=39.5f, GapDepth=-3;
        const float VentStart=43.2f, VentEnd=45, VentTop=6.8f, ShelfStart=45.4f, ShelfTop=6;
        const float UpdraftRise=3.4f, GateSpeed=2.2f;

        struct Bin
        {
            public float x, y;
            public Stuffing kind;
            public Bin(float x,float y,Stuffing kind) { this.x=x; this.y=y; this.kind=kind; }
        }

        // Bins never run out, so nothing the player spits out can block the course.
        static readonly Bin[] bins=
        {
            new Bin(8.4f,0,Stuffing.Cotton), new Bin(12.1f,LedgeTop,Stuffing.Button),
            new Bin(16.8f,0,Stuffing.Button), new Bin(41.3f,0,Stuffing.Cotton),
        };

        // One spat-out piece of each kind stays on the floor.
        sealed class Loose
        {
            public SpriteRenderer art;
            public Vector2 at;
            public float fall;
            public bool here;
        }

        readonly Loose[] loose={null,new Loose(),new Loose()};
        readonly SpriteRenderer[] streaks=new SpriteRenderer[20];
        BoxCollider lid, stuffGate;
        Transform lidArt, gateArt, plateArt;
        SpriteRenderer prizeGlow;
        float gateOpen;

        public bool LidBroken => !lid.enabled;
        public bool StuffDone { get; private set; }

        void BuildStuffRoom()
        {
            BuildFilling();
            var stone=new Color(.25f,.21f,.38f);
            Rail(StuffLeft+StuffWidth*.5f,4,StuffWidth+30,34,new Color(.12f,.1f,.21f),-80);
            for(int i=0;i<10;i++) Rail(StuffLeft+2+i*5,4,.3f,26,new Color(.16f,.135f,.27f),-70);

            Block(-6,0,-4,WallTop);
            Block(0,GapStart,-4,0);
            Block(SlotStart,SlotEnd,SlotHeight,WallTop);
            Block(LedgeStart,LidStart,0,LedgeTop);
            Block(LidEnd,GateWall,ArchHeight,WallTop);
            Block(GateX+.3f,GateX+1.1f,2.4f,WallTop);
            Block(GapEnd,StuffWidth,-4,0);
            Block(ShelfStart,StuffWidth,0,ShelfTop);
            Block(StuffWidth,StuffWidth+6,-4,WallTop);

            lid=Solid("Cracked lid",StuffLeft+(LidStart+LidEnd)*.5f,LedgeTop-.12f,LidEnd-LidStart,.24f);
            lidArt=Group("Cracked lid",lid.transform.position.x,LedgeTop);
            Rail(0,-.12f,LidEnd-LidStart,.24f,new Color(.72f,.5f,.34f),-20,lidArt);
            foreach(float x in new[]{-.42f,.05f,.47f}) Rail(x,-.12f,.035f,.26f,Ink,-19,lidArt,x*50);

            stuffGate=Solid("Plate gate",StuffLeft+GateX+.7f,1.2f,.4f,2.4f);
            gateArt=Group("Plate gate",stuffGate.transform.position.x,0);
            Rail(0,1.2f,.4f,2.4f,new Color(.94f,.69f,.41f),-28,gateArt);
            plateArt=Group("Plate",StuffLeft+PlateX,0);
            Rail(0,.05f,PlateHalf*2,.1f,new Color(.94f,.69f,.41f),-18,plateArt);

            foreach(var bin in bins)
            {
                Rail(StuffLeft+bin.x,bin.y+.15f,.8f,.3f,stone,-14);
                Rail(StuffLeft+bin.x,bin.y+.3f,.86f,.05f,Rim,-13);
                for(int i=-1;i<=1;i++) Pile(bin.kind,StuffLeft+bin.x+i*.2f,bin.y+.4f+(i==0?.08f:0),-15);
            }
            for(int i=1;i<loose.Length;i++) loose[i].art=Pile((Stuffing)i,0,0,-10);
            for(int i=0;i<streaks.Length;i++) streaks[i]=Piece(glint,1,-12,0,0,.6f,.025f,new Color(.75f,.9f,1,.5f));
            Rail(StuffLeft+(VentStart+VentEnd)*.5f,.03f,VentEnd-VentStart,.06f,new Color(.5f,.8f,1),-18);
            prizeGlow=Piece(cog,1,-10,StuffLeft+47.4f,ShelfTop+.7f,.8f,.8f,new Color(1,.85f,.5f));

            void Block(float from,float to,float bottom,float top)
            {
                float x=StuffLeft+(from+to)*.5f, y=(bottom+top)*.5f;
                Solid("Course block",x,y,to-from,top-bottom);
                Rail(x,y,to-from,top-bottom,stone,-26);
                Rail(x,top-.03f,to-from,.06f,Rim,-25);
                Rail(x,bottom+.03f,to-from,.06f,Plank,-25);
            }
        }

        SpriteRenderer Pile(Stuffing kind,float x,float y,int order) =>
            Piece(fillings[(int)kind],1,order,x,y,kind==Stuffing.Button?.32f:.42f,kind==Stuffing.Button?.32f:.28f,Color.white);

        void ResetStuffRoom()
        {
            ResetStuffing();
            for(int i=1;i<loose.Length;i++) loose[i].here=false;
            lid.enabled=stuffGate.enabled=true;
            lidArt.gameObject.SetActive(true);
            gateOpen=0;
            StuffDone=false;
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

        static float Local(Vector3 foot) => foot.x-StuffLeft;
        static bool Between(float value,float from,float to) => value>=from && value<=to;

        // The margin lets the body go flat just before the wall and stand up only when clear of it.
        static bool InSlot(Vector3 foot) => foot.y<.2f && Between(Local(foot),SlotStart-.4f,SlotEnd+.4f);
        static bool InHeadwind(Vector3 foot) => Between(Local(foot),WindStart,WindEnd);
        static bool InUpdraft(Vector3 foot) => foot.y<VentTop && Between(Local(foot),VentStart,VentEnd);

        void StepStuffRoom(SideInput input,float dt)
        {
            StepBody(input,dt);
            StepLoose(dt);
            var foot=Player.transform.position;
            var button=loose[(int)Stuffing.Button];
            bool pressed=(stuffing==Stuffing.Button && Player.Grounded && foot.y<.2f && OnPlate(foot.x))
                || (button.here && button.at.y<.2f && OnPlate(button.at.x));
            gateOpen=Mathf.MoveTowards(gateOpen,pressed?1:0,dt*GateSpeed);
            stuffGate.enabled=gateOpen<.8f;
            gateArt.localPosition=new Vector3(stuffGate.transform.position.x,2.3f*gateOpen,0);
            plateArt.localPosition=new Vector3(StuffLeft+PlateX,pressed?-.06f:0,0);
            // Missing the gap costs only the walk back.
            if(foot.y<GapDepth) PlaceAt(StuffLeft+GapStart-.8f,0,1);
            if(Player.Grounded && foot.y>ShelfTop-.1f && Local(foot)>46.6f && !StuffDone)
            {
                StuffDone=true;
                Route.Feedback(FactorySound.Success);
            }

            bool OnPlate(float x) => Mathf.Abs(x-StuffLeft-PlateX)<PlateHalf;
        }

        // The nearest different filling in reach. Taking a loose piece removes it from the floor.
        Stuffing TakeNearby(Vector3 foot)
        {
            float nearest=Reach;
            var found=Stuffing.Empty;
            Loose piece=null;
            for(int i=1;i<loose.Length;i++)
                if(loose[i].here && Closer((Stuffing)i,loose[i].at.x,loose[i].at.y)) piece=loose[i];
            foreach(var bin in bins)
                if(Closer(bin.kind,StuffLeft+bin.x,bin.y)) piece=null;
            if(piece!=null) piece.here=false;
            return found;

            bool Closer(Stuffing kind,float x,float y)
            {
                float gap=Mathf.Abs(x-foot.x);
                if(kind==stuffing || gap>=nearest || Mathf.Abs(y-foot.y)>.6f) return false;
                nearest=gap;
                found=kind;
                return true;
            }
        }

        void Drop(Stuffing kind,Vector3 foot)
        {
            var piece=loose[(int)kind];
            piece.here=true;
            piece.at=new Vector2(foot.x,foot.y);
            piece.fall=0;
        }

        void StepLoose(float dt)
        {
            for(int i=1;i<loose.Length;i++)
            {
                var piece=loose[i];
                if(!piece.here) continue;
                piece.fall=Mathf.Min(piece.fall+dt*(i==(int)Stuffing.Button?20:5),i==(int)Stuffing.Button?14:2);
                float move=piece.fall*dt;
                const float above=.15f;
                // Starts inside the hero, so the hero's own collider is never reported.
                if(Physics.Raycast(new Vector3(piece.at.x,piece.at.y+above,Lane),Vector3.down,out var hit,above+move))
                {
                    piece.at.y=hit.point.y;
                    piece.fall=0;
                }
                else piece.at.y-=move;
                if(piece.at.y<GapDepth) piece.here=false;
            }
        }

        bool SmashLid()
        {
            if(!lid.enabled || Player.transform.position.y<LedgeTop-.2f) return false;
            float x=Local(Player.transform.position);
            if(!Between(x,LidStart-.1f,LidEnd)) return false;
            lid.enabled=false;
            lidArt.gameObject.SetActive(false);
            impact=new Vector3(lid.transform.position.x,LedgeTop,0);
            debris=.43f;
            return true;
        }

        void StuffCamera(ref Vector3 focus,float dt,float half)
        {
            float feet=Player.transform.position.y;
            float target=Mathf.Max(0,Player.Grounded?feet:Mathf.Clamp(roomY,feet-1.6f,feet+.25f));
            // Over the gap the far floor must stay in the picture, or there is nothing to aim for.
            if(Between(Local(Player.transform.position),GapStart,GapEnd)) target=Mathf.Max(0,feet-3.6f);
            roomY=Mathf.SmoothDamp(roomY,target,ref roomVelocity,.2f,14,dt);
            float x=Mathf.Clamp(Player.transform.position.x+preview,StuffLeft+half-1,StuffLeft+StuffWidth+1-half);
            roomX=Mathf.Lerp(roomX,x,1-Mathf.Exp(-13*dt));
            focus.x=roomX;
            focus.y=roomY+StuffView*.5f-1.2f;
        }

        void DrawStuffRoom()
        {
            bool here=Room==StuffRoom;
            for(int i=1;i<loose.Length;i++)
            {
                loose[i].art.enabled=here && loose[i].here;
                loose[i].art.transform.localPosition=new Vector3(loose[i].at.x,loose[i].at.y+.15f,0);
            }
            for(int i=0;i<streaks.Length;i++)
            {
                var streak=streaks[i];
                streak.enabled=here;
                if(!here) continue;
                bool up=i>=12;
                float t=Mathf.Repeat(clock*(up?.55f:.9f)+i*i*.137f,1);
                float across=Mathf.Repeat(i*.618f,1);
                streak.transform.localPosition=up
                    ? new Vector3(StuffLeft+Mathf.Lerp(VentStart+.1f,VentEnd-.1f,across),VentTop*t,0)
                    : new Vector3(StuffLeft+Mathf.Lerp(WindEnd,WindStart,t),.2f+across*3.4f,0);
                streak.transform.localRotation=Quaternion.Euler(0,0,up?90:0);
                var tint=streak.color;
                tint.a=.55f*Mathf.Sin(t*Mathf.PI);
                streak.color=tint;
            }
            prizeGlow.transform.localRotation=Quaternion.Euler(0,0,StuffDone?clock*160:clock*20);
        }

        string StuffHint()
        {
            if(caption>0) return "試驗房：塞東西變身體";
            var foot=Player.transform.position;
            float x=Local(foot);
            if(StuffDone) return "走完了！　F4 重來　R 回包裝間";
            foreach(var bin in bins)
                if(bin.kind!=stuffing && Mathf.Abs(bin.x-x)<Reach && Mathf.Abs(bin.y-foot.y)<.6f)
                    return bin.kind==Stuffing.Cotton?"K　塞進棉花":"K　塞進鈕扣";
            if(x<SlotStart && stuffing==Stuffing.Empty) return "空空的時候　能鑽過矮縫";
            if(x<LedgeStart && x>SlotEnd) return stuffing==Stuffing.Cotton?"跳起來按住空白鍵　毛球帶你飛":"";
            if(!LidBroken && x>LedgeStart && x<LidEnd && stuffing==Stuffing.Button)
                return "讓毛球拉起來　到裂板上方再放開";
            if(Mathf.Abs(x-PlateX)<1.5f && stuffing==Stuffing.Button) return "K　把鈕扣吐出來";
            if(x>GateX && x<GapStart) return "一直按住空白鍵　飛完會接著滑翔";
            return "";
        }
    }
}
