using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    public sealed partial class GiftShelfStudy
    {
        const string AlcoveKey="packingPassage";
        const float SealX=12.74f, AlcoveFloor=MillFloor, SealHeight=2.7f;
        const float HitRecoil=.17f;
        enum MaterialKind { Crate, Yarn, Sack, Seal }

        sealed class Breakable
        {
            public MaterialKind kind;
            public SpriteRenderer body;
            public Sprite[] stages;
            public Vector3[] scales;
            public float threadScale;
            public SpriteRenderer[] pieces;
            public Vector3 anchor;
            public float floor, left, right, age, kick;
            public int hits, direction;
            public bool moving;
            public bool Broken => hits==stages.Length;

            // Each stage is its own drawing, so each brings the scale that keeps its size on screen.
            public void Show(int stage)
            {
                body.sprite=stages[stage];
                body.transform.localScale=scales[stage];
            }

            public void Reset()
            {
                moving=false;
                hits=0;
                kick=age=0;
                Show(0);
                body.enabled=true;
                body.color=new Color(.9f,.84f,.97f);
                body.transform.localRotation=Quaternion.identity;
                body.transform.localPosition=anchor;
                foreach(var piece in pieces) piece.enabled=false;
            }
        }

        readonly List<Breakable> packingProps=new List<Breakable>();
        BoxCollider passageBlock;
        Breakable seal;
        static readonly Color RestingTint=new Color(.63f,.59f,.74f);

        void BuildBreakables()
        {
            var atlas=Resources.Load<Texture2D>("Cozy/PackingBreaks");
            var art=new Sprite[4,4];
            for(int row=0;row<4;row++)
                for(int column=0;column<4;column++)
                    art[row,column]=Cut(atlas,column*.25f,row*.25f,.25f,.25f);

            for(int stage=0;stage<3;stage++)
                art[(int)MaterialKind.Seal,stage]=LoftCut(1440+stage*200,0,200,500);

            var crate=new Sprite[3];
            for(int stage=0;stage<3;stage++) crate[stage]=BoardCut(1040+stage*332,296,332,304);
            var sack=new[]{BoardCut(1040,624,332,320),BoardCut(1375,624,332,320)};
            Breakable Add(MaterialKind kind,float x,float floor,float left,float right,float width,float height)
            {
                int row=(int)kind;
                var item=new Breakable
                {
                    kind=kind, floor=floor, left=left, right=right,
                    stages=kind==MaterialKind.Crate?(Sprite[])crate.Clone():kind==MaterialKind.Sack?(Sprite[])sack.Clone():
                        kind==MaterialKind.Seal?new[]{art[row,0],art[row,1],art[row,2]}:new[]{art[row,0],art[row,0]},
                    pieces=new SpriteRenderer[3],
                    body=OnSurface(art[row,0],kind==MaterialKind.Seal?-1:-6,x,floor,width,height,new Color(.9f,.84f,.97f))
                };
                var unit=art[row,0].bounds.size;
                item.scales=new Vector3[item.stages.Length];
                for(int i=0;i<item.stages.Length;i++)
                {
                    var stage=item.stages[i].bounds.size;
                    float wide=width*stage.x/unit.x, tall=height*stage.y/unit.y;
                    item.stages[i]=Redraw(item.stages[i],wide,tall,1,item.body.sortingOrder);
                    var drawn=item.stages[i].bounds.size;
                    item.scales[i]=new Vector3(wide/drawn.x,tall/drawn.y,1);
                }
                item.Show(0);
                item.anchor=item.body.transform.localPosition;
                item.pieces[0]=OnSurface(art[row,kind==MaterialKind.Yarn?1:kind==MaterialKind.Seal?3:2],
                    -5,x,floor,width,kind==MaterialKind.Yarn?.13f:.24f,RestingTint);
                item.threadScale=item.pieces[0].transform.localScale.x;
                for(int i=1;i<item.pieces.Length;i++)
                {
                    bool wood=kind==MaterialKind.Crate || kind==MaterialKind.Seal;
                    float size=wood?(i==1?.37f:.29f):.26f;
                    var sprite=wood?art[0,3]:kind==MaterialKind.Yarn?art[row,i+1]:millFlecks[0];
                    item.pieces[i]=Piece(sprite,1,6,x,floor,size,wood?size*.42f:size,Color.white);
                }
                if(kind==MaterialKind.Seal) item.pieces[0].sortingOrder=-2;
                packingProps.Add(item);
                return item;
            }

            // Bounds are on the supporting surface so fragments never hang over a step.
            Add(MaterialKind.Crate,-19.19f,0,-20,-18.05f,.77f,.69f);
            Add(MaterialKind.Yarn,-14.35f,1.09f,-15.84f,-13.12f,.58f,.58f);
            Add(MaterialKind.Sack,-10.85f,0,-11.33f,-7.9f,.78f,.78f);
            Add(MaterialKind.Yarn,-.94f,ClothLevel,-4.16f,ClothEnd,.51f,.51f);
            Add(MaterialKind.Crate,-.22f,MillFloor,-.66f,2.5f,.82f,.73f);
            Add(MaterialKind.Sack,6.72f,HumpTop,6.35f,7.5f,.74f,.77f);
            seal=Add(MaterialKind.Seal,SealX,AlcoveFloor,11.8f,14.1f,1.09f,SealHeight);
            passageBlock=Solid("Tied planks",SealX,AlcoveFloor+SealHeight*.5f,.62f,SealHeight);

            // Cropped silhouettes on the near plane never enter the hit list.
            void NearProp(MaterialKind kind,float x,float y,float width)
            {
                Piece(kind==MaterialKind.Crate?crate[0]:kind==MaterialKind.Sack?sack[0]:art[(int)kind,0],1.18f,10,x,y,width,width,new Color(.19f,.16f,.32f));
            }
            NearProp(MaterialKind.Crate,-25.5f,-1.22f,2.54f);
            NearProp(MaterialKind.Yarn,-16.3f,-.82f,2.35f);
            NearProp(MaterialKind.Sack,-12.08f,-1.95f,2.44f);
        }

        void RestoreSeal(ISet<string> keys)
        {
            // Older saves could already have collected the patch through the automatic curtain.
            if(!pantry && !keys.Contains(AlcoveKey)) return;
            seal.hits=seal.stages.Length;
            seal.body.enabled=passageBlock.enabled=false;
            seal.pieces[0].enabled=true;
        }

        void HitProp(Breakable item)
        {
            item.hits++;
            item.direction=direction;
            Strike(item.anchor.x,Mathf.Max(item.floor+.36f,Player.transform.position.y+.36f),SoundOf(item.kind),item.Broken?BreakHold:HitHold);
            Flash(item.body);
            if(!item.Broken)
            {
                item.Show(item.hits);
                if(item.kind==MaterialKind.Yarn)
                {
                    item.body.color=new Color(1,.67f,.66f);
                    item.body.transform.localRotation=Quaternion.Euler(0,0,-direction*52);
                }
                item.kick=HitRecoil;
                return;
            }
            item.kick=0;
            item.body.enabled=false;
            item.pieces[0].enabled=true;
            item.age=0;
            item.moving=true;
            if(item==seal)
            {
                passageBlock.enabled=false;
                ProgressChanged(AlcoveKey);
            }
            MovePieces(item,0);
        }

        void StepBreakables(float dt)
        {
            foreach(var item in packingProps)
            {
                if(item.moving) MovePieces(item,dt);
                else if(item.kick>0)
                {
                    item.kick=Mathf.Max(0,item.kick-dt);
                    float shift=.066f*Mathf.Sin(Mathf.PI*item.kick/HitRecoil);
                    item.body.transform.localPosition=item.anchor+Vector3.right*(item.direction*shift);
                }
            }
        }

        static void MovePieces(Breakable item,float dt)
        {
            bool soft=item.kind==MaterialKind.Sack;
            bool yarn=item.kind==MaterialKind.Yarn;
            float duration=soft?1.18f:yarn?.84f:.68f;
            item.age+=dt;
            item.moving=item.age<duration;
            if(yarn)
            {
                var thread=item.pieces[0];
                float length=Mathf.SmoothStep(.1f,1,item.age/duration);
                var scale=thread.transform.localScale;
                scale.x=length*item.threadScale;
                thread.transform.localScale=scale;
            }
            for(int i=1;i<item.pieces.Length;i++)
            {
                var piece=item.pieces[i];
                float t=Mathf.Clamp01(item.age/duration*(1+.07f*(i%3)));
                piece.enabled=true;
                float side=i%2==0?-1:1;
                float range=(.28f+i*.13f)*(yarn?1.55f:1);
                float travel=range*side*item.direction*t*(2-t);
                if(soft) travel+=.09f*Mathf.Sin(10*t)*side;
                float x=Mathf.Clamp(item.anchor.x+travel,item.left+.14f,item.right-.14f);
                // The first arc ends at the surface. Only rigid scraps make a second bounce.
                float flight=soft || yarn?1:.69f;
                float u=Mathf.Min(1,t/flight);
                float height=(item.anchor.y-item.floor)*(1-u)+4*u*(1-u)*(.26f+i*.055f);
                // Let the ball drop to the plank early, then roll beneath the loose strand.
                if(yarn) height=(i==1?.14f:.22f)*Mathf.Max(0,1-3*u)+(i==1?.03f:.13f)*4*u*(1-u);
                if(t>flight)
                {
                    float bounce=(t-flight)/(1-flight);
                    height=4*bounce*(1-bounce)*.105f;
                }
                float tilt=yarn?(i==1?travel*435:side*35*(1-t)):side*(t*360+i*8);
                piece.transform.localRotation=Quaternion.Euler(0,0,tilt);
                piece.transform.localPosition=new Vector3(x,item.floor+height+piece.bounds.extents.y*.86f,0);
                piece.sortingOrder=yarn || t>=flight?(item.kind==MaterialKind.Seal?-2:-5):6;
                piece.color=Color.Lerp(Color.white,RestingTint,Mathf.SmoothStep(0,1,t));
            }
        }
    }
}
