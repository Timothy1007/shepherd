using UnityEngine;

namespace PetProto.ToyFactory
{
    public enum Stuffing { Empty, Cotton, Button }

    // Greybox trial, reached only with F4: the hero is a pillowcase, and what is put inside changes the body.
    // Everything here is limited to this room, so the other rooms keep the feel the player approved.
    // The room itself is in StuffRoom.cs. Design: docs/design/TOY_SIDE_STUFFING.md
    public sealed partial class GiftShelfStudy
    {
        // Rise is what Mofu manages with this weight. Drift is how far wind carries it, relative to walking speed.
        struct Body
        {
            public float pace, jump, rise, drift, width, height;
        }

        static readonly Body[] bodies=
        {
            new Body { pace=1, jump=.95f, rise=FlightRise, drift=1.4f, width=1, height=1 },
            new Body { pace=.94f, jump=1.2f, rise=3.4f, drift=2, width=1.3f, height=1.14f },
            new Body { pace=.72f, jump=.6f, rise=1.1f, drift=.2f, width=1.16f, height=.94f },
        };

        const float FlatHeight=.42f, FlatWidth=1.4f, FlatLook=.46f;
        const float GlideFall=1.1f, GlideGrip=40;
        // Letting go of a heavy hero is an attack from above, so it must be clearly faster than a normal fall.
        const float SlamFall=15, SlamGrip=80, SmashSpeed=9;
        // Only a real drop bounces. A plain jump with cotton inside lands at about 6.9 m/s.
        const float BounceSpeed=7.4f, BounceKeep=.5f;
        const float Reach=.75f, SwapSeconds=.2f;

        Stuffing stuffing;
        bool swapWanted, slamming, flat, bounced;
        float previousRise, swapTime;
        SpriteRenderer filling;
        readonly Sprite[] fillings=new Sprite[3];

        public Stuffing Inside => stuffing;
        public bool Gliding { get; private set; }
        Body Shape => bodies[(int)stuffing];

        /// <summary>The one stuffing key: take what is in reach, otherwise spit out what is inside.</summary>
        public void SwapStuffing() => swapWanted=Room==StuffRoom;

        void ResetStuffing()
        {
            stuffing=Stuffing.Empty;
            swapWanted=slamming=bounced=Gliding=false;
            previousRise=swapTime=0;
            Flatten(false);
        }

        void Flatten(bool wanted)
        {
            if(flat==wanted) return;
            flat=wanted;
            float height=flat?FlatHeight:FactoryPlayer.Height;
            Player.Shape.height=height;
            Player.Shape.center=Vector3.up*height*.5f;
        }

        void StepBody(SideInput input,float dt)
        {
            swapTime=Mathf.Max(0,swapTime-dt);
            if(input.X!=0) facing=input.X>0?1:-1;
            if(swapWanted) Swap();
            swapWanted=false;
            var foot=Player.transform.position;
            Flatten(stuffing==Stuffing.Empty && InSlot(foot));

            bool carried=Flying;
            StepFlight(input,dt,Shape.rise);
            bool heavy=stuffing==Stuffing.Button;
            if(heavy && carried && !Flying) slamming=true;
            if(!heavy || Player.Grounded) slamming=false;
            Gliding=stuffing==Stuffing.Empty && Rescued && holdingJump && !Player.Grounded && !Flying && flightLeft<=0;
            if(slamming) { Flying=false; Player.Lift(-SlamFall,SlamGrip,dt); }
            // The controller holds a standing hero to the floor, so the first push has to be immediate.
            else if(stuffing==Stuffing.Cotton && InUpdraft(foot)) Player.Lift(UpdraftRise,Player.Grounded?1000:FlightGrip,dt);
            else if(Gliding) Player.Lift(-GlideFall,GlideGrip,dt);

            float pace=SideSpeed*Shape.pace;
            float gust=InHeadwind(foot)?-SideSpeed*Shape.drift:0;
            Player.Step(dt,Vector3.right*(input.X*pace+gust)/pace,input.Jump && !Flying && !slamming,pace);

            float rise=Player.Velocity.y;
            // The shared controller has one jump height. Correct the speed on the step where the jump starts.
            if(previousRise<1 && rise>3 && !Flying && !bounced && !InUpdraft(foot))
                Player.Lift(Mathf.Sqrt(2*FactoryPlayer.Gravity*Shape.jump),1000,dt);
            bounced=false;
            if(Player.Grounded && previousRise<-1) Land(-previousRise,dt);
            previousRise=Player.Grounded?0:rise;
        }

        void Land(float speed,float dt)
        {
            if(stuffing==Stuffing.Button && speed>=SmashSpeed)
            {
                bool broke=SmashLid();
                Strike(Player.transform.position.x,Player.transform.position.y,broke?FactorySound.Wood:FactorySound.PutDown,
                    broke?BreakHold:HitHold);
            }
            if(stuffing!=Stuffing.Cotton || speed<BounceSpeed) return;
            Player.Lift(speed*BounceKeep,1000,dt);
            bounced=true;
            Route.Feedback(FactorySound.Cloth);
        }

        void Swap()
        {
            if(flat) return;
            var foot=Player.transform.position;
            var taken=TakeNearby(foot);
            if(taken==Stuffing.Empty && stuffing==Stuffing.Empty) return;
            if(stuffing!=Stuffing.Empty) Drop(stuffing,foot);
            stuffing=taken;
            slamming=false;
            swapTime=SwapSeconds;
            Route.Feedback(FactorySound.Cloth);
        }

        void BuildFilling()
        {
            fillings[(int)Stuffing.Cotton]=looseTuft;
            fillings[(int)Stuffing.Button]=button;
            filling=Piece(button,1,2,0,0,.3f,.3f,Color.white);
        }

        // Placeholder look: the drawn hero is stretched from the feet, with the filling showing on the belly.
        // An attack picks its own drawing later in the frame, so that one is shaped after it.
        void ShapeBody(bool swinging)
        {
            filling.enabled=Room==StuffRoom && stuffing!=Stuffing.Empty;
            if(Room!=StuffRoom || swinging!=(swing>0)) return;
            float wide=flat?FlatWidth:Shape.width, tall=flat?FlatLook:Shape.height;
            float puff=.22f*Mathf.Sin(Mathf.PI*swapTime/SwapSeconds);
            if(Gliding) { wide*=1.22f; tall*=.86f; }
            if(slamming) { wide*=.9f; tall*=1.12f; }
            wide*=1+puff;
            tall*=1-puff*.6f;
            var body=character.transform;
            float ground=Player.transform.position.y;
            body.position=new Vector3(body.position.x,ground+(body.position.y-ground)*tall,body.position.z);
            body.localScale=Vector3.Scale(body.localScale,new Vector3(wide,tall,1));
            if(!filling.enabled) return;
            filling.sprite=fillings[(int)stuffing];
            float size=stuffing==Stuffing.Button?.27f:.34f;
            filling.transform.localScale=Vector3.one*(size/filling.sprite.bounds.size.x);
            filling.transform.position=new Vector3(body.position.x+facing*.03f,ground+.2f*tall,filling.transform.position.z);
        }
    }
}
