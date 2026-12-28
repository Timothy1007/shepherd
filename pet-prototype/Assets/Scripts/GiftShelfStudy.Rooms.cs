using UnityEngine;

namespace PetProto.ToyFactory
{
    public sealed partial class GiftShelfStudy
    {
        // Separate collision lanes horizontally, with enough space for a full camera width.
        const float Hall=32, Walk=64, Plate=Hall+6.8f, StartCart=Hall+3.6f;
        const float Rise=.66f, FadeTime=.19f;
        readonly BoxCollider[] steps=new BoxCollider[5];
        readonly Transform[] rollers=new Transform[2];
        BoxCollider wagon;
        Transform curtain, weight, vista;
        SpriteRenderer veil;
        bool pushing, returnedFromHall;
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

        void Path(float x,float y,float end,float height)
        {
            var span=new Vector2(end-x,height-y);
            var normal=Vector2.Perpendicular(span.normalized);
            var mid=new Vector2(x,y)+span*.5f;
            float angle=Mathf.Atan2(span.y,span.x)*Mathf.Rad2Deg;
            var center=mid-normal*.5f;
            Solid("Walkway",center.x,center.y,span.magnitude+.03f,1,angle);
            Rail(mid.x,mid.y-2.13f,span.magnitude+.25f,3.7f,Ink,-25,null,angle);
            for(int i=0;i<3;i++)
            {
                var line=mid-normal*(i==0?.22f:i==1?.115f:.025f);
                Rail(line.x,line.y,span.magnitude+.2f,i==0?.45f:i==1?.2f:.05f,i==0?Ink:i==1?Plank:Rim,-24+i,null,angle);
            }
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
            for(int i=0;i<steps.Length;i++)
            {
                float x=5.55f-1.47f*i, top=(i+1)*Rise, width=i==4?2:1.55f;
                steps[i]=Solid("Hanging step",x,top-.09f,width,.18f);
                Deck(x,top,width);
                foreach(float sign in new[]{-1f,1f})
                    Rail(x+sign*(width*.5f-.12f),top+2.5f,.022f,5,Plank,-40);
            }

            var sky=Resources.Load<Texture2D>("Cozy/KingdomVista");
            var hall=Resources.Load<Texture2D>("Cozy/SortingHall");
            Piece(Cut(hall,0,0,1,1),1,-80,38,2.6f,22,12,new Color(.78f,.74f,.94f));
            Path(Hall,0,Hall+12.4f,0);
            Solid("End wall",44.6f,2,.4f,6);
            Solid("Return",31.8f,2,.4f,6);
            var gold=new Color(.94f,.69f,.41f);
            for(int i=0;i<4;i++)
            {
                float x=32+i*4.1f;
                Rail(x,2.6f,.22f,6,Ink,-54);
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
            Path(Walk,0,67,0);
            Path(67,0,71,-1.25f);
            Path(71,-1.25f,73,-1.25f);
            Path(73,-1.25f,78,1.1f);
            Path(78,1.1f,82,1.1f);
            for(int i=0;i<7;i++)
            {
                float x=64+i*3;
                Rail(x,-1.5f,.16f,4.8f,Plank,-43);
                Piece(cog,1,-41,x,.9f,.36f,.36f,Ink);
            }
            veil=Piece(glint,1,100,0,0,32,18,Color.clear);
        }

        void ResetRooms()
        {
            Room=0;
            foreach(var plane in planes) plane.Value.gameObject.SetActive(true);
            returnedFromHall=pushing=false;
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
            bool backward=index<Room;
            Room=index;
            Wide=false;
            float x=index==0?0:index==1?(backward?40.1f:33.2f):65.2f;
            float y=index==0?7.5f:0;
            Player.Teleport(new Vector3(x,y+.02f,Lane),0);
            facing=backward?-1:1;
            trackingX=trackingSpeed=preview=roomVelocity=0;
            roomX=previousX=x;
            roomY=level=y;
            snapCompanion=true;
            returnedFromHall=true;
            caption=1.65f;
            foreach(var plane in planes)
                if(plane.Key!=1) plane.Value.gameObject.SetActive(index==0);
        }

        public void Travel(SideInput input,float dt)
        {
            caption=Mathf.Max(0,caption-dt);
            pushing=false;
            if(fade>0)
            {
                float before=fade;
                fade=Mathf.Max(0,fade-dt);
                if(before>FadeTime && fade<=FadeTime) EnterRoom(destination);
                return;
            }
            destination=Room;
            if(Room==0)
            {
                for(int i=0;i<steps.Length;i++) steps[i].enabled=Route.Position.y+.035f>=(i+1)*Rise;
                Route.Play(input,dt);
                if(Route.Arrived && Route.Position.y>=7.47f && Mathf.Abs(Route.Position.x)<.83f &&
                   Player.Grounded && (!returnedFromHall || input.Use)) destination=1;
            }
            else
            {
                float x=Player.transform.position.x;
                if(input.X!=0) facing=input.X>0?1:-1;
                if(Room==1)
                {
                    pushing=input.X>0 && Player.Grounded && !input.Jump && x>cartX-1.09f && x<cartX-.56f && cartX<Plate;
                    float previousOpening=opening;
                    if(pushing) cartX=Mathf.Min(Plate,cartX+dt*1.6f);
                    if(cartX>=Plate) opening=Mathf.Min(1,opening+dt/1.6f);
                    if(pushing || previousOpening!=opening) AdjustCart();
                }
                Player.Step(dt,Vector3.right*input.X,input.Jump,pushing?1.6f:SideSpeed);
                if(x<Room*32+.55f) destination=Room-1;
                if(Room==1 && opening>=1 && x>41.1f && x<43.35f) destination=2;
            }
            if(destination!=Room) fade=2*FadeTime;
        }

        void AnnexCamera(ref Vector3 focus,float dt,float half)
        {
            float left=Room*32, right=left+(Room==1?12.4f:18);
            float edge=Mathf.Min(half,(right-left)*.5f);
            float target=Mathf.Clamp(Player.transform.position.x+preview,left+edge,right-edge);
            roomX=Mathf.Clamp(Mathf.Lerp(roomX,target,1-Mathf.Exp(-13*dt)),left+edge,right-edge);
            roomY=Mathf.SmoothDamp(roomY,Player.GroundLevel*.82f,ref roomVelocity,.19f,9,dt);
            focus.x=roomX;
            focus.y=CameraRise+roomY;
            vista.localPosition=new Vector3(73+(focus.x-73)*.66f,2,0);
        }

        void RoomHud()
        {
            string hint=caption>0 ? (Room==1?"配重房":Room==2?"王國外廊":"包裝間")
                : Room==1 && cartX<Plate ? "向右推車，壓住金色踏板"
                : Room==0 && returnedFromHall && Route.Position.y>7.45f && Mathf.Abs(Route.Position.x)<.83f ? "E  進入配重房" : "";
            if(hint!="") GUI.Box(new Rect(Screen.width/2-110,30,220,30),hint);
        }
    }
}
