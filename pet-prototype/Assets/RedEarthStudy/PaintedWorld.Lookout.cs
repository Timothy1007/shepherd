using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;
using C = UnityEngine.Color;

namespace PetProto.Study
{
    // Painted dressing for 01/02: the cave mouth rocks, lookout rim and hoof trail (owner: Claude, see AGENTS.md 2.1).
    public sealed partial class PlateauStudy
    {
        void DressLookout()
        {
            var camp=AtGround(-23.52f,9.76f);
            int start=verts.Count;
            Jar(0,0,.78f);Jar(-.44f,-.12f,.53f);
            Place(start,camp,Quaternion.identity);
            PetArt.SolidCylinder(transform,"CampJars",camp,.31f,.72f);
            for(int i=0;i<10;i++)
            {
                float x=-17-i*.45f;
                var p=AtGround(x,4.19f);
                Form(p-U*.15f,R(.19f,.48f),R(.18f,.35f),R(.23f,.47f),Paint(0xc8784a),.6f,0,9);
            }
            for(int j=0;j<8;j++)
            {
                var p=AtGround(-16.95f,4.5f+j*.78f);
                if(Abs(p.z-6.25f)<1.15f)continue;
                Form(p-U*.1f,.27f,.41f,R(.24f,.48f),Paint(0xd18256),.67f,0,9);
            }
            var mouth=PetRedEarth.MouthC+U*PetRedEarth.MouthFloor;
            foreach(float side in new[]{-1f,1f})
            {
                for(int j=0;j<4;j++)
                {
                    V basePt=mouth+P(side*(1.9f+.09f*Sin(j*4)),j*.73f-.25f,.08f);
                    Form(basePt,.89f,.69f,1.02f,Paint(j%2==0?0xa95337:0xbd6842),.46f,0,12,.065f);
                }
                Form(mouth+P(side*2.69f,-.26f,.16f),.98f,.87f,1.53f,Paint(0xb45939),.53f);
                PetArt.Solid(transform,"Sandstone jamb",mouth+P(side*2.23f,1.1f,.03f),P(2.13f,2.6f,1.09f));
            }
            Form(mouth+P(0,2.35f,.09f),2.6f,.81f,.74f,Paint(0xc06b44),.38f,0,17,.04f);
            Form(mouth+P(-.65f,3.17f,.42f),2.02f,.73f,1.21f,Paint(0xa85439),.48f,0,15,.045f);
            Form(mouth+P(-2.02f,-.24f,-.47f),.83f,.49f,.93f,Paint(0xaf5738),.44f);
            Form(mouth+P(-1.09f,3.83f,.77f),1.68f,.8f,1.41f,Paint(0x9e5137),.55f,0,13,.045f);
            Flush("D4 • Lookout rim");
            V foot=PetRedEarth.Waystone;
            start=verts.Count;
            Form(P(0,-.13f,0),.98f,.59f,.41f,Paint(0x914335));
            Form(P(0,.18f,0),.69f,.35f,1.32f,Paint(0xbf6a44),.36f,0,14,.04f);
            Form(P(0,1.41f,0),.78f,.48f,.22f,Paint(0xe1975d),.49f);
            for(int i=-1;i<=1;i++)
                for(int side=-1;side<=1;side+=2)
                    Form(P(i*.33f+side*.055f,.72f+.1f*i,-.375f),.048f,.045f,.22f,Paint(0xffde92),.9f,0,8);
            Place(start,foot,PetMural.WallRot);
            PetArt.Solid(transform,"Waystone",foot+U*.76f,P(1.46f,1.62f,.83f),PetMural.WallYaw);
            // The hoof prints marked the south ramp, which became a cliff to jump down (user, 2026-12-17).
            Flush("D4 • Waystone");
            // The old boulder pile at (-20,-8) now sits under the new ledges and blocks the cliff foot (user, 2026-12-17).
            // Hide it here rather than skip it in PetRedEarth, so the shared random sequence stays the same.
            // The pile below the middle shelf's corner at (-11,-11) also sits in the new cliff foot (user, 2026-12-17).
            // tools/blender/cliff_path puts new piles in the same spots (PetRedEarth.CliffPathOutcrops).
            var piles=new[]{new Vector2(-20,-8),new Vector2(-11,-11)};
            foreach(var t in transform.root.GetComponentsInChildren<Transform>())
            {
                if(!t.name.StartsWith("RedBoulder") && t.name!="KopjeCol")continue;
                var at=new Vector2(t.position.x,t.position.z);
                foreach(var pile in piles)
                    if(Vector2.Distance(at,pile)<2.8f) t.gameObject.SetActive(false);
            }
            var rock=DressCliffPath(transform);
            if(rock.low!=null) DressRampPaths(rock.low,rock.high);
        }

        // Rock map over 01/02: lowest and highest rock vertex per cell, so the ground can tell a ledge toe
        // (rock rising above it) from a ledge cap lying flush beside the shelf top.
        const float ContactCell=.3f, ContactReach=1.3f, ShoulderReach=2f;
        static readonly Rect ContactArea=new Rect(-31,-14,27,28);

        void DressRampPaths(float[,] low,float[,] high)
        {
            int w=low.GetLength(0),h=low.GetLength(1);
            // toe: distance to rock that stands on this ground and rises over it; near: distance to any rock.
            void Contact(float x,float y,float z,out float toe,out float near)
            {
                int cx=(int)((x-ContactArea.xMin)/ContactCell),cz=(int)((z-ContactArea.yMin)/ContactCell);
                int reach=Mathf.CeilToInt(ShoulderReach/ContactCell);
                toe=ContactReach;near=ShoulderReach;
                for(int i=Max(0,cx-reach);i<=Min(w-1,cx+reach);i++)
                    for(int j=Max(0,cz-reach);j<=Min(h-1,cz+reach);j++)
                    {
                        if(low[i,j]==float.MaxValue)continue;
                        float d=new Vector2((i+.5f)*ContactCell+ContactArea.xMin-x,(j+.5f)*ContactCell+ContactArea.yMin-z).magnitude;
                        if(d<near)near=d;
                        // A cap level with this ground is not a toe; darkening there drew a dark band along the rim.
                        if(low[i,j]<=y+.35f && high[i,j]>y+.6f && d<toe)toe=d;
                    }
            }
            float Toe(float x,float y,float z){Contact(x,y,z,out float toe,out _);return toe;}
            var ramps=PetRedEarth.VistaRamps;
            // Distance across the ramp from its bent centre line, and that spot's walkable half width; -1 when off the ramp.
            float Across(float x,float z,out float half)
            {
                half=0;
                float best=-1;
                for(int r=0;r<ramps.Length;r+=2)
                {
                    var a=ramps[r];
                    var ab=ramps[r+1]-a;
                    var p=new Vector2(x,z);
                    float t=Vector2.Dot(p-a,ab)/ab.sqrMagnitude;
                    if(t<=0||t>=1)continue;
                    var across=new Vector2(-ab.y,ab.x).normalized;
                    float d=Abs(Vector2.Dot(p-a,across)-PetRedEarth.RampWobble(a,t));
                    if(best<0||d<best){best=d;half=PetRedEarth.RampHalfWidth(a,t);}
                }
                return best;
            }

            // Ground: ramps in the same clay as the shelves with ragged edges, and shade plus rock dust at every toe,
            // so path and ledges fade into each other instead of meeting at a clean line.
            MeshFilter ground=null;
            foreach(var f in transform.root.GetComponentsInChildren<MeshFilter>())
                if(f.name=="GroundVisual"){ground=f;break;}
            if(ground)
            {
                var mesh=ground.sharedMesh;
                var points=mesh.vertices;
                var paint=mesh.colors;
                var slopes=mesh.normals;
                C dust=Paint(0x9a5136);
                var toWorld=ground.transform.localToWorldMatrix;   // Unity objects can't be touched on worker threads.
                System.Threading.Tasks.Parallel.For(0,points.Length,i=>
                {
                    var p=toWorld.MultiplyPoint3x4(points[i]);
                    if(!ContactArea.Contains(new Vector2(p.x,p.z)))return;
                    float grain=Mathf.PerlinNoise(p.x*1.7f+3,p.z*1.7f+8);
                    C c=paint[i];
                    float soil=Noise(p.x*.68f+20,p.z*.78f+10);
                    C clay=Tone(C.Lerp(Paint(0xb15739),Paint(0xe69b61),soil),.88f+.22f*soil);
                    Contact(p.x,p.y,p.z,out float toeDistance,out float near);
                    // The shared recolour stripes every steep vertex like a cliff face. Beside the ledges those are only
                    // the leftover terrain shoulders, so they take the shelf clay and stop showing as a dark band.
                    float shoulder=SmoothStep(0,1,InverseLerp(.93f,.8f,slopes[i].y))*(1-SmoothStep(0,1,InverseLerp(1.2f,ShoulderReach,near)));
                    c=C.Lerp(c,clay,shoulder);
                    float d=Across(p.x,p.z,out float half);
                    if(d>=0)
                    {
                        // The shared recolour paints ramps as pale trail and their side slopes as striped cliff,
                        // which reads as a separate grey-pink strip (user, 2026-12-17). Repaint the ramp and its
                        // shoulders with the same clay as the shelves beside it, only a touch more trodden.
                        C trodden=Tone(C.Lerp(Paint(0xdc8050),Paint(0xf8bf7c),soil),.88f+.22f*soil);
                        C shelf=C.Lerp(clay,trodden,.18f+.2f*SmoothStep(0,1,InverseLerp(half,half*.2f,d)));
                        float on=1-SmoothStep(0,1,InverseLerp(half+.2f,half+.95f,d+(grain-.5f)*.5f));
                        c=C.Lerp(c,shelf,on);
                    }
                    float touch=1-SmoothStep(0,1,InverseLerp(.15f,ContactReach,toeDistance+(grain-.5f)*.35f));
                    c=C.Lerp(c,dust,touch*.45f);
                    c*=1-.2f*touch;
                    c.a=paint[i].a;
                    paint[i]=c;
                });
                mesh.colors=paint;
            }

            // Grit and grass that straddle both edges, so no line stays clean.
            for(int r=0;r<ramps.Length;r+=2)
            {
                var a=ramps[r];
                var ab=ramps[r+1]-a;
                var across=new Vector2(-ab.y,ab.x).normalized;
                for(float s=.2f;s<ab.magnitude-.2f;s+=.32f)
                {
                    float t=s/ab.magnitude;
                    var c=a+ab*t+across*PetRedEarth.RampWobble(a,t);
                    float half=PetRedEarth.RampHalfWidth(a,t);
                    foreach(float side in new[]{-1f,1f})
                    {
                        var q=c+across*side*(half+R(-.55f,.75f));
                        if(R()<.4f) Tuft(AtGround(q.x,q.y),R(.22f,.42f),false,R()<.14f);
                        else if(R()<.5f)
                        {
                            float size=R(.04f,.13f);
                            var p=AtGround(q.x,q.y);
                            Form(p-U*size*.45f,size*1.35f,size,size*.7f,Paint(R()<.5f?0xb96545:0xd98b56,R(.85f,1.15f)),.7f,R(0,6.3f),7);
                        }
                    }
                    if(R()<.22f)
                    {
                        // A few loose chips on the tread itself.
                        var q=c+across*R(-half,half)*.8f;
                        float size=R(.03f,.07f);
                        Form(AtGround(q.x,q.y)-U*size*.4f,size*1.4f,size,size*.6f,Paint(0xc8784a,R(.85f,1.1f)),.7f,R(0,6.3f),6);
                    }
                }
            }
            // Tufts along the ledge toes: only where the ground is open, a little out from the rock.
            for(float x=ContactArea.xMin;x<ContactArea.xMax;x+=.7f)
                for(float z=ContactArea.yMin;z<ContactArea.yMax;z+=.7f)
                {
                    float px=x+R(-.3f,.3f),pz=z+R(-.3f,.3f);
                    var p=AtGround(px,pz);
                    float d=Toe(p.x,p.y,p.z);
                    if(d<.3f||d>1f||R()>.3f)continue;
                    if(PetRedEarth.TrailDist(p)<.9f && Across(p.x,p.z,out _)<0)continue;
                    Tuft(p,R(.2f,.4f),false,R()<.1f);
                }
            Flush("D4 • Ramp paths");
            DressMeadows(Toe,Across);
            DressRims(low,high,Across);
        }

        // Cliff rims (user, 2026-12-17): the bare strip on the ledge caps looked wrong, and the grass there looked off.
        // The dusk star flowers from the river banks (GPT's DuskStar.fbx, used read-only) now drift right up to the lip,
        // a few broken stones sit among them, and vines spill over and drape down the ledges.
        const float RimReach=1.5f, LipDrop=.5f, VineStep=.13f, VineLength=2.8f;
        void DressRims(float[,] low,float[,] high,AcrossRamp across)
        {
            int w=low.GetLength(0),h=low.GetLength(1);
            V Cell(int i,int j)=>new V((i+.5f)*ContactCell+ContactArea.xMin,0,(j+.5f)*ContactCell+ContactArea.yMin);
            bool Rock(int i,int j)=>i>=0 && j>=0 && i<w && j<h && low[i,j]!=float.MaxValue;
            // Top of whatever is there: the rock surface, or the terrain where no ledge covers it.
            float Surface(float x,float z)
            {
                int i=(int)((x-ContactArea.xMin)/ContactCell),j=(int)((z-ContactArea.yMin)/ContactCell);
                float ground=AtGround(x,z).y;
                return Rock(i,j)?Max(ground,high[i,j]):ground;
            }
            // ClearSite would refuse every cap, since the cliff mesh itself counts as an occupied footprint.
            bool Walkway(V p,bool onRock=false)
            {
                if(PetRedEarth.TrailDist(p)<1f || (!onRock && !ClearSite(p)))return true;
                float d=across(p.x,p.z,out float half);
                return d>=0 && d<half+.3f;
            }

            // Flower meshes from the river banks, recoloured once to linear like every other FBX here.
            var flowers=new System.Collections.Generic.Dictionary<string,Mesh>();
            var source=PetCozy.Load("DuskStar");
            if(source)
                foreach(var part in source.GetComponentsInChildren<MeshFilter>())
                {
                    var mesh=Instantiate(part.sharedMesh);
                    var paint=mesh.colors;
                    for(int i=0;i<paint.Length;i++)paint[i]=paint[i].linear;
                    mesh.colors=paint;
                    generated.Add(mesh);
                    flowers[part.name]=mesh;
                }
            var bloom=new System.Collections.Generic.List<CombineInstance>();
            void Flower(V p,string shape,float scale)
            {
                if(!flowers.TryGetValue(shape,out var mesh))return;
                bloom.Add(new CombineInstance{mesh=mesh,transform=transform.worldToLocalMatrix*Matrix4x4.TRS(p-U*.03f,Quaternion.Euler(0,R(0,360),0),V.one*scale)});
            }
            void Stones(V p,float size)
            {
                // One broken block with a couple of flakes beside it; darker iron-stained and pale weathered stone,
                // so they read against the ledge caps they sit on.
                int[] tones={0x8f4632,0xe6b27c,0xa9553a};
                Form(p-U*size*.4f,size*R(1.1f,1.5f),size,size*R(.6f,.9f),Paint(tones[random.Next(3)],R(.85f,1.1f)),.7f,R(0,6.3f),9);
                for(int k=random.Next(1,4);k>0;k--)
                {
                    float a=R(0,6.3f),d=size*R(1.3f,2.2f),s=size*R(.25f,.5f);
                    var q=p+new V(Cos(a)*d,0,Sin(a)*d);
                    Form(q-U*s*.4f,s*1.4f,s,s*.7f,Paint(tones[random.Next(3)],R(.85f,1.1f)),.7f,R(0,6.3f),7);
                }
            }
            C stem=Paint(0x4f6a2c),leafDark=Paint(0x5f8a35),leafLight=Paint(0x8fb04a),petal=Paint(0xa77fd0);
            void Vine(V start,Vector2 outward)
            {
                // Creep a little past the lip, then fall; each step rests on whatever ledge juts out below,
                // so the strand drapes over the tiers instead of cutting through them.
                var side=new Vector2(-outward.y,outward.x);
                float length=R(1f,VineLength),sway=R(-1,1),thick=R(.018f,.03f);
                var p=start+U*.03f;
                for(float run=0;run<length;run+=VineStep)
                {
                    float t=run/length;
                    var flat=new Vector2(p.x,p.z)+outward*VineStep*(.35f+.65f*(1-t))+side*VineStep*.35f*Sin(run*3+sway*3);
                    float y=Max(p.y-VineStep*1.6f,Surface(flat.x,flat.y)+.04f);
                    var next=new V(flat.x,y,flat.y);
                    Branch(p,next,thick*(1-.5f*t),thick*(1-.5f*(t+VineStep/length)),stem,5);
                    if(R()<.75f)
                    {
                        var leaf=next+new V(side.x,0,side.y)*R(-.07f,.07f);
                        float s=R(.06f,.11f)*(1-.35f*t);
                        Form(leaf,s*1.3f,s,s*.55f,R()<.5f?leafDark:leafLight,.7f,R(0,6.3f),6);
                    }
                    if(R()<.08f)Form(next+U*.02f,.045f,.045f,.03f,petal,.7f,0,6);
                    p=next;
                }
            }

            // The lip: top-tier cap cells (level with the shelf, standing above the shoulder) with a drop next to them.
            for(int i=0;i<w;i++)
                for(int j=0;j<h;j++)
                {
                    if(!Rock(i,j))continue;
                    var c=Cell(i,j);
                    c.y=high[i,j];
                    float shelf=float.MinValue;
                    for(int k=0;k<8;k++)
                        shelf=Max(shelf,AtGround(c.x+Cos(k*PI/4)*1.6f,c.z+Sin(k*PI/4)*1.6f).y);
                    if(c.y<shelf-.45f || c.y>shelf+.3f || Walkway(c,true))continue;
                    var outward=Vector2.zero;
                    float drop=0;
                    for(int di=-2;di<=2;di++)
                        for(int dj=-2;dj<=2;dj++)
                        {
                            if(di==0 && dj==0)continue;
                            var n=Cell(i+di,j+dj);
                            float below=c.y-Surface(n.x,n.z);
                            if(below>drop){drop=below;outward=new Vector2(di,dj);}
                        }
                    if(drop<LipDrop)continue;
                    outward.Normalize();
                    // Drifts, not an even fringe: a slow noise decides where the lip is lush and where it stays bare rock.
                    float drift=.25f+.75f*SmoothStep(0,1,InverseLerp(.36f,.58f,Mathf.PerlinNoise(c.x*.35f+7,c.z*.35f+31)));
                    var spot=c+new V(R(-.12f,.12f),0,R(-.12f,.12f));
                    float roll=R();
                    if(roll<.85f*drift)
                    {
                        int hue=Mathf.FloorToInt(Mathf.PerlinNoise(c.x*.2f,c.z*.2f)*5)%5;
                        string shape=R()<.35f?"Core":R()<.6f?"Edge":"Single";
                        Flower(spot,shape+hue,R(.7f,1.05f));
                    }
                    else if(roll<.85f*drift+.05f) Stones(spot,R(.1f,.22f));
                    if(R()<.32f*drift) Vine(spot+new V(outward.x,0,outward.y)*.1f,outward);
                }

            // A thinner drift of the same flowers on the shelf just behind the lip, so it fades into the open ground.
            float Rim(float x,float y,float z)
            {
                int cx=(int)((x-ContactArea.xMin)/ContactCell),cz=(int)((z-ContactArea.yMin)/ContactCell);
                int reach=Mathf.CeilToInt(RimReach/ContactCell);
                float best=RimReach;
                for(int i=Max(0,cx-reach);i<=Min(w-1,cx+reach);i++)
                    for(int j=Max(0,cz-reach);j<=Min(h-1,cz+reach);j++)
                    {
                        if(!Rock(i,j) || Abs(high[i,j]-y)>.4f || low[i,j]>y-1.2f)continue;
                        var c=Cell(i,j);
                        best=Min(best,new Vector2(c.x-x,c.z-z).magnitude);
                    }
                return best;
            }
            for(float x=ContactArea.xMin;x<ContactArea.xMax;x+=.45f)
                for(float z=ContactArea.yMin;z<ContactArea.yMax;z+=.45f)
                {
                    var p=AtGround(x+R(-.2f,.2f),z+R(-.2f,.2f));
                    float flat=Abs(AtGround(p.x+.3f,p.z).y-AtGround(p.x-.3f,p.z).y)+Abs(AtGround(p.x,p.z+.3f).y-AtGround(p.x,p.z-.3f).y);
                    if(flat>.4f)continue;
                    float rim=Rim(p.x,p.y,p.z);
                    if(rim>=RimReach || Walkway(p))continue;
                    float drift=SmoothStep(0,1,InverseLerp(.38f,.62f,Mathf.PerlinNoise(p.x*.35f+7,p.z*.35f+31)));
                    float roll=R();
                    if(roll<.7f*drift*(1-rim/RimReach))
                    {
                        int hue=Mathf.FloorToInt(Mathf.PerlinNoise(p.x*.2f,p.z*.2f)*5)%5;
                        Flower(p,(R()<.5f?"Edge":"Single")+hue,R(.65f,.95f));
                    }
                    else if(roll>.97f) Stones(p,R(.12f,.26f));
                }
            Flush("D4 • Cliff rims");
            if(bloom.Count>0)
            {
                var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
                mesh.CombineMeshes(bloom.ToArray(),true,true);
                generated.Add(mesh);
                var go=new GameObject("D4 • Rim dusk stars");
                go.transform.SetParent(transform,false);
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial=mat;
            }
        }
        // Grass grows in patches (user, 2026-12-17: plants and rocks looked sprinkled, not grown): thick in the lee of
        // the rock piles and along ledge toes, gathered by a slow patch noise on open shelves, never on the tread.
        delegate float AcrossRamp(float x,float z,out float half);
        void DressMeadows(System.Func<float,float,float,float> toe,AcrossRamp across)
        {
            bool Open(V p)
            {
                if(PetRedEarth.TrailDist(p)<1f || !ClearSite(p))return false;
                float d=across(p.x,p.z,out float half);
                if(d>=0 && d<half+.2f)return false;
                // The strip right behind a drop belongs to the rim flowers (DressRims), not straw grass.
                for(int k=0;k<8;k++)
                    if(p.y-AtGround(p.x+Cos(k*PI/4)*1.4f,p.z+Sin(k*PI/4)*1.4f).y>1f)return false;
                // Skip the hidden terrain shoulders under the ledges.
                return Abs(AtGround(p.x+.3f,p.z).y-AtGround(p.x-.3f,p.z).y)+Abs(AtGround(p.x,p.z+.3f).y-AtGround(p.x,p.z-.3f).y)<.45f;
            }
            int tree=0;
            foreach(var o in PetRedEarth.CliffPathOutcrops)
            {
                float side=R(0,6.3f);    // Grass leans in on one side of the pile, like drifted soil.
                for(int k=0;k<34;k++)
                {
                    float a=side+R(-1.6f,1.6f),d=o.z*R(1.45f,3.4f);
                    var p=AtGround(o.x+Cos(a)*d,o.y+Sin(a)*d);
                    if(!Open(p))continue;
                    Tuft(p-U*.03f,R(.42f,.8f)*(1.3f-.15f*d/o.z),false,R()<.22f);
                }
                // Every other pile shelters a young thorn tree on its grassy side.
                if(tree++%2!=0)continue;
                var root=AtGround(o.x+Cos(side)*o.z*1.7f,o.y+Sin(side)*o.z*1.7f);
                if(!Open(root))continue;
                float scale=R(.42f,.58f);
                Acacia(root.x,root.z,scale);
                PetArt.SolidCylinder(transform,"Young acacia",root+U*1.1f*scale,.27f*scale,2.2f*scale);
            }
            // Clumps, not single blades: each accepted spot grows a tight tussock of 5–9 tufts, which reads at play distance.
            for(float x=ContactArea.xMin;x<ContactArea.xMax;x+=1.1f)
                for(float z=ContactArea.yMin;z<ContactArea.yMax;z+=1.1f)
                {
                    float px=x+R(-.5f,.5f),pz=z+R(-.5f,.5f);
                    float patch=Mathf.PerlinNoise(px*.21f+40,pz*.21f+13);
                    var p=AtGround(px,pz);
                    float t=toe(p.x,p.y,p.z);
                    // Unity's Perlin mostly stays within 0.3–0.7, so patches start at 0.42.
                    float chance=.05f+SmoothStep(0,1,InverseLerp(.42f,.64f,patch))*.75f+(t<1.3f?.3f:0);
                    if(t<.3f || R()>chance || !Open(p))continue;
                    int count=Mathf.RoundToInt(R(5,9.4f));
                    float size=R(.45f,.85f)*(.8f+.5f*patch);
                    bool flowers=R()<.25f;
                    for(int k=0;k<count;k++)
                    {
                        float a=R(0,6.3f),d=R(0,.55f)*size;
                        var q=AtGround(p.x+Cos(a)*d,p.z+Sin(a)*d);
                        Tuft(q-U*.03f,size*R(.6f,1.05f)*(1-.4f*d/size),false,flowers && k%2==0);
                    }
                }
            Flush("D4 • Meadows");
        }

        // Layered sandstone over the shelf edges and the mountain face (tools/blender/cliff_path).
        // Terrain still owns heights and routes; the ledges cover its smooth shoulders and block the same places.
        (float[,] low,float[,] high) DressCliffPath(Transform parent)
        {
            var source=PetCozy.Load("CliffPath");
            if(!source) return (null,null);
            int w=Mathf.CeilToInt(ContactArea.width/ContactCell),h=Mathf.CeilToInt(ContactArea.height/ContactCell);
            var lowest=new float[w,h];
            var highest=new float[w,h];
            for(int i=0;i<w;i++) for(int j=0;j<h;j++){lowest[i,j]=float.MaxValue;highest[i,j]=float.MinValue;}
            var cliff=Instantiate(source,parent);
            cliff.name="CliffPath";
            cliff.transform.SetPositionAndRotation(V.zero,Quaternion.identity);
            foreach(var part in cliff.GetComponentsInChildren<MeshFilter>())
            {
                // FBX stores sRGB bytes, while the painterly terrain takes linear vertex colours.
                var mesh=Instantiate(part.sharedMesh);
                generated.Add(mesh);
                var paint=mesh.colors;
                // Without Read/Write in CliffPath.fbx.meta the colours come back empty and the rock renders white.
                if(paint.Length==0) Debug.LogWarning("CliffPath.fbx has no readable vertex colours; enable isReadable.");
                for(int i=0;i<paint.Length;i++) paint[i]=paint[i].linear;
                mesh.colors=paint;
                part.sharedMesh=mesh;
                part.GetComponent<MeshRenderer>().sharedMaterial=mat;
                if(part.name.StartsWith("Scree"))continue;
                part.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
                var toWorld=part.transform.localToWorldMatrix;
                foreach(var v in mesh.vertices)
                {
                    var p=toWorld.MultiplyPoint3x4(v);
                    int i=(int)((p.x-ContactArea.xMin)/ContactCell),j=(int)((p.z-ContactArea.yMin)/ContactCell);
                    if(i<0 || j<0 || i>=w || j>=h)continue;
                    lowest[i,j]=Min(lowest[i,j],p.y);
                    highest[i,j]=Max(highest[i,j],p.y);
                }
            }
            return (lowest,highest);
        }
    }
}
