using System;
using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    // Packing room dressing: loose sewing thread that can be cut, hard props that cannot, the packed
    // undersides, near heaps, cold air and the dark frame. See docs/design/TOY_SIDE_PACKING_REVIEW.md.
    public sealed partial class GiftShelfStudy
    {
        const float ThreadCell=256, ThreadReach=.5f;
        const float CutSeconds=.8f;
        // Order 1 is the hero. Things on the near edge sit slightly lower, so they read as closer.
        const int FrontOrder=4;
        const float NearEdge=.05f;
        // Planes also trail the camera vertically, at under half of the horizontal ratio to stay comfortable.
        const float RiseShare=.45f, RiseOrigin=2;
        // Lower room steps. Each is below the .92 m standing jump.
        const float NookLow=MillFloor+.6f, NookHigh=MillFloor+1.2f, HumpTop=MillFloor+.6f;

        sealed class Strand
        {
            public Transform root;
            public SpriteRenderer art;
            public float lean, bend, velocity, phase, height;
            public Vector3 rest;
            public bool hangs;
            // Buttons and bobbins ignore the draught and only rock when they are brushed past.
            public bool solid;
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
            const int loop=0, tangle=1, lying=2, tag=3, needle=4, hatpin=5, ruler=6;
            var cream=new Color(.88f,.81f,.9f);
            // Same dye as the knot on the drive wheel: thread this colour can always be cut.
            var coral=new Color(.96f,.63f,.67f);

            // Each strand is shape, offset, height, lean, dye. A negative height hangs over the plank.
            void Sew(float x,float floor,params (int shape,float offset,float height,float lean,Color dye)[] plan)
            {
                var clump=new Clump { x=x, floor=floor, strands=new Strand[plan.Length] };
                for(int i=0;i<plan.Length;i++)
                {
                    var p=plan[i];
                    bool hangs=p.height<0;
                    float height=Mathf.Abs(p.height);
                    var root=Group("Loose thread",x+p.offset,floor-(hangs?.05f:.02f));
                    // Loose ends underneath the plank sit in its shadow.
                    var dye=hangs?p.dye*new Color(.74f,.72f,.82f):p.dye;
                    // Low coils lie on the near edge, in front of the hero's feet. Anything taller stays behind.
                    bool front=p.shape==lying;
                    if(front) root.localPosition+=Vector3.down*NearEdge;
                    var art=Piece(shapes[p.shape],1,hangs?-18:front?FrontOrder:-9,0,(hangs?-.5f:.5f)*height,height*.5f,height,dye);
                    art.transform.SetParent(root,false);
                    art.flipY=hangs;
                    art.flipX=(clumps.Count+i)%2==1;
                    clump.strands[i]=new Strand
                    {
                        root=root, art=art, lean=p.lean, height=height, hangs=hangs,
                        phase=(clumps.Count*5+i)*1.73f, rest=root.localPosition
                    };
                }
                clump.stub=Piece(shapes[7],1,-9,x,floor+.23f,.25f,.5f,cream);
                clumps.Add(clump);
            }

            // One dye per knot of thread. The part over the edge shows that it is stitched through the wood.
            void Large(float x,float floor,Color dye) => Sew(x,floor,(loop,-.2f,.92f,9,dye),(tangle,.12f,.74f,-4,dye),
                (lying,.3f,.86f,0,cream),(loop,-.05f,-.86f,3,dye),(tangle,.26f,-.6f,-5,dye));
            void Medium(float x,float floor,Color dye) => Sew(x,floor,(tangle,-.04f,.64f,5,dye),(lying,.22f,.74f,0,dye),
                (loop,.08f,-.66f,-4,dye));
            void Small(float x,float floor,Color dye) => Sew(x,floor,(lying,0,.78f,0,dye),(tangle,.05f,-.42f,4,dye));
            void Torn(float x,float floor,Color dye) => Sew(x,floor,(tag,0,.62f,-6,cream),(tangle,.24f,.5f,-9,dye),
                (loop,-.1f,-.6f,5,dye));

            // Small hard things. They can be knocked away like thread, and half of them stand in front of the hero.
            void Litter(float x,float floor,params (string art,float offset,float width,float height,bool front)[] plan)
            {
                var clump=new Clump { x=x, floor=floor, strands=new Strand[plan.Length] };
                for(int i=0;i<plan.Length;i++)
                {
                    var p=plan[i];
                    var root=Group("Loose thing",x+p.offset,floor-(p.front?NearEdge:.01f));
                    var art=Piece(BenchArt(p.art),1,p.front?FrontOrder:-9,0,p.height*.46f,p.width,p.height,
                        p.front?new Color(.8f,.73f,.84f):new Color(.7f,.64f,.77f));
                    art.transform.SetParent(root,false);
                    clump.strands[i]=new Strand
                    {
                        root=root, art=art, height=p.height, solid=true, phase=clumps.Count+i, rest=root.localPosition
                    };
                }
                clumps.Add(clump);
            }

            void Stand(int shape,float x,float floor,float height,float angle)
            {
                bool behind=shape==ruler;
                Color tint=behind?new Color(.61f,.56f,.73f):new Color(.8f,.76f,.93f);
                Piece(shapes[shape],1,behind?-21:-13,x,floor+height*.47f,height*.5f,height,tint,angle);
            }

            // Uneven rhythm throughout: dense, rest, small, dense. Lips, pads, the knot and the lift stay clear.
            Small(-21.75f,0,cream);
            Medium(-18.55f,0,coral);
            Small(-16.8f,.55f,cream);
            Medium(-15.36f,1.09f,cream);
            Torn(-13.62f,1.09f,coral);
            Small(-12.1f,.54f,coral);
            Small(-9.72f,0,coral);
            Litter(-10.2f,0,("Button",0,.405f,.405f,true));
            Litter(-6.45f,0,("Thimble",-.2f,.378f,.392f,false),("Bobbin",.18f,.514f,.324f,true));
            Litter(-4.45f,0,("Button",0,.405f,.405f,false),("Thimble",.3f,.378f,.392f,true));
            Torn(-5.35f,0,coral);
            Small(-3.74f,ClothLevel,coral);
            Large(-3.5f,NookHigh,cream);
            Small(-2.1f,NookLow,coral);
            Torn(.42f,MillFloor,coral);
            Small(2.22f,MillFloor,cream);
            Small(5.9f,MillFloor,cream);
            Medium(7.02f,HumpTop,coral);
            Small(10.75f,MillFloor,cream);
            Medium(14.15f,MillFloor,coral);
            Medium(10.95f,0,cream);
            Small(12.35f,0,coral);
            Large(13.85f,0,cream);

            Stand(needle,-21.98f,0,1.34f,7);
            Stand(hatpin,-18.2f,0,.82f,-8);
            Stand(needle,-13.34f,1.09f,1.02f,-14);
            Stand(needle,-10.12f,0,1.5f,4);
            Stand(needle,-3.86f,NookHigh,1.42f,6);
            Stand(hatpin,-.72f,MillFloor,.86f,-9);
            Stand(ruler,5.72f,MillFloor,1.2f,-4);
            Stand(needle,11.95f,MillFloor,1.24f,-9);
            Stand(needle,11.35f,0,1.3f,8);
            Stand(ruler,14.42f,0,1.36f,-5);

            DressUnderside();
            BuildNearHeap();
        }

        // Called with the other mill benches. The planks below stay continuous, so nothing can fall between.
        void RaiseLowerBenches(Action<float,float,float,bool,bool> bench)
        {
            bench(-4.18f,-2.75f,NookHigh,true,false);
            bench(-2.75f,-1.35f,NookLow,false,true);
            bench(6.35f,7.5f,HumpTop,true,false);
        }
        void DressUnderside()
        {
            const float pixelsPerMetre=228;
            var shade=new Color(.95f,.9f,1);
            int packed=0;
            // Tucked behind the planks. Narrow steps show a slice, so buttons keep one size and stay round.
            void Pack(float left,float right,float top,float height,int order=-24)
            {
                float width=right-left;
                float across=Mathf.Min(1024,width*pixelsPerMetre), down=Mathf.Min(496,height*pixelsPerMetre);
                float start=(1024-across)*(packed/3%3)*.5f;
                Sprite pile=packed%3==0?ThreadCut(start,528,across,down):DetailCut(start,packed%3==1?0:512,across,down);
                Piece(pile,1,order,(left+right)*.5f,top-.42f-height*.5f,width,height,shade)
                    .flipX=packed++%2==1;
            }
            Pack(-22.3f,-18.1f,0,2.2f);
            Pack(-15.8f,-13.15f,1.09f,1.38f);
            Pack(13.4f,16.9f,0,1.84f,-25);
            Pack(-4.1f,-1.4f,NookLow,2.17f);
            Pack(2.5f,5.5f,Pit,2.17f);
            Pack(6.35f,8.1f,MillFloor,1.84f);
            Pack(10.4f,14.4f,MillFloor,2);
            Pack(13.6f,17.1f,MillFloor,2,-25);
        }

        void BuildNearHeap()
        {
            var heap=ThreadCut(1024,528,1024,496);
            // X and Y are what is seen when the camera is centred on the prop at that height.
            void Near(float rate,int order,float x,float y,float cameraY,float width,float height,bool flip,float tint)
            {
                Piece(heap,rate,order,x*rate,y-Rise(rate,cameraY),width,height,
                    new Color(tint,tint*.9f,tint*1.2f)).flipX=flip;
            }
            Near(1.2f,7,-18.4f,-2.0f,2.1f,5.4f,2.6f,true,.4f);
            Near(1.16f,7,-12.4f,-2.6f,1.9f,5.6f,3.2f,false,.5f);
            Near(1.24f,11,-7.9f,-3.55f,-.8f,6.2f,3.3f,true,.4f);
            Near(1.18f,7,-2.6f,-10.35f,-6,6,2.9f,false,.44f);
            Near(1.22f,7,4.6f,-10.6f,-6,6.4f,2.8f,true,.42f);
            Near(1.18f,7,10.9f,-10.2f,-6,5.8f,2.8f,false,.44f);
            var drape=StudioCut(0,1498,1024,536);
            Piece(drape,1.2f,11,-8.1f*1.2f,5.86f,7.6f,2.1f,new Color(.3f,.25f,.42f));

            var soft=Cut(Resources.Load<Texture2D>("Cozy/TableFrame"),0,0,1,1);
            // Behind the actors, so nobody dims when the camera stops at a wall.
            tableFrame=Piece(soft,1,-3,0,0,1,1,Color.white);
            tableFrame.sharedMaterial=haze;
        }

        static float Rise(float rate,float cameraY) => (cameraY-RiseOrigin)*(1-rate)*RiseShare;

        void RaisePlanes(float cameraY)
        {
            foreach(var pair in planes)
            {
                var at=pair.Value.localPosition;
                at.y=Rise(pair.Key,cameraY);
                pair.Value.localPosition=at;
            }
        }
        void RegrowThreads()
        {
            CalmAir();
            foreach(var clump in clumps)
            {
                clump.cut=false;
                clump.age=0;
                if(clump.stub) clump.stub.enabled=false;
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
                if(clump.stub) clump.stub.enabled=true;
                Route.Feedback(FactorySound.Cloth);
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
                    float air=AirAt(strand.rest.x,clump.floor);
                    float target=strand.solid?0:strand.lean+wind*(strand.hangs?1.6f:.9f)+air*(strand.hangs?8:-10);
                    float dx=foot.x-strand.rest.x;
                    if(Mathf.Abs(dx)<ThreadReach && foot.y-clump.floor>-.2f && foot.y-clump.floor<strand.height)
                    {
                        // Loops give way in the walking direction and spring back afterwards.
                        float speed=Mathf.Clamp(Player.Velocity.x/SideSpeed,-1,1);
                        target-=(1-Mathf.Abs(dx)/ThreadReach)*speed*(strand.solid?9:strand.hangs?-12:26);
                    }
                    strand.velocity+=((target-strand.bend)*120-9*strand.velocity)*step;
                    strand.bend+=strand.velocity*step;
                    strand.root.localRotation=Quaternion.Euler(0,0,strand.bend);
                }
            }
            RaisePlanes(focus.y);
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
            float height=Eye.orthographicSize*2.02f;
            var size=tableFrame.sprite.bounds.size;
            tableFrame.enabled=!Wide;
            tableFrame.transform.localPosition=new Vector3(focus.x,focus.y,0);
            tableFrame.transform.localScale=new Vector3(height*Eye.aspect/size.x,height/size.y,1);
        }
    }
}