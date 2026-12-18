using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;
using C = UnityEngine.Color;

namespace PetProto.Study
{
    // Painted dressing for 01/02: the cave mouth rocks, lookout rim and descent to the mural valley.
    public sealed partial class PlateauStudy
    {
        readonly System.Collections.Generic.List<(V root,float scale)> trailTrees=new System.Collections.Generic.List<(V,float)>();
        readonly System.Collections.Generic.List<(V root,V size,int first,int count)> trailMesas=
            new System.Collections.Generic.List<(V,V,int,int)>();
        static bool OnDescent(V p)=>p.x>=-28 && p.x< -5 && p.z>=-12 && p.z<11;

        // Small trial on the shelf between ramps. Soil and blades share a feathered boundary.
        static readonly Rect TurfPlot=new Rect(-25,-8,12,8);
        static float TurfCoverage(V p,out float warmth)
        {
            warmth=0;
            if(!TurfPlot.Contains(new Vector2(p.x,p.z)))return 0;
            float x=(p.x-TurfPlot.center.x)/5.65f,z=(p.z-TurfPlot.center.y)/3.55f;
            float grain=Noise(p.x*2.7f+86,p.z*2.3f+30)-.5f;
            warmth=Clamp01(Noise(p.x*.64f+18,p.z*.81f+24)+grain*.32f);
            float margin=1-x*x-z*z+.28f*grain+.32f*(warmth-.5f);
            float shelf=1-SmoothStep(0,1,InverseLerp(.15f,.49f,Abs(p.y-4.85f)));
            // Keep a worn trail between the two slopes.
            float track=Abs(p.z+5.6f-.21f*(p.x+19)+.19f*Sin(p.x*1.6f));
            float wear=SmoothStep(0,1,InverseLerp(.24f,1.12f,track+.4f*grain));
            return shelf*SmoothStep(0,1,InverseLerp(-.03f,.35f,margin))*Lerp(.07f,1,wear);
        }

        void DressLookout()
        {
            var camp=AtGround(-23.52f,9.76f);
            int start=verts.Count;
            Jar(0,0,.78f);Jar(-.44f,-.12f,.53f);
            Place(start,camp,Quaternion.identity);
            PetArt.SolidCylinder(transform,"CampJars",camp,.31f,.72f);
            var mouth=PetRedEarth.MouthC+U*PetRedEarth.MouthFloor;
            int lining=verts.Count;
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
            // Recess the rough lining behind the finished lintel without shifting the jamb colliders.
            for(int i=lining;i<verts.Count;i++)verts[i]+=Z*1.14f;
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
                        C shelf=C.Lerp(clay,trodden,.12f+.53f*SmoothStep(0,1,InverseLerp(half,half*.13f,d+.52f*(grain-.5f))));
                        float on=1-SmoothStep(0,1,InverseLerp(half+.2f,half+.95f,d+(grain-.5f)*.5f));
                        c=C.Lerp(c,shelf,on);
                    }
                    float touch=1-SmoothStep(0,1,InverseLerp(.15f,ContactReach,toeDistance+(grain-.5f)*.35f));
                    c=C.Lerp(c,dust,touch*.45f);
                    c*=1-.2f*touch;
                    float turf=TurfCoverage(p,out float warmth);
                    if(turf>0)
                    {
                        C grass=C.Lerp(Paint(0x73853a),Paint(0xc7b44d),warmth);
                        c=C.Lerp(c,Tone(grass,.85f+.23f*grain-.17f*touch),turf);
                    }
                    c.a=paint[i].a;
                    paint[i]=c;
                });
                mesh.colors=paint;
            }

        }

        // All new parts are visual only. Batch the small plants into one wind-enabled draw.
        void DressSunfall(GameObject source)
        {
            var pieces=new System.Collections.Generic.Dictionary<string,(V[] points,V[] directions,C[] paint,int[] indices)>();
            foreach(var asset in new[]{source,PetCozy.Load("DuskStar")})
            {
                if(!asset)continue;
                foreach(var part in asset.GetComponentsInChildren<MeshFilter>())
                {
                    var mesh=part.sharedMesh;
                    var paint=mesh.colors;
                    for(int i=0;i<paint.Length;i++)paint[i]=paint[i].linear;
                    pieces[part.name]=(mesh.vertices,mesh.normals,paint,mesh.triangles);
                }
            }
            var scatter=new System.Random(4719);
            float Range(float a,float b)=>Lerp(a,b,(float)scatter.NextDouble());
            void Stamp(string name,V root,float scale,float angle,bool sway,V? size=null)
            {
                if(!pieces.TryGetValue(name,out var part))return;
                int first=verts.Count;
                var turn=Quaternion.AngleAxis(angle,U);
                for(int j=0;j<part.points.Length;j++)
                {
                    verts.Add(root+turn*V.Scale(part.points[j],size??V.one)*scale);
                    var n=part.directions[j];
                    if(size is V s)n=P(n.x/s.x,n.y/s.y,n.z/s.z).normalized;
                    normals.Add(turn*n);
                    colors.Add(part.paint[j]);
                }
                foreach(int index in part.indices)tris.Add(first+index);
                if(name=="Thorn")MarkWind(first,root,scale*3.9f,true);
                else if(sway)MarkWind(first,root,scale*(name=="Flame"?1.35f:name.StartsWith("Turf")?.24f:.64f),false);
            }
            Stamp("Escarpment",V.zero,1,0,false);
            Stamp("Talus",V.zero,1,0,false);
            // Only replace the visible triangles. The MeshCollider keeps the original shared mesh.
            var wall=transform.Find("D • Layered cliffs");
            if(wall && pieces.ContainsKey("Butte") && trailMesas.Count>0)
            {
                var filter=wall.GetComponent<MeshFilter>();
                var visible=Instantiate(filter.sharedMesh);
                generated.Add(visible);
                var indices=new System.Collections.Generic.List<int>(visible.triangles);
                for(int i=trailMesas.Count-1;i>=0;i--)
                {
                    var mesa=trailMesas[i];
                    indices.RemoveRange(mesa.first,mesa.count);
                    Stamp("Butte",mesa.root,1,mesa.root.z*2,false,mesa.size);
                }
                visible.SetTriangles(indices,0);
                filter.sharedMesh=visible;
                trailMesas.Clear();
            }
            Flush("Sunfall • Wind-cut sandstone");

            foreach(var tree in trailTrees)Stamp("Thorn",tree.root,tree.scale,Range(-24,24),false);
            trailTrees.Clear();
            if(verts.Count>0)Flush("Sunfall • Umbrella thorns");

            void Pocket(float x,float z,float size,bool spike=false,bool flowers=false)
            {
                V center=AtGround(x,z);
                if(size>.52f)Stamp(spike?"Flame":"Sage",center,size,Range(0,360),true);
                float direction=Range(0,PI);
                for(int j=0;j<18;j++)
                {
                    float u=Range(-1.6f,1.6f)*size,v=Range(-.58f,.58f)*size;
                    V p=AtGround(x+u*Cos(direction)-v*Sin(direction),z+u*Sin(direction)+v*Cos(direction));
                    if(Abs(p.y-center.y)>.68f)continue;
                    string plant=j%5==0?"Flakes":flowers && j%3==1?"Core0":j==2?"Sage":"Oats";
                    float s=size*Range(.49f,1.03f)*(1-.22f*Abs(u));
                    Stamp(plant,p,plant=="Core0"?s*1.5f:s,Range(-35,38),plant!="Flakes");
                }
            }
            // Sunlit shoulders alternate with sheltered recesses. Keep the viewpoint and campfire clear.
            Pocket(-25.35f,8.6f,1.16f,true);
            Pocket(-24.56f,9.37f,.73f,false,true);
            Pocket(-19.6f,9.58f,1.12f,true);
            Pocket(-17.45f,8.55f,.77f);
            Pocket(-16.84f,4.46f,.92f);
            Pocket(-19.32f,4.19f,.54f);
            Pocket(-25.66f,5.13f,.82f);
            Pocket(-27.62f,6.68f,1.1f,true,true);
            Pocket(-27.89f,8.11f,.8f);
            Pocket(-27.91f,-4.93f,1.23f,true);
            Pocket(-25.22f,-2.05f,.78f);
            Pocket(-18.98f,-2.76f,.81f,false,true);
            Pocket(-16.47f,-2.02f,.88f);
            Pocket(-11.03f,1.3f,1.12f,false,true);
            Pocket(-10.53f,.51f,.62f);
            Pocket(-8.84f,3.97f,.74f);
            Pocket(-6.55f,-1.22f,.95f,false,true);
            Pocket(-26.04f,-3.2f,1.16f,true);
            Pocket(-25.66f,-4.39f,.87f,false,true);
            Pocket(-22.85f,-6.98f,.71f);
            Pocket(-18.11f,-6.68f,.9f,true);
            Pocket(-14.22f,-6.44f,.76f);
            Pocket(-19.88f,1.59f,1.09f);
            Pocket(-17.59f,1.87f,1.14f,true,true);
            Pocket(-14.46f,4.04f,.83f);
            Pocket(-11.1f,6.6f,1.07f);
            Pocket(-9.16f,4.83f,.84f,true);
            Pocket(-10.77f,-5.47f,1.14f,true,true);
            Pocket(-9.27f,-6.61f,.8f);
            Pocket(-7.87f,-2.41f,.78f);
            Pocket(-5.65f,-5.31f,.92f,true);
            Pocket(-17.7f,-9.5f,1.18f,true);
            Pocket(-15.4f,-9.25f,.92f);
            Pocket(-22.65f,-10.17f,.95f,false,true);

            var ramps=PetRedEarth.VistaRamps;
            for(int i=0;i<ramps.Length;i+=2)
            {
                var a=ramps[i];
                var delta=ramps[i+1]-a;
                var side=new Vector2(-delta.y,delta.x).normalized;
                for(int j=0;j<36;j++)
                {
                    float t=Range(.03f,.97f);
                    float offset=PetRedEarth.RampHalfWidth(a,t)*Range(.52f,.98f)*(j%2==0?1:-1);
                    var p=a+t*delta+side*(PetRedEarth.RampWobble(a,t)+offset);
                    if(j<4)Pocket(p.x,p.y,Range(.36f,.51f));
                    else Stamp("Flakes",AtGround(p.x,p.y),Range(.24f,.79f),Range(0,360),false);
                }
            }
            const float spacing=.17f; // Jitter one sample per cell to break rows without leaving large bare holes.
            string[] turfNames={"Turf0","Turf1","Turf2"};
            for(float x=TurfPlot.xMin;x<TurfPlot.xMax;x+=spacing)
                for(float z=TurfPlot.yMin;z<TurfPlot.yMax;z+=spacing)
                {
                    V root=AtGround(x+Range(0,spacing),z+Range(0,spacing));
                    float cover=TurfCoverage(root,out float warmth);
                    if(cover<.13f || Range(0,1)>cover)continue;
                    float shade=warmth+Range(-.23f,.23f);
                    Stamp(turfNames[shade>.68f?1:shade<.35f?2:0],root,Range(.73f,1.19f)*Sqrt(cover),Range(-58,58),true);
                }
            Flush("Sunfall • Aloe and straw");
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
            var skin=PetCozy.Load("Sunfall");
            if(skin)DressSunfall(skin);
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
                if(skin && (part.name=="MountainFace" || part.name=="CliffHigh" || part.name=="CliffMiddle" || part.name=="WestRim" ||
                    part.name=="RampWalls" || part.name=="Boulders"))
                    part.GetComponent<MeshRenderer>().enabled=false;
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
