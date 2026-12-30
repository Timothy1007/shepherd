using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    // F4 trial: fillings also work on other things. Cotton makes anything float, a button makes anything drop.
    // Mofu throws whatever it is carrying, which is always the opposite of what is inside the hero.
    // The rule is the same for every target, so one obstacle can be solved in several ways.
    public sealed partial class GiftShelfStudy
    {
        // A button is worth most on something in the air, so a mouse on the floor counts as this much further away.
        const float GroundPenalty=4;
        const float TossSeconds=.2f, TossRest=.45f, TossRange=7, TossBehind=.7f;
        const float BoxWidth=1.1f, BoxHeight=.7f, BoxRise=1.5f, BoxSink=1.1f, BoxFloatSeconds=12;
        // High enough that a normal flight from here reaches the treasure without the longer flight.
        const float BoxFloatHeight=6.1f;
        // A floating box glides roughly 2.5 m from one swing.
        const float BoxPush=3, BoxDrag=1.8f;
        const float DropGravity=26, DropLimit=15, HeavyDrop=2.2f, CrashReach=1.25f;
        const int HeavyPower=3;
        const float FlierSpeed=.9f, FlierTouch=.42f, FlierReturn=10;
        const float MouseFloatHeight=2.3f, MouseFloatSeconds=6, MouseWeighSeconds=4;

        sealed class FloatBox
        {
            public BoxCollider board;
            public Transform art;
            public SpriteRenderer mark;
            public Vector2 home, at;
            public float floating, fall, push, dropFrom;
            public bool weighed;
        }

        sealed class Flier
        {
            public SpriteRenderer body;
            public readonly SpriteRenderer[] wings=new SpriteRenderer[2];
            public Scrap inside;
            public float left, right, height, fall, gone;
            public Vector2 at;
            public int heading;
            public bool dropping, beaten;
        }

        readonly List<FloatBox> floatBoxes=new List<FloatBox>();
        readonly List<Flier> fliers=new List<Flier>();
        SpriteRenderer tossed, aim;
        bool tossWanted;
        float tossTime, tossRest;
        Stuffing tossKind;
        Vector2 tossStart;
        object tossTarget;

        /// <summary>Mofu throws the filling it carries at the nearest thing it would change.</summary>
        public void TossFilling() => tossWanted=Room==StuffRoom;

        void BuildThings()
        {
            foreach(float x in new[]{12.1f,27.7f})
            {
                var box=new FloatBox { home=new Vector2(StuffLeft+x,0) };
                box.board=Solid("Floating box",box.home.x,BoxHeight-.09f,BoxWidth,.18f);
                box.art=Group("Floating box",box.home.x,0);
                Rail(0,BoxHeight*.5f,BoxWidth,BoxHeight,new Color(.45f,.33f,.42f),-11,box.art);
                Rail(0,BoxHeight-.035f,BoxWidth,.07f,Rim,-10,box.art);
                foreach(float side in new[]{-.36f,.36f}) Rail(side,BoxHeight*.5f,.07f,BoxHeight,new Color(.72f,.5f,.34f),-10,box.art);
                box.mark=Piece(looseTuft,1,-9,0,BoxHeight*.5f,.46f,.32f,Color.white);
                box.mark.transform.SetParent(box.art,false);
                floatBoxes.Add(box);
            }
            // Low enough to be seen from the ground, just above the top of a flight from there.
            AddFlier(12.4f,16.6f,5.5f);
            AddFlier(28.6f,32.4f,4.2f);
            tossed=Piece(button,1,8,0,0,.3f,.3f,Color.white);
            aim=Piece(button,1,9,0,0,.3f,.3f,Color.white);

            void AddFlier(float left,float right,float height)
            {
                var flier=new Flier { left=StuffLeft+left, right=StuffLeft+right, height=height, inside=AddScrap(Vector2.zero,false) };
                flier.body=Piece(mouseBody,1,0,0,0,.6f,.6f,new Color(.7f,.85f,1));
                for(int i=0;i<2;i++) flier.wings[i]=Piece(glint,1,-1,0,0,.5f,.13f,new Color(.75f,.9f,1,.85f));
                fliers.Add(flier);
            }
        }

        void ResetThings()
        {
            tossWanted=false;
            tossTime=tossRest=0;
            tossTarget=null;
            foreach(var box in floatBoxes)
            {
                box.at=box.home;
                box.floating=box.fall=box.push=box.dropFrom=0;
                box.weighed=false;
                PlaceBox(box);
            }
            foreach(var flier in fliers) ResetFlier(flier);
        }

        static void ResetFlier(Flier flier)
        {
            flier.at=new Vector2((flier.left+flier.right)*.5f,flier.height);
            flier.heading=1;
            flier.fall=flier.gone=0;
            flier.dropping=flier.beaten=false;
        }

        void PlaceBox(FloatBox box)
        {
            box.board.transform.position=new Vector3(box.at.x,box.at.y+BoxHeight-.09f,Lane);
            box.art.localPosition=new Vector3(box.at.x,box.at.y,0);
        }

        void StepThings(float dt)
        {
            StepToss(dt);
            foreach(var box in floatBoxes) StepBox(box,dt);
            Physics.SyncTransforms();
            foreach(var flier in fliers) StepFlier(flier,dt);
        }

        void StepToss(float dt)
        {
            tossRest=Mathf.Max(0,tossRest-dt);
            if(tossTarget!=null && (tossTime-=dt)<=0)
            {
                Fill(tossTarget,tossKind);
                tossTarget=null;
            }
            // The throw to the hero comes first, otherwise one filling would be in two places.
            if(!tossWanted || tossRest>0 || throwLeft>0) return;
            tossWanted=false;
            var target=FindTarget();
            if(target==null) { Route.Feedback(FactorySound.Refuse); return; }
            tossKind=Other(stuffing);
            tossTarget=target;
            tossStart=(Vector2)companion.transform.position;
            tossTime=TossSeconds;
            tossRest=TossRest;
            Route.Feedback(FactorySound.Throw);
        }

        // Only offers things that would change, so the player never wastes a throw or has to aim.
        object FindTarget()
        {
            bool heavy=Other(stuffing)==Stuffing.Button;
            var foot=Player.transform.position;
            float nearest=float.MaxValue;
            object found=null;
            foreach(var box in floatBoxes)
                if(heavy ? box.at.y>FloorBelow(box.at)+.3f && !box.weighed : box.floating<=0) Consider(box,box.at+Vector2.up*.35f);
            foreach(var flier in fliers)
                if(heavy && !flier.beaten && !flier.dropping) Consider(flier,flier.at);
            foreach(var mouse in mice)
                if(mouse.room==Room && mouse.shells>0 && (heavy ? mouse.weighed<=0 : mouse.floating<=0))
                    Consider(mouse,new Vector2(mouse.x,mouse.lift+.35f),heavy && mouse.lift<=0?GroundPenalty:0);
            return found;

            void Consider(object thing,Vector2 at,float penalty=0)
            {
                var gap=at-new Vector2(foot.x,foot.y+.4f);
                float distance=gap.magnitude;
                if(gap.x*facing<-TossBehind || distance>TossRange || distance+penalty>=nearest) return;
                nearest=distance+penalty;
                found=thing;
            }
        }

        static Vector2 Middle(object thing)
        {
            if(thing is FloatBox box) return box.at+Vector2.up*(BoxHeight*.5f);
            if(thing is Flier flier) return flier.at;
            var mouse=(ClockMouse)thing;
            return new Vector2(mouse.x,mouse.lift+.35f);
        }

        void Fill(object thing,Stuffing kind)
        {
            bool heavy=kind==Stuffing.Button;
            Route.Feedback(heavy?FactorySound.Metal:FactorySound.Cloth);
            if(thing is FloatBox box)
            {
                box.weighed=heavy;
                box.floating=heavy?0:BoxFloatSeconds;
                box.fall=0;
                box.dropFrom=box.at.y;
            }
            else if(thing is Flier flier) DropFlier(flier);
            else
            {
                var mouse=(ClockMouse)thing;
                mouse.weighed=heavy?MouseWeighSeconds:0;
                mouse.floating=heavy?0:MouseFloatSeconds;
            }
        }

        static bool Between(float value,float from,float to) => value>=from && value<=to;

        // What a falling thing lands on. Shelves stop it from above and let it rise through.
        float FloorBelow(Vector2 at)
        {
            float x=at.x-StuffLeft;
            float floor=at.y<-.3f || (LidBroken && Between(x,HoleStart,HoleEnd))?CellarFloor:0;
            foreach(var ledge in trialLedges)
                if(Between(x,ledge.left,ledge.right) && at.y>=ledge.top-.02f) floor=Mathf.Max(floor,ledge.top);
            return floor;
        }

        void StepBox(FloatBox box,float dt)
        {
            var foot=Player.transform.position;
            float top=box.at.y+BoxHeight;
            bool riding=Player.Grounded && Mathf.Abs(foot.y-top)<.1f && Mathf.Abs(foot.x-box.at.x)<BoxWidth*.5f+.12f;
            var before=box.at;
            float floor=FloorBelow(box.at);
            box.floating=Mathf.Max(0,box.floating-dt);
            if(box.floating>0) box.at.y=Mathf.MoveTowards(box.at.y,BoxFloatHeight,BoxRise*dt);
            else if(box.weighed)
            {
                box.fall=Mathf.Min(DropLimit,box.fall+DropGravity*dt);
                box.at.y=Mathf.Max(floor,box.at.y-box.fall*dt);
            }
            else box.at.y=Mathf.MoveTowards(box.at.y,floor,BoxSink*dt);
            box.push=box.at.y>floor+.05f?Mathf.MoveTowards(box.push,0,BoxDrag*dt):0;
            float margin=BoxWidth*.5f+.1f;
            bool below=box.at.y<-.3f;
            box.at.x=Mathf.Clamp(box.at.x+box.push*dt,StuffLeft+(below?CellarStart:0)+margin,
                StuffLeft+(below?CellarEnd:StuffWidth)-margin);
            // The hero goes first, so a rising box never pushes into its feet.
            if(riding) Player.Shape.Move(box.at-before);
            PlaceBox(box);
            box.board.enabled=Player.transform.position.y+.035f>=box.at.y+BoxHeight;
            if(!box.weighed || box.at.y>floor) return;
            box.weighed=false;
            box.fall=0;
            Crash(box.at,box.dropFrom-box.at.y);
        }

        void Crash(Vector2 at,float drop)
        {
            if(drop<SlamStep) return;
            ringReach=CrashReach;
            ringTime=RingSeconds;
            ringAt=at;
            bool broke=SlamHits(at,CrashReach,drop>=HeavyDrop?HeavyPower:1);
            Strike(at.x,at.y,broke?FactorySound.Wood:FactorySound.PutDown,broke?BreakHold:HitHold);
        }

        void PushBoxes(System.Func<float,float,bool> within)
        {
            foreach(var box in floatBoxes)
            {
                if(box.at.y<=FloorBelow(box.at)+.02f || !within(box.at.x,box.at.y)) continue;
                box.push=direction*BoxPush;
                Strike(box.at.x,box.at.y+.3f,FactorySound.Wood,HitHold);
            }
        }

        void DropFlier(Flier flier)
        {
            if(flier.dropping) return;
            flier.dropping=true;
            flier.fall=0;
        }

        void StepFlier(Flier flier,float dt)
        {
            var foot=Player.transform.position;
            if(flier.beaten)
            {
                flier.gone+=dt;
                if(flier.gone>FlierReturn && Mathf.Abs(foot.x-(flier.left+flier.right)*.5f)>MouseReturnGap) ResetFlier(flier);
                return;
            }
            if(flier.dropping)
            {
                float floor=FloorBelow(flier.at);
                flier.fall=Mathf.Min(DropLimit,flier.fall+DropGravity*dt);
                flier.at.y=Mathf.Max(floor,flier.at.y-flier.fall*dt);
                if(flier.at.y>floor) return;
                flier.beaten=true;
                Crash(flier.at,flier.height-floor);
                flier.inside.at=new Vector2(flier.at.x,FloorBelow(flier.at));
                flier.inside.here=true;
                return;
            }
            flier.at.x=Mathf.Clamp(flier.at.x+flier.heading*FlierSpeed*dt,flier.left,flier.right);
            if(flier.at.x==flier.left || flier.at.x==flier.right) flier.heading=flier.at.x==flier.left?1:-1;
            flier.at.y=flier.height+.14f*Mathf.Sin(clock*2.6f+flier.left);
            if((flier.at-new Vector2(foot.x,foot.y+.4f)).magnitude>FlierTouch) return;
            if(slamming) DropFlier(flier);
            else if(recoil<=0 && Hurt())
            {
                hitPulse=.44f;
                hurtFrom=flier.at.x;
                hurtKnown=true;
            }
        }

        /// <summary>Runs a mouse that has something inside. Returns false when it behaves as usual.</summary>
        bool StepFilledMouse(ClockMouse mouse,float dt)
        {
            if(mouse.weighed>0)
            {
                mouse.weighed=Mathf.Max(0,mouse.weighed-dt);
                if(mouse.lift<=0) return true;
                mouse.lift=Mathf.Max(0,mouse.lift-DropLimit*.7f*dt);
                if(mouse.lift<=0) Crash(new Vector2(mouse.x,0),MouseFloatHeight);
                return true;
            }
            mouse.floating=Mathf.Max(0,mouse.floating-dt);
            if(mouse.floating<=0 && mouse.lift<=0) return false;
            mouse.lift=Mathf.MoveTowards(mouse.lift,mouse.floating>0?MouseFloatHeight:0,1.8f*dt);
            mouse.phase=MousePhase.Recover;
            mouse.timer=Stagger;
            return true;
        }

        void DrawThings()
        {
            bool here=Room==StuffRoom && stuffing!=Stuffing.Empty;
            foreach(var box in floatBoxes) box.mark.enabled=box.floating>0;
            foreach(var flier in fliers)
            {
                flier.body.enabled=!flier.beaten;
                flier.body.transform.localPosition=flier.at;
                flier.body.transform.localRotation=Quaternion.Euler(0,0,flier.dropping?flier.fall*25:0);
                flier.body.flipX=flier.heading>0;
                for(int i=0;i<2;i++)
                {
                    var wing=flier.wings[i];
                    float side=i==0?-1:1;
                    wing.enabled=!flier.beaten;
                    wing.transform.localPosition=flier.at+new Vector2(side*.34f,.14f);
                    wing.transform.localRotation=Quaternion.Euler(0,0,side*(flier.dropping?70:28*Mathf.Sin(clock*22)));
                }
            }
            tossed.enabled=here && tossTarget!=null;
            if(tossed.enabled) ShowFilling(tossed,tossKind,Vector2.Lerp(Middle(tossTarget),tossStart,tossTime/TossSeconds),1);
            var target=here && tossRest<=0?FindTarget():null;
            aim.enabled=target!=null;
            if(aim.enabled) ShowFilling(aim,Other(stuffing),
                Middle(target)+Vector2.up*((target is Flier?-.55f:.62f)+.05f*Mathf.Sin(clock*6)),.8f);
        }

        string TossHint()
        {
            if(tossRest>0) return null;
            var target=FindTarget();
            if(target==null) return null;
            if(Other(stuffing)==Stuffing.Button) return target is FloatBox?"L　丟鈕扣：箱子砸下去":"L　丟鈕扣：讓牠變重";
            return target is FloatBox?"L　丟棉花：箱子浮起來":"L　丟棉花：讓牠飄起來";
        }
    }
}