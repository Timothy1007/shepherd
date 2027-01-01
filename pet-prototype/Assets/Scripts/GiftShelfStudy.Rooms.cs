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

        // The six dressed rooms draw their own floors, so only the collision is made here.
        void Ground(float x,float end,float top) => Solid("Timber",(x+end)*.5f,top-2,end-x,4);

        readonly BoxCollider[] shelves=new BoxCollider[3];
        Transform brake, hatch;
        bool released;
        const float Catch=37.25f;
        void BuildBridge()
        {
            Ground(Walk,68,0);
            Ground(68,71,.54f);
            Ground(71,74,1.08f);
            Ground(74,76,.54f);
            Ground(76,79,0);
            Ground(79,82,.6f);
            for(int i=0;i<3;i++)
            {
                float x=39.69f-i*1.97f, top=1.24f+i*.58f;
                shelves[i]=Solid("Brake gantry",x,top-.09f,1.06f,.18f);
                if(i<2) continue;
                hatch=Group("Folding shelf",x-.53f,top);
                Prop("shelf1",-22,.53f,0,hatch);
            }
            brake=Group("Pawl",35.75f,2.65f);
            Prop("pawl",-16,0,0,brake);
            Prop("ratchet",-31,35.75f,.64f,planes[1]);
            Prop("stop",-19,Catch,.1f,planes[1]);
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
            LoadDressing();
            var sky=RoomArt("WallShelfTown");
            Backdrop("WallSortingHall",38,2.6f,22,12,new Color(.78f,.74f,.94f));
            Ground(Hall,Hall+12.4f,0);
            Solid("End wall",44.6f,2,.4f,6);
            Solid("Return",31.8f,2,.4f,6);
            Piece(Cut(sky,.32f,.2f,.34f,.59f),1,-60,41.9f,1.7f,3,3.4f,Color.white);
            curtain=Group("Pleated shutter",41.9f,3.4f);
            Prop("curtain",-28,0,0,curtain);
            weight=Group("Counterweight",39.96f,3);
            Prop("weight",-25,0,-.37f,weight);
            Prop("cord_wood",-34,0,.6f,weight);
            Prop("plate",-19,Plate,.1f,planes[1]);
            wagon=Solid("Parcel cart",StartCart,.32f,1.4f,.64f);
            var body=Group("Cart",0,0);
            body.SetParent(wagon.transform,false);
            body.localPosition=new Vector3(0,-.32f,-11-Lane);
            Prop("cart",-18,0,.64f,body);
            for(int i=0;i<2;i++) rollers[i]=Prop("wheel_brass",-16,i==0?-.45f:.45f,.2f,body).transform;
            vista=Backdrop("WallShelfTown",73,2,26,13,new Color(.74f,.72f,.9f)).transform;            Solid("Arch",63.8f,2,.4f,6);
            Solid("Balustrade",82.2f,2,.4f,6);
            BuildBridge();
            // The lit keystone at the left edge signals the way back before the camera stops.
            foreach(float entrance in new[]{Hall,Walk}) Shine(entrance+.35f,2.84f,Lilac,1.2f);            veil=Piece(glint,1,100,0,0,32,18,Color.clear);
        }

        void ResetRooms()
        {
            Room=0;
            foreach(var plane in planes) plane.Value.gameObject.SetActive(true);
            hatch.localRotation=Quaternion.identity;
            released=transitTube=pushing=false;
            brake.localRotation=Quaternion.Euler(0,0,38);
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
                x=RoomLeft(index)+1.45f;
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
                : index==4 ? (origin==2?129:origin==3?130.75f:144.8f) : TownEntry;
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
                    : Room==4 ? (destination==2?129:destination==3?130.75f:144.8f) : TownEntry;
                fade=2*FadeTime;
                swing=buffer=0;
            }
        }

        void AnnexCamera(ref Vector3 focus,float dt,float half)
        {
            float left=RoomLeft(Room), right=left+RoomWide(Room);
            float edge=Mathf.Min(half,(right-left)*.5f);
            float target=Mathf.Clamp(Player.transform.position.x+preview,left+edge,right-edge);
            roomX=Mathf.Clamp(Mathf.Lerp(roomX,target,1-Mathf.Exp(-13*dt)),left+edge,right-edge);
            roomY=Mathf.SmoothDamp(roomY,Player.GroundLevel*(Room==1?.38f:Room==4?.26f:.82f),ref roomVelocity,.19f,9,dt);
            focus.x=roomX;
            focus.y=CameraRise+roomY;
            float middle=Room==1?38:(left+right)*.5f;
            if(Room>=3) dispatchSky[Room-3].localPosition=new Vector3(middle+(focus.x-middle)*.5f,Room==5?3.8f:3,0);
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
