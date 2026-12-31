using UnityEngine;

namespace PetProto.ToyFactory
{
    public sealed partial class GiftShelfStudy
    {
        // Separate collision lanes horizontally, with enough space for a full camera width.
        const float Hall=32, Walk=64, Plate=Hall+6.8f, StartCart=Hall+3.6f;
        const float FadeTime=.34f;
        readonly Transform[] rollers=new Transform[2];
        BoxCollider wagon;
        Transform curtain, weight, vista;
        SpriteRenderer veil;
        bool pushing, transitTube;
        float mouthX;
        float opening, cartX, fade, roomX, roomY, roomVelocity, caption;
        int destination;
        public int Room { get; private set; }

        BoxCollider Solid(string label,float x,float y,float w,float h,float angle=0)
        {
            var box=new GameObject(label).AddComponent<BoxCollider>();
            box.transform.SetParent(transform,false);
            box.transform.SetPositionAndRotation(new Vector3(x,y,Lane),Quaternion.Euler(0,0,angle));
            box.size=new Vector3(w,h,2);
            return box;
        }

        // Art and collision share a single horizontal top. Only the hanging boards are one-way.
        void Floor(float x,float end,float top)
        {
            float mid=(x+end)*.5f;
            Solid("Timber",mid,top-2,end-x,4);
            Rail(mid,top-2,end-x,4,Ink,-26);
            Deck(mid,top,end-x);
        }

        readonly BoxCollider[] shelves=new BoxCollider[3];
        Transform trim, truss, brake, hatch;
        bool released;
        const float Catch=37.25f;
        void BuildBridge()
        {
            Floor(Walk,68,0);
            Floor(68,71,.54f);
            Floor(71,74,1.08f);
            Floor(74,76,.54f);
            Floor(76,79,0);
            Floor(79,82,.6f);
            trim=Group("Near packing bench",0,0);
            truss=Group("Suspended reels",0,0);
            for(int j=-1;j<=1;j++)
            {
                var edge=Piece(lowerTrim,1,8,j*10.8f,-1.06f,10.82f,1.08f,new Color(.74f,.7f,.89f,.94f));
                edge.transform.SetParent(trim,false);
                edge.flipX=j!=0;
                float x=j*6.2f;
                Rail(x,5.6f,.064f,4,Plank,-56,truss);
                Piece(cog,1,-55,x,3.63f,1.1f,1.1f,Rim).transform.SetParent(truss,false);
                Rail(x+3.1f,4.12f,6.25f,.07f,Plank,-57,truss);
            }
            for(int i=0;i<3;i++)
            {
                float x=39.69f-i*1.97f, top=1.24f+i*.58f;
                shelves[i]=Solid("Brake gantry",x,top-.09f,1.06f,.18f);
                if(i==2) hatch=Group("Folding shelf",x-.53f,top);
                if(i==2) Deck(.53f,0,1.06f,hatch);
                else Deck(x,top,1.06f);
                Rail(x,top+2.4f,.03f,4.8f,Plank,-41);
            }
            brake=Group("Pawl",35.75f,2.65f);
            Rail(0,.24f,.09f,.56f,Rim,-16,brake);
            Piece(cog,1,-15,0,.53f,.45f,.45f,new Color(1,.74f,.39f)).transform.SetParent(brake,false);
            Rail(35.75f,1.76f,.036f,2.24f,Plank,-36);
            Rail(36.5f,.64f,1.5f,.036f,Plank,-36);
            Piece(cog,1,-35,35.75f,.64f,.34f,.34f,Rim);
            Rail(Catch,.04f,1.45f,.08f,Rim,-19);
        }

        Transform Group(string label,float x,float y)
        {
            var group=new GameObject(label).transform;
            group.SetParent(planes[1],false);
            group.localPosition=new Vector3(x,y,0);
            return group;
        }

        void BuildRooms()
        {
            var sky=Resources.Load<Texture2D>("Cozy/ShelfTown");
            var hall=Resources.Load<Texture2D>("Cozy/SortingHall");
            Piece(Cut(hall,0,0,1,1),1,-80,38,2.6f,22,12,new Color(.78f,.74f,.94f));
            Floor(Hall,Hall+12.4f,0);
            Solid("End wall",44.6f,2,.4f,6);
            Solid("Return",31.8f,2,.4f,6);
            var gold=new Color(.94f,.69f,.41f);
            for(int i=0;i<4;i++)
            {
                float x=32+i*4.1f;
                Rail(x,3.6f,.22f,8,Ink,-54);
                Rail(x,3.98f,1.3f,.15f,Plank,-53);
                Piece(cog,1,-52,x,3.95f,.68f,.68f,Rim);
            }
            Piece(Cut(sky,.32f,.2f,.34f,.59f),1,-47,41.9f,1.7f,3,3.4f,Color.white);
            curtain=Group("Pleated shutter",41.9f,3.4f);
            for(int i=0;i<12;i++)
                Rail((i-5.5f)*.255f,-1.7f,.26f,3.4f,i%2==0?Plank:new Color(.26f,.18f,.38f),-42,curtain);
            Rail(0,-3.34f,3.08f,.12f,gold,-41,curtain);
            Rail(41.9f,3.52f,3.36f,.24f,Ink,-39);
            Rail(39.96f,2,.045f,4,gold,-45);
            weight=Piece(cog,1,-37,39.96f,3,.78f,.78f,gold).transform;
            Rail(Plate,.046f,1.68f,.092f,gold,-19);
            wagon=Solid("Parcel cart",StartCart,.32f,1.4f,.64f);
            var body=Group("Cart",0,0);
            body.SetParent(wagon.transform,false);
            body.localPosition=new Vector3(0,-.32f,-11-Lane);
            Deck(0,.64f,1.4f,body);
            Rail(0,.35f,1.2f,.32f,new Color(.63f,.32f,.33f),-18,body);
            Rail(0,.35f,.14f,.32f,gold,-17,body);
            for(int i=0;i<2;i++)
            {
                rollers[i]=Piece(cog,1,-16,i==0?-.45f:.45f,.2f,.4f,.4f,gold).transform;
                rollers[i].SetParent(body,false);
            }
            vista=Piece(Cut(sky,0,0,1,1),1,-80,73,2,26,13,Color.white).transform;
            Solid("Arch",63.8f,2,.4f,6);
            Solid("Balustrade",82.2f,2,.4f,6);
            BuildBridge();
            // A recessed landing at the left edge signals the way back before the camera stops.
            foreach(float entrance in new[]{Hall,Walk})
            {
                Rail(entrance+.35f,1.56f,1.94f,3.12f,Ink,-34);
                Rail(entrance+.35f,2.97f,2.2f,.22f,Plank,-33);
                Rail(entrance+1.26f,1.47f,.14f,2.94f,Plank,-32);
                Rail(entrance+.14f,1.42f,.5f,3.08f,Ink,7);
                Rail(entrance+.42f,1.42f,.045f,2.99f,Rim,8);
                Piece(cog,1,-30,entrance+1.25f,2.94f,.43f,.43f,Rim);
                Piece(glint,1,-31,entrance+1.25f,2.94f,1.5f,1.5f,new Color(.7f,.5f,1,.58f)).sharedMaterial=haze;
            }
            veil=Piece(glint,1,100,0,0,32,18,Color.clear);
        }

        void ResetRooms()
        {
            Room=0;
            foreach(var plane in planes) plane.Value.gameObject.SetActive(true);
            hatch.localRotation=Quaternion.identity;
            released=transitTube=pushing=false;
            brake.localRotation=Quaternion.Euler(0,0,38);
            trim.gameObject.SetActive(false);
            truss.gameObject.SetActive(false);
            fade=caption=opening=0;
            cartX=StartCart;
            AdjustCart();
        }

        void AdjustCart()
        {
            float liftAmount=Mathf.SmoothStep(0,1,opening);
            curtain.localScale=new Vector3(1,1-.98f*liftAmount,1);
            weight.localPosition=new Vector3(39.96f,3-2.53f*liftAmount,0);
            wagon.transform.position=new Vector3(cartX,.32f-.56f*liftAmount,Lane);
            foreach(var roller in rollers) roller.localRotation=Quaternion.Euler(0,0,-280*(cartX-StartCart));
            Physics.SyncTransforms();
        }

        void EnterRoom(int index)
        {
            int origin=Room;
            bool backward=Stage(index)<Stage(Room);
            Room=index;
            trim.gameObject.SetActive(index!=0 && index!=WellRoom && index!=StuffRoom && index!=BoxRoom);
            truss.gameObject.SetActive(index==2);
            Wide=false;
            float x=index==0?16.1f:index==1?(backward?41.42f:32.42f):64.42f;
            float y=0;
            if(index==WellRoom)
            {
                var arrival=WellArrival(backward);
                x=arrival.x;
                y=arrival.y;
            }
            else if(index>=3 || (index==2 && origin>=3))
            {
                x=index*32+1.45f;
                if(index==2) { x=origin==3?78.5f:80.75f; y=origin==3?0:.6f; }
                if(index==3 && origin==4) { x=111.75f; y=2.52f; }
                if(index==4 && origin==3) x=130.5f;
                if(index==4 && origin==5) { x=144; y=2.52f; }
                if(index==5 && origin==StuffRoom) x=WorkshopDoor;
                if(index==StuffRoom && stuffing==Stuffing.Empty) stuffing=Stuffing.Cotton;
            }
            Player.Teleport(new Vector3(x,y+.02f,Lane),0);
            facing=backward?-1:1;
            trackingX=trackingSpeed=preview=roomVelocity=0;
            roomX=previousX=x;
            roomY=level=y;
            snapCompanion=true;
            if(index==WellRoom) SettleWell();
            if(index==0)
            {
                trackingX=x;
                foreach(var board in packingBoards) board.enabled=true;
            }
            if(origin==StuffRoom || index==StuffRoom)
            {
                Flying=false;
                flightLeft=FlightSeconds;
                mouthX=index==StuffRoom?WorkshopReturn:WorkshopDoor;
            }
            else if(transitTube) mouthX=index==2 ? (origin==3?78.05f:80.78f)
                : index==3 ? (origin==2?97:112)
                : index==4 ? (origin==2?129:origin==3?130.75f:144.8f) : 161;
            caption=1.65f;
            foreach(var plane in planes)
                if(plane.Key!=1) plane.Value.gameObject.SetActive(index==0);
        }

        public void Travel(SideInput input,float dt,bool attack=false)
        {
            caption=Mathf.Max(0,caption-dt);
            pushing=false;
            if(fade>0)
            {
                float before=fade;
                fade=Mathf.Max(0,fade-dt);
                if(before>FadeTime && fade<=FadeTime)
                {
                    EnterRoom(destination);
                    Player.Step(0.015f,Vector3.zero,false);
                }
                else if(!transitTube)
                {
                    float direction=fade>FadeTime ? Mathf.Sign(Stage(destination)-Stage(Room)) : facing;
                    float pace=fade>FadeTime ? 1.55f : 2.4f;
                    Player.Step(dt,Vector3.right*direction,false,pace);
                }
                return;
            }
            if(HoldImpact(ref input,dt,ref attack)) return;
            if(Room==0 && enteringChute)
            {
                DescendChute(dt);
                return;
            }
            StepSwat(input,dt,attack && !Boxed);
            StepEncounter(dt);
            destination=Room;
            if(Room==WellRoom) StepWell(input,dt);
            else if(Room==StuffRoom) StepStuffRoom(input,dt);
            else if(Room==BoxRoom) StepOpening(input,dt);
            else if(Room==0)
            {
                PackingInput(ref input,dt);
                StepMill(input,dt);
                if(Route.Position.y>-.06f && Route.Position.x>MillExit && Player.Grounded && input.X>0) destination=WellRoom;
            }
            else
            {
                float x=Player.transform.position.x;
                if(input.X!=0) facing=input.X>0?1:-1;
                if(Room==1)
                {
                    float foot=Player.transform.position.y;
                    foreach(var board in shelves)
                        board.enabled=(!released || board!=shelves[2]) && foot+.035f>=board.transform.position.y+.09f;
                    if(released) hatch.localRotation=Quaternion.RotateTowards(hatch.localRotation,Quaternion.Euler(0,0,-90),dt*270);
                    if(!released && input.Use && cartX>=Catch && foot>=2.38f && Mathf.Abs(x-35.75f)<.85f)
                    {
                        released=true;
                        brake.localRotation=Quaternion.Euler(0,0,-52);
                    }
                    float limit=released?Plate:Catch;
                    pushing=foot<.25f && input.X>0 && Player.Grounded && !input.Jump && x>cartX-1.09f && x<cartX-.56f && cartX<limit;
                    float previousOpening=opening;
                    if(pushing) cartX=Mathf.Min(limit,cartX+dt*1.6f);
                    if(cartX>=Plate) opening=Mathf.Min(1,opening+dt/1.6f);
                    if(pushing || previousOpening!=opening) AdjustCart();
                    if(previousOpening<1 && opening>=1) ProgressChanged("curtain");
                }
                if(Room>=2) StepDispatch(input,dt);
                if(ridingCab) { Flying=false; return; }
                StepFlight(input,dt);
                Player.Step(dt,Vector3.right*input.X,input.Jump && !Flying,pushing?1.6f:SideSpeed);
                if(Room<=2 && x<Room*32+.91f && input.X<0 && Player.Grounded) destination=Room==1?WellRoom:Room-1;
                if(Room==1 && opening>=1 && x>40.98f && x<43.35f && Player.Grounded && input.X>0) destination=2;
            }
            if(recoil>0) destination=Room;
            if(destination!=Room)
            {
                transitTube=Stage(Room)>=3 || Stage(destination)>=3;
                mouthX=Room==StuffRoom ? Player.transform.position.x : destination==StuffRoom ? WorkshopDoor
                    : Room==2 ? (destination==3?78.05f:80.78f)
                    : Room==3 ? (destination==2?97:112)
                    : Room==4 ? (destination==2?129:destination==3?130.75f:144.8f) : 161;
                fade=2*FadeTime;
                swing=buffer=0;
            }
        }

        void AnnexCamera(ref Vector3 focus,float dt,float half)
        {
            float left=Room*32, right=left+(Room==1?12.4f:18);
            float edge=Mathf.Min(half,(right-left)*.5f);
            float target=Mathf.Clamp(Player.transform.position.x+preview,left+edge,right-edge);
            roomX=Mathf.Clamp(Mathf.Lerp(roomX,target,1-Mathf.Exp(-13*dt)),left+edge,right-edge);
            roomY=Mathf.SmoothDamp(roomY,Player.GroundLevel*(Room==1?.38f:Room==4?.26f:.82f),ref roomVelocity,.19f,9,dt);
            focus.x=roomX;
            focus.y=CameraRise+roomY;
            float middle=Room==1?38:Room*32+9;
            trim.localPosition=new Vector3(middle-(focus.x-middle)*.32f,Mathf.Min(0,focus.y-Eye.orthographicSize+.61f),0);
            if(Room>=3) dispatchSky[Room-3].localPosition=new Vector3(middle+(focus.x-middle)*.5f,3,0);
            truss.localPosition=new Vector3(73+(focus.x-73)*.31f,0,0);
            vista.localPosition=new Vector3(Room==2?73+(focus.x-73)*.66f:73,2,0);
        }

        void RoomHud()
        {
            if(fade>0) return;
            if(Room==BoxRoom) { OpeningHud(); return; }
            string hint=Room==WellRoom ? WellHint() : Room==StuffRoom ? StuffHint() : Room==0 && PackingHint()!=null ? PackingHint() : Room>=2 ? DispatchHint() : caption>0 ? (Room==1?"配重房":Room==2?"王國外廊":"包裝間")
                : Room==1 && cartX>=Catch && !released ? (Player.transform.position.y>2.38f ? "E  鬆開棘輪" : "車輪卡住了，棘輪在上方")
                : Room==1 && cartX<Plate ? "向右推車"
                : "";
            if(wakePulse>0) hint=Vitals.Progress.AtLamp?"在美夢燈旁醒來":"回到包裝間";
            if(hint!="") GUI.Box(new Rect(Screen.width/2-165,30,330,30),hint);
        }
    }
}
