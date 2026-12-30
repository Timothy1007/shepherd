using UnityEngine;

namespace PetProto.ToyFactory
{
    public enum Stuffing { Empty, Cotton, Button }

    // Greybox trial, reached only with F4: the hero is a pillowcase, and what is put inside changes the weight.
    // Mofu carries the other filling and throws it over on one key, also in mid-air.
    // Everything here is limited to this room, so the other rooms keep the feel the player approved.
    // The room itself is in StuffRoom.cs. Design: docs/design/TOY_SIDE_STUFFING.md
    public sealed partial class GiftShelfStudy
    {
        // Rise is what Mofu manages with this weight.
        struct Body
        {
            public float pace, jump, rise, width, height;
        }

        static readonly Body[] bodies=
        {
            new Body { pace=1, jump=.95f, rise=FlightRise, width=1, height=1 },
            new Body { pace=1, jump=1.2f, rise=3.4f, width=1.3f, height=1.14f },
            new Body { pace=.78f, jump=.6f, rise=1.1f, width=1.16f, height=.94f },
        };

        // Holding the jump key keeps a light hero floating, which leaves time to pick a target below.
        const float FloatFall=1.6f, FloatGrip=40;
        const float SlamFall=17, SlamGrip=110;
        // The throw is visible but short enough that the slam still feels like the key press.
        const float ThrowSeconds=.09f, SwapSeconds=.2f;
        // After a slam, going light again throws the hero back up. The higher the fall, the higher the return.
        const float PopWindow=.5f, PopBase=1.3f, PopGain=.4f, PopLimit=3.2f;
        // A slam reaches sideways and grows with the drop.
        const float SlamReach=.95f, SlamReachGain=.24f, SlamReachLimit=2.3f, StrongDrop=2.6f, SlamStep=.6f;
        const float RingSeconds=.28f, LongFlight=1.6f;

        Stuffing stuffing;
        bool swapWanted, slamming, popped;
        float previousRise, swapTime, throwLeft, slamFrom, lastDrop, popLeft, ringTime, ringReach;
        Vector2 ringAt;
        SpriteRenderer filling, spare;
        readonly SpriteRenderer[] rings=new SpriteRenderer[2];
        readonly Sprite[] fillings=new Sprite[3];

        public Stuffing Inside => stuffing;
        public bool Slamming => slamming;
        Body Shape => bodies[(int)stuffing];
        static Stuffing Other(Stuffing kind) => kind==Stuffing.Cotton?Stuffing.Button:Stuffing.Cotton;

        /// <summary>The one stuffing key. Mofu throws the filling it carries and takes back the old one.</summary>
        public void SwapStuffing() => swapWanted=Room==StuffRoom;

        void ResetStuffing()
        {
            stuffing=Stuffing.Empty;
            swapWanted=slamming=popped=false;
            previousRise=swapTime=throwLeft=popLeft=ringTime=lastDrop=0;
        }

        void StepBody(SideInput input,float dt)
        {
            swapTime=Mathf.Max(0,swapTime-dt);
            popLeft=Mathf.Max(0,popLeft-dt);
            ringTime=Mathf.Max(0,ringTime-dt);
            if(input.X!=0) facing=input.X>0?1:-1;
            // A press during the fall is kept for the landing, so the way back up is easy to time.
            if(swapWanted && throwLeft<=0 && tossTarget==null && !slamming)
            {
                swapWanted=false;
                throwLeft=ThrowSeconds;
                Route.Feedback(FactorySound.Throw);
            }
            if(throwLeft>0 && (throwLeft-=dt)<=0) ChangeBody(dt);

            bool carried=Flying;
            StepFlight(input,dt,Shape.rise);
            if(Player.Grounded) flightLeft=FlightSeconds*(FlightUpgraded?LongFlight:1);
            if(stuffing==Stuffing.Button && carried && !Flying) BeginSlam();
            if(slamming)
            {
                Flying=false;
                Player.Lift(-SlamFall,SlamGrip,dt);
            }
            else if(stuffing==Stuffing.Cotton && holdingJump && !Player.Grounded && !Flying && Player.Velocity.y<-FloatFall)
                Player.Lift(-FloatFall,FloatGrip,dt);

            float pace=SideSpeed*Shape.pace;
            Player.Step(dt,Vector3.right*input.X,input.Jump && !Flying && !slamming,pace);

            float rise=Player.Velocity.y;
            // The shared controller has one jump height. Correct the speed on the step where the jump starts.
            if(previousRise<1 && rise>3 && !Flying && !popped) Launch(Shape.jump,dt);
            popped=false;
            if(slamming && Player.Grounded) LandSlam();
            previousRise=Player.Grounded?0:rise;
        }

        void Launch(float height,float dt) => Player.Lift(Mathf.Sqrt(2*FactoryPlayer.Gravity*height),1000,dt);

        void ChangeBody(float dt)
        {
            stuffing=Other(stuffing);
            swapTime=SwapSeconds;
            Route.Feedback(FactorySound.Cloth);
            if(stuffing==Stuffing.Button)
            {
                if(!Player.Grounded) BeginSlam();
                return;
            }
            if(!Player.Grounded || popLeft<=0) return;
            popLeft=0;
            popped=true;
            Launch(Mathf.Min(PopLimit,PopBase+PopGain*lastDrop),dt);
        }

        void BeginSlam()
        {
            Flying=false;
            slamming=true;
            slamFrom=Player.transform.position.y;
        }

        void LandSlam()
        {
            slamming=false;
            var foot=Player.transform.position;
            lastDrop=Mathf.Max(0,slamFrom-foot.y);
            popLeft=PopWindow;
            ringReach=Mathf.Min(SlamReachLimit,SlamReach+SlamReachGain*lastDrop);
            ringTime=RingSeconds;
            ringAt=foot;
            int power=(lastDrop<SlamStep?0:lastDrop<StrongDrop?1:2)+(SlamUpgraded?1:0);
            if(power==0) return;
            bool broke=SlamHits(foot,ringReach,power);
            Strike(foot.x,foot.y,broke?FactorySound.Wood:FactorySound.PutDown,broke?BreakHold:HitHold);
        }

        void BuildFilling()
        {
            fillings[(int)Stuffing.Cotton]=looseTuft;
            fillings[(int)Stuffing.Button]=button;
            filling=Piece(button,1,2,0,0,.3f,.3f,Color.white);
            spare=Piece(button,1,3,0,0,.3f,.3f,Color.white);
            for(int i=0;i<rings.Length;i++) rings[i]=Piece(glint,1,4,0,0,1,1,new Color(1,.88f,.66f));
        }

        // Placeholder look: the drawn hero is stretched from the feet, with the filling showing on the belly.
        // An attack picks its own drawing later in the frame, so that one is shaped after it.
        void ShapeBody(bool swinging)
        {
            bool here=Room==StuffRoom && stuffing!=Stuffing.Empty;
            filling.enabled=here;
            if(!here || swinging!=(swing>0)) return;
            float wide=Shape.width, tall=Shape.height;
            float puff=.22f*Mathf.Sin(Mathf.PI*swapTime/SwapSeconds);
            float squash=ringTime/RingSeconds;
            if(slamming) { wide*=.86f; tall*=1.2f; }
            wide*=1+puff+.3f*squash;
            tall*=1-puff*.6f-.3f*squash;
            var body=character.transform;
            float ground=Player.transform.position.y;
            body.position=new Vector3(body.position.x,ground+(body.position.y-ground)*tall,body.position.z);
            body.localScale=Vector3.Scale(body.localScale,new Vector3(wide,tall,1));
            ShowFilling(filling,stuffing,new Vector2(body.position.x+facing*.03f,ground+.2f*tall),1);
        }

        void ShowFilling(SpriteRenderer item,Stuffing kind,Vector2 at,float scale)
        {
            item.sprite=fillings[(int)kind];
            float size=(kind==Stuffing.Button?.27f:.34f)*scale;
            item.transform.localScale=Vector3.one*(size/item.sprite.bounds.size.x);
            item.transform.position=new Vector3(at.x,at.y,item.transform.position.z);
        }

        // Drawn after Mofu has been placed: the spare hangs from its paws and flies to the hero when thrown.
        void DrawFillings()
        {
            bool here=Room==StuffRoom && stuffing!=Stuffing.Empty;
            // An empty-pawed Mofu right after a throw shows where the filling went.
            spare.enabled=here && tossRest<=0;
            if(here)
            {
                Vector2 paws=(Vector2)companion.transform.position+new Vector2(0,Flying?.3f:-.3f);
                Vector2 belly=filling.transform.position;
                ShowFilling(spare,Other(stuffing),throwLeft>0?Vector2.Lerp(belly,paws,throwLeft/ThrowSeconds):paws,.85f);
            }
            float t=1-ringTime/RingSeconds;
            for(int i=0;i<rings.Length;i++)
            {
                var ring=rings[i];
                ring.enabled=here && ringTime>0;
                if(!ring.enabled) continue;
                float length=ringReach*Mathf.Lerp(.35f,.7f,t);
                ring.transform.localPosition=new Vector3(ringAt.x+(i==0?-1:1)*(ringReach*t-length*.5f*t),ringAt.y+.05f,0);
                ring.transform.localScale=new Vector3(length,.09f*(1-t),1)/glint.bounds.size.x;
                ring.color=new Color(1,.88f,.66f,1-t*t);
            }
        }
    }
}