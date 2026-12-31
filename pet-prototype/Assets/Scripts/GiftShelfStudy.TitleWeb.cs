using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace PetProto.ToyFactory
{
    // The title picture: the hero lies in a web of yarn, seen from above. Thick strands are ribbons that really bend,
    // so they can sway, go slack and slide away. Everything is laid out in the pixels of a 1600 x 900 drawing.
    // The sheets come from tools/art/title.
    public sealed partial class GiftShelfStudy
    {
        const int DeepOrder=1, HoleOrder=4, SunkOrder=6, MidOrder=10, StrandOrder=20, GlowOrder=62, HeroOrder=64, WebFrontOrder=70, NearOrder=85;
        // Front strands were painted nearer than the hero, which lies at this depth.
        const float HeroDepth=3.45f, StrandStep=14;
        static readonly Vector2 HeroSpot=new Vector2(1000,425), HoleSpot=new Vector2(1000,455);
        const float HeroWide=930, HeroTall=697.5f, HeroTilt=4;
        // A slow resting breath. Faster than this reads as panting.
        const float BreathRate=1.5f, BlinkEvery=4.3f, BlinkSeconds=.13f;

        // Seconds from choosing to start. The hero sinks as soon as the first strand gives, faster as more let go.
        const float WordsGone=.4f, SlackSeconds=.95f, DropAt=.12f, DropSeconds=1.75f, BlackAt=1.6f, BlackSeconds=.42f, LeaveSeconds=2.15f;
        const float ResumeSeconds=.45f, SkipAfter=.25f;

        sealed class WebStrand
        {
            public Vector2[] Path, Now;
            public Vector2 Away;
            public float Total, Radius, Half, Drop, Delay, Phase;
            // Which end is hidden behind the hero: 1 the last, -1 the first, 0 neither.
            public int Tip;
            // How far it is drawn out along itself, towards the first point when positive.
            public float Pull;
            // How far a strand that crosses the picture moves aside. Those right under the hero make more room.
            public float Clear;
            public bool Front, Upright;
            public Vector3[] Body, Shade;
            public Mesh BodyMesh, ShadeMesh, TopMesh;
        }

        readonly List<WebStrand> strands=new List<WebStrand>();
        readonly List<Object> webThings=new List<Object>();
        readonly Material[] heroFaces=new Material[3];
        Transform webDeep, webMid, webStrands, webFront, webHero, webNear;
        Mesh heroMesh, midMesh;
        MeshRenderer heroBody;
        Vector3[] heroRest, heroNow, midRest, midNow;
        Color[] midTint;
        SpriteRenderer webGlow, webHole, webShade, webBlack;
        // Negative while the menu is open.
        float leaving=-1;
        int leavingChoice, loosened;
        bool leavingQuick;

        /// <summary>The strands are letting go and the game is about to begin.</summary>
        public bool LeavingTitle => leaving>=0;

        static Vector3 OnTitle(Vector2 pixel) => new Vector3((pixel.x-800)/100,(450-pixel.y)/100,0);
        static float WebEase(float from,float seconds,float t) => Mathf.SmoothStep(0,1,(t-from)/seconds);

        void BuildWeb()
        {
            Texture2D Art(string key) => Resources.Load<Texture2D>("Cozy/KingdomWeb/"+key);
            Transform Group(string name)
            {
                var group=new GameObject(name).transform;
                group.SetParent(titleRoot,false);
                return group;
            }
            webDeep=TitlePiece(Cut(Art("Deep"),0,0,1,1),DeepOrder,800,450,1600,900).transform;
            webMid=Group("Net"); webStrands=Group("Strands"); webHero=Group("Hero"); webFront=Group("Front strands");
            webNear=TitlePiece(Cut(Art("Near"),0,0,1,1),NearOrder,800,450,1600,900).transform;
            // Overscan the clipped edges while the mouse moves the layers.
            webDeep.localScale*=1.02f;
            webNear.localScale*=1.06f;
            var glow=Cut(Art("Glow"),0,0,1,1);
            webHole=TitlePiece(glow,HoleOrder,HoleSpot.x,HoleSpot.y,760,680);
            webGlow=TitlePiece(glow,GlowOrder,HeroSpot.x,HeroSpot.y-20,1000,860,webHero);
            webShade=TitlePiece(Cut(Art("HeroShade"),0,0,1,1),GlowOrder+1,HeroSpot.x+10,HeroSpot.y+26,HeroWide,HeroTall,webHero);

            midMesh=Sheet(40,23,1640,922,out midRest,out midTint);
            midNow=(Vector3[])midRest.Clone();
            Show("Net",midMesh,Paint(Art("Mid")),MidOrder,webMid);
            heroMesh=Sheet(24,18,HeroWide,HeroTall,out heroRest,out _);
            heroNow=(Vector3[])heroRest.Clone();
            heroFaces[0]=Paint(Art("Hero")); heroFaces[1]=Paint(Art("HeroBlink")); heroFaces[2]=Paint(Art("HeroFall"));
            heroBody=Show("Hero",heroMesh,heroFaces[0],HeroOrder,webHero);
            BuildStrands(Art("Strands"));
            webBlack=TitlePiece(glint,99,800,450,4000,2400);
            webBlack.enabled=false;
        }

        Material Paint(Texture texture)
        {
            var paint=new Material(Shader.Find("Sprites/Default")) { mainTexture=texture };
            webThings.Add(paint);
            return paint;
        }

        MeshRenderer Show(string name,Mesh mesh,Material paint,int order,Transform parent)
        {
            var item=new GameObject(name);
            item.transform.SetParent(parent,false);
            item.AddComponent<MeshFilter>().sharedMesh=mesh;
            var shown=item.AddComponent<MeshRenderer>();
            shown.sharedMaterial=paint;
            shown.sortingOrder=order;
            return shown;
        }

        Mesh Dynamic(Vector3[] points,Vector2[] uv,Color[] tint,List<int> order)
        {
            var mesh=new Mesh { name="Title yarn", vertices=points, uv=uv, colors=tint };
            mesh.SetTriangles(order,0);
            mesh.MarkDynamic();
            // Vertices move every frame but never leave the picture for good, so the bounds stay fixed.
            mesh.bounds=new Bounds(Vector3.zero,Vector3.one*60);
            webThings.Add(mesh);
            return mesh;
        }

        Mesh Sheet(int across,int down,float wide,float tall,out Vector3[] points,out Color[] tint)
        {
            int count=(across+1)*(down+1);
            points=new Vector3[count];
            tint=new Color[count];
            var uv=new Vector2[count];
            var order=new List<int>();
            for(int i=0;i<count;i++)
            {
                int x=i%(across+1), y=i/(across+1);
                uv[i]=new Vector2((float)x/across,(float)y/down);
                points[i]=new Vector3((uv[i].x-.5f)*wide,(uv[i].y-.5f)*tall,0)/100;
                tint[i]=Color.white;
                if(x<across && y<down) order.AddRange(new[]{i,i+across+1,i+1,i+1,i+across+1,i+across+2});
            }
            return Dynamic(points,uv,tint,order);
        }

        void BuildStrands(Texture2D atlas)
        {
            var wool=Paint(atlas);
            var soft=new Texture2D(1,32,TextureFormat.RGBA32,false) { name="Strand shade", wrapMode=TextureWrapMode.Clamp };
            for(int i=0;i<32;i++) soft.SetPixel(0,i,new Color(1,1,1,Mathf.Pow(Mathf.Sin((i+.5f)/32*Mathf.PI),1.4f)));
            soft.Apply();
            webThings.Add(soft);
            var dusk=Paint(soft);
            float Number(string text) => float.Parse(text,CultureInfo.InvariantCulture);
            int behind=0, before=0;
            (WebStrand strand,List<int> spans,Vector2[] uv,Color[] tint) lower=default;
            foreach(var row in Resources.Load<TextAsset>("Cozy/KingdomWeb/Strands").text.Split('\n'))
            {
                var cell=row.Trim().Split('|');
                if(cell.Length<14) continue;
                float depth=Number(cell[1]), top=Number(cell[2]), tall=Number(cell[4]), rate=Number(cell[5]);
                var strand=new WebStrand { Radius=Number(cell[6]), Half=Number(cell[7]), Total=Number(cell[8]), Upright=cell[9]=="1",
                    Tip=cell[11]=="0"?1:cell[10]=="0"?-1:0, Front=depth<HeroDepth, Drop=67/depth };
                var spots=cell[13].Split(' ');
                strand.Path=new Vector2[spots.Length];
                for(int i=0;i<spots.Length;i++) { var at=spots[i].Split(','); strand.Path[i]=new Vector2(Number(at[0]),Number(at[1])); }
                var nearest=strand.Path[0];
                foreach(var spot in strand.Path) if((spot-HeroSpot).sqrMagnitude<(nearest-HeroSpot).sqrMagnitude) nearest=spot;
                strand.Away=(nearest-HeroSpot).normalized;
                strand.Clear=(nearest-HeroSpot).magnitude<190?430:240;
                strand.Phase=strands.Count*1.7f;
                // The ones across the hero are pulled right out of the picture, by turns to the right and upward.
                strand.Pull=strand.Front?strand.Total*(before%2==0?-1.1f:1.1f):strand.Tip*strand.Total*.8f;
                // The strands on top let go first, then the ones that carry the hero.
                strand.Delay=strand.Front?.07f*before:.08f+.035f*(strands.Count*5%9);

                float whole=strand.Total+2*strand.Radius;
                int steps=Mathf.CeilToInt(whole/StrandStep);
                strand.Now=new Vector2[steps+1];
                strand.Body=new Vector3[2*steps+2];
                strand.Shade=new Vector3[2*steps+2];
                var uv=new Vector2[2*steps+2];
                var shadeUv=new Vector2[2*steps+2];
                var tint=new Color[2*steps+2];
                var shadeTint=new Color[2*steps+2];
                var order=new List<int>();
                var over=new List<int>();
                for(int i=0;i<=steps;i++)
                {
                    float along=whole*i/steps, x=(2+along*rate)/atlas.width;
                    uv[2*i]=new Vector2(x,1-top/atlas.height);
                    uv[2*i+1]=new Vector2(x,1-(top+tall)/atlas.height);
                    shadeUv[2*i]=new Vector2(.5f,0);
                    shadeUv[2*i+1]=new Vector2(.5f,1);
                    tint[2*i]=tint[2*i+1]=Color.white;
                    shadeTint[2*i]=shadeTint[2*i+1]=new Color(0,0,.002f,i==0||i==steps?0:.62f);
                    if(i==steps) break;
                    var quad=new[]{2*i,2*i+2,2*i+1,2*i+1,2*i+2,2*i+3};
                    order.AddRange(quad);
                    if(cell[12]=="-") continue;
                    foreach(var span in cell[12].Split(';'))
                    {
                        var ends=span.Split(',');
                        if(along>=Number(ends[0])+strand.Radius && along<=Number(ends[1])+strand.Radius) { over.AddRange(quad); break; }
                    }
                }
                strand.BodyMesh=Dynamic(strand.Body,uv,tint,order);
                strand.ShadeMesh=Dynamic(strand.Shade,shadeUv,shadeTint,order);
                int level=strand.Front?WebFrontOrder+3*before++:StrandOrder+3*behind++;
                var parent=strand.Front?webFront:webStrands;
                Show("Shade",strand.ShadeMesh,dusk,level,parent);
                Show("Strand",strand.BodyMesh,wool,level+1,parent);
                strands.Add(strand);
                // Two strands twist round each other: the first one comes back on top wherever it crosses over.
                if(lower.strand!=null)
                {
                    lower.strand.TopMesh=Dynamic(lower.strand.Body,lower.uv,lower.tint,lower.spans);
                    Show("Over",lower.strand.TopMesh,wool,level+2,parent);
                    lower=default;
                }
                else if(over.Count>0) lower=(strand,over,uv,tint);
            }
        }

        void ReleaseWeb()
        {
            foreach(var thing in webThings) if(thing) Destroy(thing);
            webThings.Clear();
        }

        // Choices that begin play let the picture finish first; the others act at once.
        bool Departs(int index) => page==Page.Confirm&&index==0 || page==Page.Main&&(index==0&&FirstChoice==0 || index==1&&FirstChoice==1);

        /// <summary>What a key or click does. Starting a game first lets the strands go.</summary>
        public void PickTitle(int index)
        {
            if(!AtTitle || LeavingTitle || index<FirstChoice || index>=Choices) return;
            if(!Departs(index)) { ChooseTitle(index); return; }
            leaving=0;
            loosened=0;
            leavingChoice=index;
            // Going on from a save is something you do often, so it only fades.
            leavingQuick=page==Page.Main && index==0;
        }

        /// <summary>One step of the way out. Any confirming key skips to black.</summary>
        public void StepLeaving(float dt,bool skip)
        {
            if(!LeavingTitle) return;
            leaving+=dt;
            if(!leavingQuick)
            {
                if(skip && leaving>SkipAfter) leaving=Mathf.Max(leaving,BlackAt);
                if(loosened<3 && leaving>.02f+.3f*loosened) { loosened++; Route.Feedback(FactorySound.Cloth); }
            }
            if(leaving<(leavingQuick?ResumeSeconds:LeaveSeconds)) return;
            leaving=-1;
            bool resume=leavingQuick;
            ChooseTitle(leavingChoice);
            // Come up out of the same black.
            if(resume) fade=FadeTime;
        }

        void DrawWeb(float t,float q)
        {
            float e=leavingQuick?-1:leaving;
            float breath=Mathf.Sin(t*BreathRate);
            webDeep.localPosition=Vector3.right*q*.3f;
            webMid.localPosition=Vector3.right*q*.6f;
            webStrands.localPosition=Vector3.right*q;
            webHero.localPosition=Vector3.right*q*1.1f;
            webFront.localPosition=Vector3.right*q*1.3f;
            webNear.localPosition=Vector3.right*q*2.6f;
            foreach(var strand in strands) DrawStrand(strand,t,e,breath);
            DrawNet(e);
            DrawHeld(t,e,breath);
            float black=leaving<0?0:leavingQuick?Mathf.Clamp01(leaving/(ResumeSeconds-.05f)):WebEase(BlackAt,BlackSeconds,leaving);
            webBlack.enabled=black>0;
            webBlack.color=new Color(.006f,.004f,.018f,black);
        }

        static Vector2 Along(WebStrand strand,float s)
        {
            var path=strand.Path;
            int last=path.Length-1;
            float step=strand.Total/last, at=s/step;
            // Past either end the strand goes on straight, so it can be drawn out of the picture.
            if(at<=0) return path[0]+(path[0]-path[1]).normalized*-s;
            if(at>=last) return path[last]+(path[last]-path[last-1]).normalized*(s-strand.Total);
            int i=(int)at;
            return Vector2.LerpUnclamped(path[i],path[i+1],at-i);
        }

        void DrawStrand(WebStrand strand,float t,float e,float breath)
        {
            int last=strand.Now.Length-1;
            float whole=strand.Total+2*strand.Radius;
            float slack=e<0?0:Mathf.Clamp01((e-strand.Delay)/SlackSeconds);
            float gone=slack*slack*(2-slack);
            // Slack first: the strand goes wavy before it moves away.
            float wave=30*Mathf.Sin(Mathf.PI*Mathf.Min(1,slack*1.15f));
            float slide=strand.Pull*gone;
            var drift=strand.Away*(strand.Tip!=0?90:strand.Front?300:strand.Clear)*gone;
            for(int i=0;i<=last;i++)
            {
                float s=whole*i/last-strand.Radius;
                var at=Along(strand,s-slide);
                float d=(at-HeroSpot).magnitude, close=Mathf.Exp(-d*d/72000);
                at.x+=3.2f*Mathf.Sin(t*.62f+strand.Phase+s*.0052f);
                at.y+=3.8f*Mathf.Sin(t*.47f+strand.Phase*1.9f+s*.0061f);
                // Strands that lie on the hero rise and sink with it.
                at+=strand.Away*(strand.Front?6:2.4f)*breath*close*(1-slack);
                at+=drift;
                float ripple=Mathf.Sin(s*.017f-e*7+strand.Phase);
                at+=new Vector2(-strand.Away.y,strand.Away.x)*wave*.4f*ripple+strand.Away*wave*ripple;
                strand.Now[i]=at;
            }
            for(int i=0;i<=last;i++)
            {
                var run=(strand.Now[Mathf.Min(last,i+1)]-strand.Now[Mathf.Max(0,i-1)]).normalized;
                var side=new Vector2(run.y,-run.x)*(strand.Upright?1:-1);
                strand.Body[2*i]=OnTitle(strand.Now[i]+side*strand.Half);
                strand.Body[2*i+1]=OnTitle(strand.Now[i]-side*strand.Half);
                var cast=strand.Now[i]+new Vector2(.3f,.8f)*strand.Drop;
                strand.Shade[2*i]=OnTitle(cast+side*strand.Radius*1.5f);
                strand.Shade[2*i+1]=OnTitle(cast-side*strand.Radius*1.5f);
            }
            strand.BodyMesh.vertices=strand.Body;
            strand.ShadeMesh.vertices=strand.Shade;
            if(strand.TopMesh) strand.TopMesh.vertices=strand.Body;
        }

        // The thin net opens under the hero.
        void DrawNet(float e)
        {
            float open=e<0?0:WebEase(.2f,.9f,e);
            webHole.color=new Color(.012f,.008f,.035f,.9f*open);
            Vector2 centre=OnTitle(HoleSpot);
            for(int i=0;i<midRest.Length;i++)
            {
                var from=(Vector2)midRest[i]-centre;
                float d=from.magnitude;
                midNow[i]=midRest[i]+(Vector3)(from.normalized*.8f*open*Mathf.Exp(-d*d/9));
                midTint[i].a=Mathf.Lerp(1,Mathf.SmoothStep(0,1,(d-1.2f)/1.5f),Mathf.Min(1,open*2));
            }
            midMesh.vertices=midNow;
            midMesh.colors=midTint;
        }

        void DrawHeld(float t,float e,float breath)
        {
            float drop=e<0?0:Mathf.Clamp01((e-DropAt)/DropSeconds);
            // Sinking and slackening are one movement: no wait between them, only more and more speed.
            float depth=1+9*Mathf.Pow(drop,1.9f);
            float size=1/depth;
            float lift=WebEase(DropAt+.1f,.7f,e);
            for(int i=0;i<heroRest.Length;i++)
            {
                var p=heroRest[i];
                float u=p.x/(HeroWide*.005f), v=p.y/(HeroTall*.005f), side=Mathf.Sign(u);
                float chest=Mathf.Exp(-u*u/.24f-(v+.3f)*(v+.3f)/.3f);
                float head=Mathf.SmoothStep(0,1,(v+.1f)/.7f);
                float sleeve=Mathf.SmoothStep(0,1,(Mathf.Abs(u)-.16f)/.44f)*Mathf.SmoothStep(0,1,(.1f-v)/.6f);
                float ear=Mathf.SmoothStep(0,1,(v-.42f)/.4f);
                // Breathing in: the belly fills, the head rises, and the sleeves follow a moment later.
                p.x*=1+.034f*breath*chest;
                p.y+=.03f*breath*chest*Mathf.Sign(v+.3f)*Mathf.Abs(v+.3f)+.034f*breath*head;
                p.y+=.045f*Mathf.Sin(t*BreathRate-.9f)*sleeve;
                p.x+=side*.026f*Mathf.Sin(t*BreathRate-.7f)*sleeve;
                float twitch=Mathf.Repeat(t+2,6.4f);
                if(twitch<.5f && u>0) p.x+=.05f*ear*Mathf.Sin(twitch*25)*(1-twitch*2);
                p.x+=.016f*ear*Mathf.Sin(t*.9f+side);
                // Falling away from us, the loose sleeves stay behind and stream upward.
                p.y+=lift*sleeve*(.8f+.12f*Mathf.Sin(e*24+side));
                p.x-=side*lift*sleeve*.25f;
                p.y+=lift*ear*.12f;
                heroNow[i]=p;
            }
            heroMesh.vertices=heroNow;
            var spot=Vector2.Lerp(HeroSpot,HoleSpot,drop);
            var body=heroBody.transform;
            body.localPosition=OnTitle(spot);
            body.localScale=new Vector3(size,size,1);
            body.localRotation=Quaternion.Euler(0,0,HeroTilt+.7f*Mathf.Sin(t*.55f)-26*drop);
            // The deeper it is, the more of the web lies above it.
            heroBody.sortingOrder=depth>3?SunkOrder:depth>1.9f?StrandOrder-1:HeroOrder;
            bool blink=Mathf.Repeat(t,BlinkEvery)<BlinkSeconds;
            heroBody.sharedMaterial=heroFaces[e>.08f?2:blink?1:0];
            float dim=1-.6f*Mathf.SmoothStep(0,1,(depth-1.5f)/8);
            heroFaces[2].color=new Color(dim,dim*.95f,Mathf.Min(1,dim*1.1f),1);
            webGlow.color=new Color(1,.38f,.52f,(.13f+.025f*breath)*(1-WebEase(.1f,.7f,e)));
            webShade.color=new Color(1,1,1,.7f*(1-Mathf.Clamp01(drop*6)));
            webShade.transform.localRotation=body.localRotation;
        }
    }
}
