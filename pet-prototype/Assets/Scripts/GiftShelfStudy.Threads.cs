using System;
using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    // Broken table sample: loose threads that sway and can be cut, hard props that cannot,
    // the packed underside, the near heap and the dark frame. See docs/design/TOY_SIDE_PACKING_REVIEW.md.
    public sealed partial class GiftShelfStudy
    {
        const float ThreadCell=256, ThreadReach=.5f;
        const float CutSeconds=.8f;
        // The frame only belongs to the sample. It fades out before the gift box and past the drop.
        const float FrameWest=-15.5f, FrameEast=.5f, FrameFade=3;

        sealed class Strand
        {
            public Transform root;
            public SpriteRenderer art;
            public float lean, bend, velocity, phase, height;
            public Vector3 rest;
        }

        sealed class Clump
        {
            public float x, floor, age;
            public int direction;
            public bool cut;
            public Strand[] strands;
            public SpriteRenderer stub;
        }

        readonly List<Clump> clumps=new List<Clump>();
        Texture2D threadSheet;
        SpriteRenderer tableFrame;

        Sprite ThreadCut(float x,float y,float width,float height)
        {
            if(!threadSheet) threadSheet=Resources.Load<Texture2D>("Cozy/TableThreads");
            return Cut(threadSheet,x/2048,y/1024,width/2048,height/1024);
        }

        void BuildThreads()
        {
            var shapes=new Sprite[8];
            for(int i=0;i<shapes.Length;i++) shapes[i]=ThreadCut(i*ThreadCell,0,ThreadCell,ThreadCell*2);
            const int tall=0, middle=1, low=2, ribbon=3, needle=4, hatpin=5, ruler=6;

            // Each strand is shape, offset, height, lean, in front. A negative height mirrors the drawing.
            void Grow(float x,float floor,params (int shape,float offset,float height,float lean,bool front)[] plan)
            {
                var clump=new Clump { x=x, floor=floor, strands=new Strand[plan.Length] };
                for(int i=0;i<plan.Length;i++)
                {
                    var p=plan[i];
                    float height=Mathf.Abs(p.height);
                    var root=Group("Loose thread",x+p.offset,floor-.02f);
                    // Pale thread reads against the dark bench. Only short strands may stand in front of the hero.
                    var art=Piece(shapes[p.shape],1,p.front?3:-9,0,height*.5f,height*.5f,height,
                        p.front?new Color(.92f,.86f,.98f):Color.white);
                    art.transform.SetParent(root,false);
                    art.flipX=p.height<0;
                    clump.strands[i]=new Strand
                    {
                        root=root, art=art, lean=p.lean, height=height,
                        phase=(clumps.Count*5+i)*1.73f, rest=root.localPosition
                    };
                }
                clump.stub=Piece(shapes[7],1,-9,x,floor+.23f,.25f,.5f,new Color(.86f,.8f,.94f));
                clumps.Add(clump);
            }

            void Stand(int shape,float x,float floor,float height,float angle,int order)
            {
                Piece(shapes[shape],1,order,x,floor+height*.47f,height*.5f,height,new Color(.8f,.76f,.93f),angle);
            }

            // The steps before the table stay sparse so the table reads as the overgrown spot.
            Grow(-15.36f,1.09f,(middle,0,.66f,6,false),(low,.14f,.5f,-4,false));
            Grow(-12.05f,.54f,(low,-.08f,.56f,5,false),(tall,.05f,.74f,-3,false),(low,.2f,-.46f,-9,true));
            // Uneven rhythm: dense, rest, small, dense, then a clear lip for the jump.
            Grow(-9.72f,0,(tall,-.2f,1.16f,5,false),(ribbon,.02f,1.02f,2,false),(middle,.17f,-.82f,-7,false),
                (tall,-.42f,-.8f,13,false),(middle,.4f,.64f,-13,false),
                (low,-.34f,.52f,12,true),(low,.33f,-.44f,-12,false));
            Grow(-9.06f,0,(low,0,-.42f,-6,true),(middle,.08f,.5f,3,false));
            Grow(-7.18f,0,(middle,-.12f,.78f,8,false),(low,.1f,-.56f,-8,false),(low,-.26f,.42f,15,true));
            Grow(-5.3f,0,(ribbon,-.16f,-1.06f,6,false),(tall,.08f,1.0f,-2,false),(tall,.28f,-.76f,-9,false),
                (middle,-.42f,.68f,13,false),
                (low,-.32f,.46f,10,false),(low,.4f,-.4f,-14,true));
            Grow(-4.42f,0,(low,0,-.38f,-10,false));
            Grow(-3.74f,ClothLevel,(middle,0,.56f,7,false),(low,.16f,-.42f,-6,false));

            Stand(needle,-10.12f,0,1.5f,4,-13);
            Stand(hatpin,-9.36f,0,.92f,-3,-13);
            Stand(ruler,-6.6f,0,1.28f,5,-13);
            Stand(hatpin,-4.86f,0,.78f,13,-13);
            Stand(needle,-13.34f,1.09f,1.02f,-14,-13);

            DressUnderside();
            // Cold air behind the machine, so the table and the threads stand against something bright.
            Air(-7.2f,1.25f,13,6.4f,new Color(.33f,.47f,.82f,.44f));
            Air(-2.2f,.4f,7.5f,5.4f,new Color(.4f,.56f,.88f,.32f));
            BuildNearHeap();
        }

        void Air(float x,float y,float width,float height,Color color)
        {
            const float rate=.87f;
            Piece(glint,rate,-60,x*rate,y,width,height,color).sharedMaterial=haze;
        }

        void DressUnderside()
        {
            var heap=ThreadCut(0,528,1024,496);
            var shade=new Color(.95f,.9f,1);
            // Tucked behind the planks and the table legs. It sinks to black before the lower room.
            Piece(heap,1,-24,-9.03f,-1.72f,4.2f,2.6f,shade);
            Piece(heap,1,-25,-6.5f,-1.66f,3.5f,2.5f,shade).flipX=true;
        }

        void BuildNearHeap()
        {
            var heap=ThreadCut(1024,528,1024,496);
            // X is the position seen when the camera is centred on the prop.
            void Near(float rate,int order,float x,float y,float width,float height,bool flip,float tint)
            {
                Piece(heap,rate,order,x*rate,y,width,height,new Color(tint,tint*.9f,tint*1.2f)).flipX=flip;
            }
            Near(1.16f,7,-12.4f,-2.6f,5.6f,3.2f,false,.7f);
            Near(1.24f,11,-7.9f,-3.55f,6.2f,3.3f,true,.46f);
            var drape=StudioCut(0,1498,1024,536);
            Piece(drape,1.2f,11,-8.1f*1.2f,5.86f,7.6f,2.1f,new Color(.3f,.25f,.42f));

            var soft=Cut(Resources.Load<Texture2D>("Cozy/TableFrame"),0,0,1,1);
            tableFrame=Piece(soft,1,12,0,0,1,1,Color.white);
            tableFrame.sharedMaterial=haze;
        }

        void RegrowThreads()
        {
            foreach(var clump in clumps)
            {
                clump.cut=false;
                clump.age=0;
                clump.stub.enabled=false;
                foreach(var strand in clump.strands)
                {
                    strand.bend=strand.velocity=0;
                    strand.root.localPosition=strand.rest;
                    strand.art.enabled=true;
                    var tint=strand.art.color;
                    tint.a=1;
                    strand.art.color=tint;
                }
            }
        }

        void CutThreads(Func<float,float,bool> within)
        {
            foreach(var clump in clumps)
            {
                if(clump.cut || !within(clump.x,clump.floor)) continue;
                clump.cut=true;
                clump.age=0;
                clump.direction=direction;
                clump.stub.enabled=true;
            }
        }

        void MoveThreads(float dt,Vector3 focus)
        {
            var foot=Route.Position;
            float step=Mathf.Min(.033f,dt);
            foreach(var clump in clumps)
            {
                if(clump.cut) clump.age+=dt;
                for(int i=0;i<clump.strands.Length;i++)
                {
                    var strand=clump.strands[i];
                    if(clump.cut)
                    {
                        Fall(clump,strand,i);
                        continue;
                    }
                    float wind=Mathf.Sin(clock*1.5f+strand.phase*.37f)+.45f*Mathf.Sin(clock*2.7f+strand.phase);
                    float target=strand.lean+wind*2.6f;
                    float dx=foot.x-strand.rest.x;
                    if(Mathf.Abs(dx)<ThreadReach && foot.y-clump.floor>-.2f && foot.y-clump.floor<strand.height)
                    {
                        // Threads lie down in the walking direction and spring back afterwards.
                        float speed=Mathf.Clamp(Player.Velocity.x/SideSpeed,-1,1);
                        target-=(1-Mathf.Abs(dx)/ThreadReach)*speed*46;
                    }
                    strand.velocity+=((target-strand.bend)*120-9*strand.velocity)*step;
                    strand.bend+=strand.velocity*step;
                    strand.root.localRotation=Quaternion.Euler(0,0,strand.bend);
                }
            }
            FrameTable(focus);
        }

        static void Fall(Clump clump,Strand strand,int index)
        {
            float t=Mathf.Clamp01(clump.age/CutSeconds);
            strand.art.enabled=t<1;
            if(t>=1) return;
            float spread=clump.direction*(.42f+index*.17f)+(index%2==0?.12f:-.12f);
            // A quick pop, then a slow drift, because thread is light.
            float rise=1.9f*t*(1-t)*(.5f+index%3*.16f)+.12f*(1-t);
            strand.root.localPosition=strand.rest+new Vector3(spread*t*(2-t),rise,0);
            strand.root.localRotation=Quaternion.Euler(0,0,strand.bend-clump.direction*(60+index*22)*t);
            var tint=strand.art.color;
            tint.a=1-t*t*t;
            strand.art.color=tint;
        }

        void FrameTable(Vector3 focus)
        {
            float amount=Mathf.SmoothStep(0,1,(focus.x-FrameWest)/FrameFade)
                *Mathf.SmoothStep(0,1,(FrameEast-focus.x)/FrameFade);
            if(focus.y<ClothLevel) amount*=Mathf.SmoothStep(1,0,(ClothLevel-focus.y)/1.5f);
            tableFrame.enabled=amount>.01f;
            if(!tableFrame.enabled) return;
            float height=Eye.orthographicSize*2.02f;
            var size=tableFrame.sprite.bounds.size;
            tableFrame.transform.localPosition=new Vector3(focus.x,focus.y,0);
            tableFrame.transform.localScale=new Vector3(height*Eye.aspect/size.x,height/size.y,1);
            tableFrame.color=new Color(1,1,1,amount);
        }
    }
}