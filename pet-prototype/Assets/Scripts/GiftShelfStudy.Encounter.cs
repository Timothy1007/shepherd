using UnityEngine;

namespace PetProto.ToyFactory
{
    public sealed partial class GiftShelfStudy
    {
        enum MousePhase { Patrol, Wind, Dash, Recover }
        sealed class ClockMouse
        {
            public readonly int room;
            public readonly float left, right;
            public SpriteRenderer art;
            public MousePhase phase;
            public float x, timer, push, squash, tumble;
            // Only used in the F4 trial: how high it floats, and how long a filling stays inside.
            public float lift, floating, weighed;
            public int shells, heading, impactSide;
            public ClockMouse(int room,float left,float right)
            {
                this.room=room;
                this.left=left;
                this.right=right;
            }

            public void Reset()
            {
                x=(left+right)/2;
                shells=room==0?3:2;
                heading=-1;
                phase=MousePhase.Patrol;
                timer=push=squash=tumble=lift=floating=weighed=0;
            }
        }

        // Leave a safe landing at both the ladder and the door.
        readonly ClockMouse[] mice={new ClockMouse(0,12.86f,15.37f),new ClockMouse(2,65.55f,67.55f),
            // The F4 trial room.
            new ClockMouse(StuffRoom,StuffLeft+17,StuffLeft+20.4f),new ClockMouse(StuffRoom,StuffLeft+23.4f,StuffLeft+27),
            new ClockMouse(StuffRoom,StuffLeft+28.4f,StuffLeft+32.5f)};
        readonly SpriteRenderer[] hearts=new SpriteRenderer[SideLife.Full];
        Sprite sewn, torn, mouseBody, wound;
        float hitPulse, wakePulse;
        const float WindTime=.56f, DashSpeed=4.8f, Stagger=.72f;

        readonly Sprite[] bobbinPoses=new Sprite[12];

        void BuildEncounter()
        {
            var atlas=Resources.Load<Texture2D>("Cozy/BobbinMouse");
            for(int i=0;i<bobbinPoses.Length;i++)
                bobbinPoses[i]=Cut(atlas,i%4*.25f,(i/4)/3f,.25f,1f/3);
            var art=Resources.Load<Texture2D>("Cozy/StitchMouse");
            sewn=Cut(art,0,0,.5f,.5f);
            torn=Cut(art,.5f,0,.5f,.5f);
            mouseBody=Cut(art,0,.5f,.5f,.5f);
            wound=Cut(art,.5f,.5f,.5f,.5f);
            for(int i=0;i<hearts.Length;i++) hearts[i]=Piece(sewn,1,95,0,0,1,1,Color.white);
            foreach(var m in mice) m.art=Piece(mouseBody,1,0,0,0,.72f,.72f,Color.white);
        }

        void WakeFeedback() => wakePulse=1.6f;

        void HitMouse(ClockMouse m)
        {
            m.shells--;
            m.phase=MousePhase.Recover;
            m.timer=Stagger;
            if(m.room!=0)
            {
                impact=new Vector3(m.x,.31f,0);
                debris=.43f;
            }
            else if(m.shells==0) MillScatter(new Vector3(m.x,.31f,0),true);
            Strike(m.x-direction*.12f,.38f,FactorySound.Metal,m.shells==0?BreakHold:HitHold);
            PushMouse(m);
            if(m.shells==0) Route.Feedback(FactorySound.Success);
        }

        void StepEncounter(float dt)
        {
            hitPulse=Mathf.Max(0,hitPulse-dt);
            wakePulse=Mathf.Max(0,wakePulse-dt);
            var p=Player.transform.position;
            foreach(var m in mice)
            {
                if(Room!=m.room || m.shells==0) continue;
                if(StepFilledMouse(m,dt)) { SlideMouse(m,dt); continue; }
                m.timer=Mathf.Max(0,m.timer-dt);
                SlideMouse(m,dt);
                float dx=p.x-m.x;
                bool level=p.y>-.3f && p.y<.51f;
                switch(m.phase)
                {
                    case MousePhase.Patrol:
                        if(level && Mathf.Abs(dx)<2.24f && p.x>=m.left-.48f && p.x<=m.right+.48f)
                        {
                            m.heading=dx>0?1:-1;
                            m.phase=MousePhase.Wind;
                            m.timer=WindTime;
                        }
                        else
                        {
                            m.x=Mathf.Clamp(m.x+m.heading*.77f*dt,m.left,m.right);
                            if(m.x==m.left || m.x==m.right) m.heading=m.x==m.left?1:-1;
                        }
                        break;
                    case MousePhase.Wind:
                        if(m.timer<=0) m.phase=MousePhase.Dash;
                        break;
                    case MousePhase.Dash:
                        float previous=m.x;
                        float edge=m.heading>0?m.right:m.left;
                        m.x=Mathf.MoveTowards(m.x,edge,DashSpeed*dt);
                        // Test the whole sweep, including the last frame at the stop.
                        bool contact=Mathf.Abs(p.x-Mathf.Clamp(p.x,Mathf.Min(previous,m.x),Mathf.Max(previous,m.x)))<.45f;
                        if(level && contact && !Route.Gripping && !slamming && Hurt())
                        {
                            hitPulse=.44f;
                            hurtFrom=m.x;
                            hurtKnown=true;
                        }
                        if(m.x==edge || (level && contact))
                        {
                            m.phase=MousePhase.Recover;
                            m.timer=Stagger;
                            m.heading=-m.heading;
                        }
                        break;
                    case MousePhase.Recover:
                        if(m.timer<=0) m.phase=MousePhase.Patrol;
                        break;
                }
            }
        }

        void DrawEncounter(Vector3 focus)
        {
            foreach(var m in mice)
            {
                var sr=m.art;
                sr.enabled=m.room==Room && (m.shells>0 || m.tumble>0);
                if(!sr.enabled) continue;
                if(m.room==0)
                {
                    DrawBobbinMouse(m);
                    continue;
                }
                bool wind=m.phase==MousePhase.Wind;
                bool dash=m.phase==MousePhase.Dash;
                float wobble=wind?Mathf.Sin(m.timer*62):0;
                float h=wind?.58f:dash?.64f:m.phase==MousePhase.Recover?.54f:.71f+.018f*Mathf.Sin(m.x*18);
                sr.sprite=wind || dash?wound:mouseBody;
                sr.flipX=m.heading>0;
                sr.transform.localPosition=new Vector3(m.x+wobble*.04f,h*.5f+m.lift,0);
                sr.transform.localScale=new Vector3(.51f/h,h,1)/mouseBody.bounds.size.x;
                sr.color=m.shells==1?new Color(1,.62f,.59f):Color.white;
                DrawMouseHit(m);
            }
            if(!Vitals) return;
            var life=Vitals.Life;
            float height=Eye.orthographicSize;
            float size=height*.138f;
            for(int i=0;i<hearts.Length;i++)
            {
                var heart=hearts[i];
                heart.enabled=(Room!=0 || !enteringChute) && Room!=BoxRoom;
                heart.sprite=i<life.Stitches?sewn:torn;
                float pulse=i==life.Stitches?hitPulse:0;
                heart.transform.localPosition=new Vector3(focus.x-height*Eye.aspect+size*(1.02f+i*1.03f),
                    focus.y+height-size*(1.02f+pulse*.2f*Mathf.Sin(pulse*40)),0);
                heart.transform.localScale=Vector3.one*(size*(1+pulse*.63f)/sewn.bounds.size.x);
            }
            var tint=Color.white;
            if(life.Safe) tint.a=.68f+.3f*Mathf.Cos(Time.time*25);
            if(hitPulse>.25f) tint.g=tint.b=Mathf.Lerp(1,.68f,Mathf.InverseLerp(.25f,.44f,hitPulse));
            character.color=tint;
        }
    }
}
