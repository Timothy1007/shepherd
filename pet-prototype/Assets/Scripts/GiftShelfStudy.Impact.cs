using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    // What a hit feels like: a short freeze, a white flash, a push and its own sound. No camera shake,
    // because the player gets motion sick. Damage and hit ranges stay in Swat, Breakables and Encounter.
    public sealed partial class GiftShelfStudy
    {
        // Seconds. Long enough to read as contact, short enough not to feel like lag.
        const float HitHold=.055f, BreakHold=.085f, HurtHold=.1f;
        const float FlashSeconds=.075f, CottonSeconds=.75f;
        const float ClawEnd=.215f, ClawAlpha=.68f;
        // Walking speed for this long carries the hero clear of the mouse, roughly .8 m.
        const float RecoilSeconds=.26f;
        const float MousePush=3.4f, MousePushDrag=16, SquashSeconds=.24f, TumbleSeconds=.55f;

        sealed class Glow
        {
            public SpriteRenderer body;
            public Material paint;
            public float left;
        }

        readonly List<Glow> glows=new List<Glow>();
        readonly SpriteRenderer[] cotton=new SpriteRenderer[8];
        Material flashInk;
        SpriteRenderer sleeve, spark;
        Sprite looseTuft;
        readonly Sprite[] hurtPoses=new Sprite[3];
        bool recoilStep;
        float hold, sparkTime, cottonTime, recoil, hurtFrom;
        int recoilDirection=1, knownStitches=SideLife.Full;
        bool heldJump, heldUse, heldAttack, hurtKnown;
        Vector3 sparkAt, cottonAt;

        void BuildImpact()
        {
            flashInk=new Material(Resources.Load<Shader>("Cozy/HitFlash"));
            var hurt=Resources.Load<Texture2D>("Cozy/PillowHurt");
            for(int i=0;i<hurtPoses.Length;i++) hurtPoses[i]=Cut(hurt,i/3f,0,1f/3,1);
            var art=Resources.Load<Texture2D>("Cozy/SleeveArc");
            sleeve=Piece(Cut(art,0,0,.5f,1),1,2,0,0,1,1,Color.white);
            spark=Piece(Cut(art,.5f,.5f,.25f,.5f),1,8,0,0,1,1,Color.white);
            BuildShards(art);
            looseTuft=Cut(Resources.Load<Texture2D>("Cozy/RibbonClippings"),.535f,.169f,.41f,.242f);
            for(int i=0;i<cotton.Length;i++) cotton[i]=Piece(looseTuft,1,7,0,0,.3f,.2f,Color.white);
            ResetImpact();
        }

        void ResetImpact()
        {
            hold=sparkTime=cottonTime=recoil=0;
            ResetShards();
            heldJump=heldUse=heldAttack=hurtKnown=recoilStep=false;
            knownStitches=Vitals?Vitals.Life.Stitches:SideLife.Full;
            foreach(var glow in glows) glow.body.sharedMaterial=glow.paint;
            glows.Clear();
        }

        void Strike(float x,float y,FactorySound sound,float freeze)
        {
            hold=Mathf.Max(hold,freeze);
            bool landed=sound!=FactorySound.Hurt;
            sparkAt=new Vector3(landed?ContactX(x):x,y,0);
            sparkTime=GlintSeconds;
            if(landed) ThrowShards(sound,freeze>=BreakHold);
            Route.Feedback(sound);
        }

        void Flash(SpriteRenderer body)
        {
            var glow=glows.Find(item=>item.body==body);
            if(glow==null)
            {
                glow=new Glow { body=body, paint=body.sharedMaterial };
                glows.Add(glow);
            }
            glow.left=FlashSeconds;
            DentOn(body);
            body.sharedMaterial=flashInk;
        }

        static FactorySound SoundOf(MaterialKind kind) => kind==MaterialKind.Crate?FactorySound.Wood:FactorySound.Cloth;

        /// <summary>True while everything is frozen. Keys pressed meanwhile are kept for the next step.</summary>
        bool HoldImpact(ref SideInput input,float dt,ref bool attack)
        {
            recoilStep=false;
            // Watching the count covers every source of damage, including the F7 test key.
            int stitches=Vitals?Vitals.Life.Stitches:SideLife.Full;
            if(stitches<knownStitches) TakeHit();
            knownStitches=stitches;
            hurtKnown=false;
            if(hold>0)
            {
                hold=Mathf.Max(0,hold-dt);
                heldJump|=input.Jump;
                heldUse|=input.Use;
                heldAttack|=attack;
                return true;
            }
            input.Jump|=heldJump;
            input.Use|=heldUse;
            attack|=heldAttack;
            heldJump=heldUse=heldAttack=false;
            sparkTime=Mathf.Max(0,sparkTime-dt);
            shardTime=Mathf.Max(0,shardTime-dt);
            cottonTime=Mathf.Max(0,cottonTime-dt);
            foreach(var mouse in mice)
            {
                mouse.squash=Mathf.Max(0,mouse.squash-dt);
                mouse.tumble=Mathf.Max(0,mouse.tumble-dt);
            }
            if(recoil<=0) return false;
            recoilStep=true;
            recoil=Mathf.Max(0,recoil-dt);
            input=new SideInput(recoilDirection,0,false,false);
            attack=false;
            return false;
        }

        void TakeHit()
        {
            var foot=Player.transform.position;
            float from=hurtKnown?hurtFrom:foot.x+facing;
            recoilDirection=foot.x<from?-1:1;
            recoil=RecoilSeconds;
            swing=buffer=0;
            cottonTime=CottonSeconds;
            cottonAt=new Vector3(foot.x,foot.y+.45f,0);
            Strike(foot.x-recoilDirection*.25f,foot.y+.42f,FactorySound.Hurt,HurtHold);
            Flash(character);
        }

        void PushMouse(ClockMouse mouse)
        {
            mouse.impactSide=direction;
            mouse.push=direction*MousePush;
            mouse.squash=SquashSeconds;
            if(mouse.shells==0) mouse.tumble=TumbleSeconds;
            Flash(mouse.art);
        }

        void SlideMouse(ClockMouse mouse,float dt)
        {
            mouse.x=Mathf.Clamp(mouse.x+mouse.push*dt,mouse.left,mouse.right);
            mouse.push=Mathf.MoveTowards(mouse.push,0,MousePushDrag*dt);
        }

        // Called after the usual pose has been set for this frame.
        // The first room uses drawn poses on a fixed wheel baseline. Keep the original impact clocks.
        void DrawBobbinMouse(ClockMouse mouse)
        {
            var body=mouse.art;
            bool wind=mouse.phase==MousePhase.Wind;
            int pose=wind?1:mouse.phase==MousePhase.Dash?2:0;
            float x=mouse.x+(wind?.04f*Mathf.Sin(mouse.timer*62):0);
            float y=.36f;
            body.flipX=mouse.heading>0;
            body.color=mouse.shells==1?new Color(1,.81f,.8f):mouse.shells==2?new Color(1,.91f,.9f):Color.white;
            if(mouse.shells==0)
            {
                float t=1-mouse.tumble/TumbleSeconds;
                float flight=Mathf.Min(1,t/.69f);
                x+=mouse.impactSide*1.3f*t;
                y+=3.4f*flight*(1-flight);
                pose=t<.12f?3:t<.29f?6:t<.49f?7:t<.69f?8:t<.77f?9:t<.88f?10:11;
                body.flipX=mouse.impactSide<0;
                body.color=new Color(1,1,1,Mathf.Clamp01((1-t)*8));
            }
            else if(mouse.squash>0)
            {
                float t=1-mouse.squash/SquashSeconds;
                pose=t<.42f?3:t<.8f?4:5;
                body.flipX=mouse.impactSide<0;
            }
            body.sprite=bobbinPoses[pose];
            body.transform.localScale=Vector3.one*.25f;
            body.transform.localPosition=new Vector3(x,y,0);
        }

        void DrawMouseHit(ClockMouse mouse)
        {
            var body=mouse.art.transform;
            float squeeze=mouse.squash/SquashSeconds;
            var scale=body.localScale;
            float height=scale.y*mouse.art.sprite.bounds.size.y;
            var at=body.localPosition;
            at.y-=height*.14f*squeeze;
            if(hold>0 && squeeze>.9f) at.x+=.03f*Mathf.Sin(Time.unscaledTime*90);
            body.localScale=new Vector3(scale.x*(1+.26f*squeeze),scale.y*(1-.28f*squeeze),1);
            float turn=-mouse.push*4;
            if(mouse.shells==0)
            {
                float t=1-mouse.tumble/TumbleSeconds;
                at+=new Vector3(direction*1.3f*t,3.4f*t*(1-t),0);
                turn=-direction*320*t;
                mouse.art.color=new Color(1,1,1,Mathf.Clamp01((1-t)*3));
            }
            body.localPosition=at;
            body.localRotation=Quaternion.Euler(0,0,turn);
        }

        void DrawImpact(float dt)
        {
            for(int i=glows.Count-1;i>=0;i--)
            {
                var glow=glows[i];
                if((glow.left-=dt)>0) continue;
                glow.body.sharedMaterial=glow.paint;
                glows.RemoveAt(i);
            }
            var foot=Player.transform.position;
            float age=SwingSeconds-swing;
            // Starts with the stretched arm. Any earlier and the claw flies ahead of a hand still behind the back.
            sleeve.enabled=swing>0 && age>=HitDelay && age<ClawEnd && !Route.Gripping && !ridingCab;
            if(sleeve.enabled)
            {
                float t=(age-HitDelay)/(ClawEnd-HitDelay);
                sleeve.flipX=direction<0;
                sleeve.transform.localPosition=new Vector3(foot.x+direction*(.5f+.16f*t),foot.y+.42f,0);
                sleeve.transform.localRotation=Quaternion.Euler(0,0,direction*(22-44*t));
                sleeve.transform.localScale=Vector3.one*((1.06f+.2f*t)/sleeve.sprite.bounds.size.x);
                sleeve.color=new Color(1,1,1,ClawAlpha*(1-t*t));
            }
            spark.enabled=sparkTime>0;
            if(spark.enabled)
            {
                float t=1-sparkTime/GlintSeconds;
                spark.transform.localPosition=sparkAt;
                spark.transform.localScale=Vector3.one*(.42f*(1-.5f*t)/spark.sprite.bounds.size.x);
                spark.color=new Color(1,1,1,1-t*t);
            }
            DrawShards();
            for(int i=0;i<cotton.Length;i++)
            {
                var puff=cotton[i];
                puff.enabled=cottonTime>0 && (Room!=0 || i<3);
                if(!puff.enabled) continue;
                float t=1-cottonTime/CottonSeconds;
                puff.sortingOrder=Room==0?0:7;
                puff.sprite=Room==0?millFlecks[0]:looseTuft;
                float size=(.24f+i*.04f)/puff.sprite.bounds.size.x;
                puff.transform.localScale=Room==0?Vector3.one*size:
                    new Vector3(.3f/looseTuft.bounds.size.x,.2f/looseTuft.bounds.size.y,1);
                float side=Room==0?(i-1)*.4f-recoilDirection*.18f:(i-(cotton.Length-1)*.5f)*.2f-recoilDirection*.3f;
                float offset=Room==0?-.26f*recoilDirection*(1-t):0;
                puff.transform.localPosition=cottonAt+new Vector3(offset+side*t*(2-t),1.5f*t*(1-t)*(.7f+i%3*.3f)-.3f*t*t,0);
                puff.transform.localRotation=Quaternion.Euler(0,0,i*47+side*150*t);
                puff.color=new Color(1,.93f,.95f,1-t*t*t);
            }
            if(recoil<=0) return;
            // Match the idle sheet's 362 px cells and keep the hem on the same baseline.
            float progress=1-recoil/RecoilSeconds;
            int frame=progress<.24f?0:progress<.68f?1:2;
            character.sprite=hurtPoses[frame];
            character.flipX=recoilDirection>0;
            const float cellWidth=.91f;
            character.transform.localScale=Vector3.one*(cellWidth/character.sprite.bounds.size.x);
            float lift=Mathf.Sin(progress*Mathf.PI);
            var tilt=Quaternion.Euler(0,0,-recoilDirection*(3*(1-progress)+6*lift));
            character.transform.position=new Vector3(foot.x,foot.y-.028f,-12)+tilt*Vector3.up*(cellWidth*.43f)+
                Vector3.up*(.085f*lift);
            character.transform.rotation=tilt;
        }

        void ReleaseImpact()
        {
            if(flashInk) Destroy(flashInk);
            if(closeInk) Destroy(closeInk);
        }
    }
}