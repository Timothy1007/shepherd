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
        readonly System.Collections.Generic.List<(V root,float scale)> bottleTrees=new System.Collections.Generic.List<(V,float)>();
        readonly System.Collections.Generic.List<(V root,V size,int first,int count)> trailMesas=
            new System.Collections.Generic.List<(V,V,int,int)>();
        // V4.2 greybox (PetRedEarth.WestV42) moves the whole 01/02 group 40 m west; dressing tied to it follows WestShift.
        static V WestShift=>PetRedEarth.WestShift;
        static bool OnDescent(V p){ p-=WestShift; return p.x>=-28 && p.x< -5 && p.z>=-12 && p.z<11; }

        // Carry the foreground several metres beyond the southern walking limit.
        static Rect MeadowBounds=>PetRedEarth.WestV42 ? new Rect(-70,-30,78,52) : new Rect(-28,-29,39,40);
        // Feather the lip of the basin into the west bank, leaving bare clay around the working pigments.
        static float BasinCover(V p,float patch,float grain)
        {
            if(PetRedEarth.WestV42 || p.x< -10 || p.z>1)return 0;
            var river=PetRiver.Lc(p);
            float bank=river.z-PetRiver.Bend(river.x)-PetRiver.Width(river.x);
            if(bank<.26f || PetMural.Busy(p))return 0;
            float margin=Min(Min(p.x+10,1-p.z),Min(p.z-MeadowBounds.yMin,bank-.26f));
            var local=PetMural.ToLocal(p);
            float wall=Max(Abs(local.x)-PetMural.WallW*.5f-1,Abs(local.z+.95f)-2.25f);
            margin=Min(margin,Min(wall+.16f,PetPhys.FlatDist(p,PetMural.PuddleC)-PetMural.PuddleR-.35f));
            float drift=(Noise(p.x*.31f+7,p.z*.26f+41)-.5f)*1.55f+(patch-.5f)*.9f+grain*.32f;
            float clearing=PetMural.Dist(p)+drift;
            float rim=SmoothStep(0,1,InverseLerp(2.5f,5.25f,clearing));
            float islands=SmoothStep(p.z< -20?.42f:.16f,1,InverseLerp(-.87f,.12f,drift));
            return rim*islands*SmoothStep(0,1,InverseLerp(0,1.74f,margin+drift*.43f));
        }
        static Vector2[] TrailRamps=>PetRedEarth.VistaRamps;
        static float ValleyCenter(float z)=>-10.2f+.54f*Sin((z+8)*.73f);
        static float MeadowCover(V p,float up,out float warmth)
        {
            warmth=0;
            if(!MeadowBounds.Contains(new Vector2(p.x,p.z)))return 0;
            float grain=Noise(p.x*2.6f+86,p.z*2.1f+30)-.5f;
            float patch=Noise(p.x*.43f+18,p.z*.52f+24);
            warmth=Clamp01(.68f*patch+.32f*Noise(p.x*.17f+5,p.z*.14f+6)+grain*.25f);
            float edge,approach,valley;
            if(PetRedEarth.WestV42)
            {
                // The greybox meadow runs from the shelf foot across the baobab slope and the river bend.
                edge=Min(Min(p.x+68,6-p.x),Min(p.z-PetRedEarth.SouthLimit(p.x)+3,22-p.z));
                approach=valley=-1;
                if(PetRedEarth.WestV43)edge=Min(edge,WestWashEdge(p));
            }
            else
            {
                edge=Min(Min(p.x+28,-4-p.x),Min(p.z+9,11-p.z));
                // Taper into the valley beside the beacon without covering the mural puzzle.
                approach=4.6f-Vector2.Distance(new Vector2(p.x,p.z),new Vector2(-5.7f,-4.3f));
                valley=Min(3.65f-Abs(p.x-ValleyCenter(p.z)),Min(p.z+15,-3.4f-p.z));
            }
            edge=Min(Max(Max(edge,approach),valley),PetMural.Dist(p)-PetMural.FlatR);
            float fade=SmoothStep(0,1,InverseLerp(.1f,1.85f,edge+grain*.52f+patch*.45f));
            fade=Max(fade,BasinCover(p,patch,grain));
            if(fade<=0)return 0;
            var site=new Vector2(p.x,p.z);
            float distance=PetRedEarth.TrailDist(p);
            // Match the curved walkable strip, including its steep but continuous side banks.
            var ramps=TrailRamps;   // the property builds a new array on every read
            for(int i=0;i<ramps.Length;i+=2)
            {
                var a=ramps[i];
                var ab=ramps[i+1]-a;
                float t=Vector2.Dot(site-a,ab)/ab.sqrMagnitude;
                if(t<=0 || t>=1)continue;
                var side=new Vector2(-ab.y,ab.x).normalized;
                float d=Abs(Vector2.Dot(site-a,side)-PetRedEarth.RampWobble(a,t));
                float lip=PetRedEarth.RampHalfWidth(a,t);
                if(d>lip+1)continue;
                distance=d;
                up=Max(up,Lerp(.94f,0,SmoothStep(0,1,InverseLerp(lip+.48f,lip+.96f,d))));
            }
            // A low frequency lobe can cross one shoulder without mirroring it across the track.
            float drift=Noise(p.x*.59f+42,p.z*.45f+55)-.5f;
            float trail=distance+grain*.53f+.72f*(patch-.5f)+drift*1.13f;
            float wear=SmoothStep(0,1,InverseLerp(.23f,1.21f,trail));
            if(PetRedEarth.WestV44 && p.x<5)
            {
                float grass=Noise(p.x*.21f+28,p.z*.18f+37);
                float fringe=SmoothStep(0,1,InverseLerp(-.28f,2.26f,trail+.88f*(grass-.45f)));
                wear=Lerp(wear,Lerp(.08f+.24f*grass,1,fringe),SmoothStep(0,1,InverseLerp(5,0,p.x)));
            }
            if(valley>0)
                wear*=Lerp(1,.19f,SmoothStep(0,1,InverseLerp(1.04f,.19f,Abs(p.x-ValleyCenter(p.z))+grain*.36f))
                    *SmoothStep(0,1,InverseLerp(0,1.85f,valley)));
            float clearing=Vector2.Distance(new Vector2(p.x,p.z),new Vector2(-22.2f+WestShift.x,6.15f));
            float camp=SmoothStep(0,1,InverseLerp(.96f,1.78f,clearing+grain*.45f));
            float slope=p.z< -17 && p.x> -9 ? InverseLerp(.46f,.8f,up) : InverseLerp(.57f,.89f,up);
            return fade*camp*wear*SmoothStep(0,1,slope);
        }

        static C MeadowColour(float warmth)
        {
            C green=C.Lerp(Paint(0x34754a),Paint(0x69a84a),Clamp01(warmth*1.63f));
            return C.Lerp(green,Paint(0xacba4b),InverseLerp(.61f,.99f,warmth));
        }

        static (V root,float cover,float warmth)[] preparedMeadow;
        /// Runs on a worker thread while the trio rolls through the tunnel, right after the ground is ready.
        public static void PrepareMeadow()=>preparedMeadow=SurveyMeadow();

        // About 100k candidate clumps. Draw the jitter first, then weigh every spot on all cores. Doing this on the
        // main thread with exact terrain heights held the workshop-to-plateau black screen for ten seconds.
        static (V root,float cover,float warmth)[] SurveyMeadow()
        {
            const float spacing=.205f;
            var jitter=new System.Random(4311);
            float Shift()=>spacing*(float)jitter.NextDouble();
            var spots=new System.Collections.Generic.List<(V root,float cover,float warmth)>();
            var area=MeadowBounds;
            for(float x=area.xMin;x<area.xMax;x+=spacing)
                for(float z=area.yMin;z<area.yMax;z+=spacing)
                    if((PetRedEarth.WestV42 || x>=-10.3f || z>=-15.3f) && (x<=-1 || z<=1))
                        spots.Add((P(x+Shift(),0,z+Shift()),0,0));
            var clumps=spots.ToArray();
            System.Threading.Tasks.Parallel.For(0,clumps.Length,i=>
            {
                var spot=clumps[i].root;
                if(MeadowCover(spot,1,out _) < .16f)return;
                V root=P(spot.x,PetRedEarth.ShownHeight(spot.x,spot.z),spot.z);
                float dx=PetRedEarth.ShownHeight(root.x+.12f,root.z)-root.y;
                float dz=PetRedEarth.ShownHeight(root.x,root.z+.12f)-root.y;
                float up=.12f/Sqrt(.12f*.12f+dx*dx+dz*dz);
                clumps[i]=(root,MeadowCover(root,up,out float warmth),warmth);
            });
            return clumps;
        }

        void DressLookout()
        {
            var camp=AtGround(-23.52f+WestShift.x,9.76f);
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
            // The southern valley remains clear in both the old and replacement rock sets.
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
        static Rect ContactArea=>new Rect(-31+WestShift.x,-14,27,28);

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
                    if(!ContactArea.Contains(new Vector2(p.x,p.z)))
                    {
                        float cover=MeadowCover(p,slopes[i].y,out float sunny);
                        if(cover>0)
                        {
                            var tint=MeadowColour(sunny);
                            tint.a=paint[i].a;
                            var soilTint=paint[i];
                            if(PetRedEarth.WestV44 && p.x<0 && cover<1)
                            {
                                var ochre=Paint(0xb8914b);
                                ochre.a=soilTint.a;
                                soilTint=C.Lerp(soilTint,ochre,.58f*(1-cover));
                            }
                            paint[i]=C.Lerp(soilTint,tint,cover);
                        }
                        return;
                    }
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
                    float turf=MeadowCover(p,slopes[i].y,out float warmth);
                    if(turf>0)
                    {
                        C grass=MeadowColour(warmth);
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
                bool turf=name.StartsWith("Turf");
                bool petals=name=="MilkFlowers";
                bool ledge=name=="Escarpment";
                bool crown=name.StartsWith("Thorn") || name=="BottleTree" || name.StartsWith("Brush");
                for(int j=0;j<part.points.Length;j++)
                {
                    V stretch=size??V.one;
                    if(name=="BottleTree")
                        stretch=V.Lerp(V.one,stretch,InverseLerp(2.9f,5.3f,part.points[j].y));
                    verts.Add(root+turn*V.Scale(part.points[j],stretch)*scale);
                    var n=part.directions[j];
                    if(size.HasValue)n=P(n.x/stretch.x,n.y/stretch.y,n.z/stretch.z).normalized;
                    // Keep the leaf tips soft under the high-contrast gouache lighting.
                    if(crown && part.paint[j].g>part.paint[j].b && part.paint[j].g>part.paint[j].r*.36f)
                        n=(n+U*1.42f).normalized;
                    normals.Add(turf || petals ? U : turn*n);
                    var colour=part.paint[j];
                    if(ledge && n.y>.65f)
                    {
                        var point=verts[first+j];
                        float cap=MeadowCover(point,n.y,out float sun);
                        if(point.z<9.72f && point.y<11)colour=C.Lerp(colour,MeadowColour(sun),cap*.94f);
                    }
                    colors.Add(colour);
                }
                foreach(int index in part.indices)tris.Add(first+index);
                if(name.StartsWith("Thorn"))MarkWind(first,root,scale*3.9f,true);
                else if(name=="BottleTree")MarkWind(first,root,scale*7.1f,true);
                else if(sway)
                {
                    float height=turf ? .205f : petals ? .3f : name=="Flame" ? 1.35f : .76f;
                    MarkWind(first,root,scale*height,false);
                }
            }
            Stamp("Escarpment",WestShift,1,0,false);
            Stamp("Talus",WestShift,1,0,false);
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

            foreach(var tree in bottleTrees)
            {
                // The southern crown crosses the camera ray to the valley floor. Keep the buttress and trunk at full width.
                bool south=tree.root.z< -12;
                if(westParts!=null) WestTree("Old",tree.root,tree.scale,tree.root.x*7);
                else Stamp("BottleTree",tree.root,tree.scale,tree.root.x*7,false,south ? P(.77f,1.28f,.77f) : V.one);
            }
            bottleTrees.Clear();
            foreach(var tree in trailTrees)
            {
                string crown=Sin(tree.root.x*4+tree.root.z)>0?"Thorn0":"Thorn1";
                float angle=Range(-24,24);
                if(westParts!=null) WestTree(crown=="Thorn0"?"Flat":"Thorn",tree.root,tree.scale,angle);
                else Stamp(crown,tree.root,tree.scale,angle,false);
            }
            trailTrees.Clear();
            if(verts.Count>0)
                Flush("Sunfall • Umbrella thorns");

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
            float shelfX=WestShift.x;   // 01/02 shelf dressing follows the V4.2 greybox shift
            // Sunlit shoulders alternate with sheltered recesses. Keep the viewpoint and campfire clear.
            Pocket(shelfX-25.35f,8.6f,1.16f,true);
            Pocket(shelfX-24.56f,9.37f,.73f,false,true);
            Pocket(shelfX-19.6f,9.58f,1.12f,true);
            Pocket(shelfX-17.45f,8.55f,.77f);
            Pocket(shelfX-16.84f,4.46f,.92f);
            Pocket(shelfX-19.32f,4.19f,.54f);
            Pocket(shelfX-25.66f,5.13f,.82f);
            Pocket(shelfX-27.62f,6.68f,1.1f,true,true);
            Pocket(shelfX-27.89f,8.11f,.8f);
            Pocket(shelfX-27.91f,-4.93f,1.23f,true);
            Pocket(shelfX-25.22f,-2.05f,.78f);
            Pocket(shelfX-18.98f,-2.76f,.81f,false,true);
            Pocket(shelfX-16.47f,-2.02f,.88f);
            Pocket(shelfX-11.03f,1.3f,1.12f,false,true);
            Pocket(shelfX-10.53f,.51f,.62f);
            Pocket(shelfX-8.84f,3.97f,.74f);
            Pocket(shelfX-6.55f,-1.22f,.95f,false,true);
            Pocket(shelfX-26.04f,-3.2f,1.16f,true);
            Pocket(shelfX-25.66f,-4.39f,.87f,false,true);
            Pocket(shelfX-22.85f,-6.98f,.71f);
            Pocket(shelfX-18.11f,-6.68f,.9f,true);
            Pocket(shelfX-14.22f,-6.44f,.76f);
            Pocket(shelfX-19.88f,1.59f,1.09f);
            Pocket(shelfX-17.59f,1.87f,1.14f,true,true);
            Pocket(shelfX-14.46f,4.04f,.83f);
            Pocket(shelfX-11.1f,6.6f,1.07f);
            Pocket(shelfX-9.16f,4.83f,.84f,true);
            Pocket(shelfX-10.77f,-5.47f,1.14f,true,true);
            Pocket(shelfX-9.27f,-6.61f,.8f);
            Pocket(shelfX-7.87f,-2.41f,.78f);
            Pocket(shelfX-5.65f,-5.31f,.92f,true);
            Pocket(shelfX-17.7f,-9.5f,1.18f,true);
            Pocket(shelfX-15.4f,-9.25f,.92f);
            Pocket(shelfX-22.65f,-10.17f,.95f,false,true);

            var ramps=PetRedEarth.VistaRamps;
            for(int i=0;i<ramps.Length;i+=2)
            {
                var a=ramps[i];
                var delta=ramps[i+1]-a;
                var side=new Vector2(-delta.y,delta.x).normalized;
                for(int j=0;j<36;j++)
                {
                    float t=Range(.03f,.97f);
                    float offset=PetRedEarth.RampHalfWidth(a,t)*Range(.74f,.95f)*(j%2==0?1:-1);
                    var p=a+t*delta+side*(PetRedEarth.RampWobble(a,t)+offset);
                    if(j<4)Pocket(p.x,p.y,Range(.36f,.51f));
                    else if(j%5==0)Stamp("Flakes",AtGround(p.x,p.y),Range(.28f,.55f),Range(0,360),false);
                }
            }
            Flush("Sunfall • Aloe and straw");

            // Low islands of foliage in the shelter of the rocks, kept away from the centre of the descent.
            void Grove(float x,float z,float size,int hue)
            {
                var origin=AtGround(x,z);
                for(int i=0;i<4;i++)
                {
                    float angle=i*2.4f;
                    float radius=i==0?0:size*Range(.54f,.96f);
                    var p=AtGround(x+radius*Cos(angle),z+radius*Sin(angle));
                    if(Abs(p.y-origin.y)>.39f || PetRedEarth.TrailDist(p)<1.05f)continue;
                    Stamp(i==2?"Brush1":hue==0?"Brush0":"Brush1",p,size*(i==0?1:Range(.48f,.78f)),Range(0,360),true);
                }
            }
            Grove(shelfX-25.25f,8.38f,1.12f,0);
            Grove(shelfX-19.24f,9.36f,.99f,1);
            Grove(shelfX-17.24f,4.52f,.83f,0);
            Grove(shelfX-25.72f,-4.65f,1.21f,0);
            Grove(shelfX-20.37f,.66f,1.05f,1);
            Grove(shelfX-16.81f,1.43f,1.15f,0);
            Grove(shelfX-14.44f,-6.73f,.81f,1);
            Grove(shelfX-9.2f,5.02f,1.08f,0);
            Grove(shelfX-11.42f,-5.81f,.84f,1);
            Grove(shelfX-5.68f,-4.62f,.91f,0);
            Grove(shelfX-4.31f,-9.52f,.78f,1);
            Grove(-4.17f,-15.8f,.71f,0);
            Grove(-2.82f,-18.84f,.73f,1);
            Grove(3.18f,-19.1f,.69f,0);
            Grove(1.36f,-6.35f,.83f,1);
            Grove(5.95f,-15.82f,.51f,1);
            Flush("Sunfall • Honey brush");

            string[] turfNames={"Turf0","Turf1","Turf2"};
            // Sample the rendered triangles, not the collision mesh or the ground beneath a raised shelf.
            void PlantShelf(Transform shelf,bool backing=false)
            {
                if(!shelf)return;
                var mesh=shelf.GetComponent<MeshFilter>().sharedMesh;
                var points=mesh.vertices;
                var toWorld=shelf.localToWorldMatrix;
                for(int i=0;i<points.Length;i++)points[i]=toWorld.MultiplyPoint3x4(points[i]);
                var indices=mesh.triangles;
                var paint=mesh.colors;
                var slopes=mesh.normals;
                float PocketCover(V p)
                {
                    float patch=Noise(p.x*.69f+33,p.z*.55f+26);
                    float fleck=Noise(p.x*2.1f+18,p.z*1.8f+41);
                    return SmoothStep(0,1,InverseLerp(.29f,.74f,patch*.77f+fleck*.23f));
                }
                for(int i=0;i<points.Length;i++)
                {
                    var p=points[i];
                    if(p.x< -11 || p.z> -6 || p.y<.14f || slopes[i].y<.63f)continue;
                    var tint=MeadowColour(.44f+.48f*PocketCover(p));
                    tint.a=paint[i].a;
                    paint[i]=C.Lerp(paint[i],tint,PocketCover(p)*InverseLerp(.63f,1,slopes[i].y)*.85f);
                }
                mesh.colors=paint;
                const float clumpsPerSquareMetre=22;
                for(int i=0;i<indices.Length;i+=3)
                {
                    var a=points[indices[i]];
                    if(a.x< -11 || a.z> -6 || a.y<.14f)continue;
                    var ab=points[indices[i+1]]-a;
                    var ac=points[indices[i+2]]-a;
                    var normal=V.Cross(ab,ac);
                    if(normal.y<=.72f*normal.magnitude)continue;
                    int count=FloorToInt(normal.y*.5f*clumpsPerSquareMetre+Range(0,1));
                    for(int j=0;j<count;j++)
                    {
                        float u=Range(0,1),v=Range(0,1);
                        var p=a+(u+v>1 ? ab*(1-u)+ac*(1-v) : ab*u+ac*v);
                        if(p.y<PetRedEarth.ShownHeight(p.x,p.z) || (backing && p.y<3.21f))continue;
                        float cover=PocketCover(p);
                        if(Range(0,1)>cover)continue;
                        float scale=Range(.48f,1.04f)*(.63f+.37f*cover);
                        Stamp(turfNames[Range(0,1)<.33f?1:0],p,scale,Range(-90,90),true);
                        if(cover>.74f && Range(0,1)<.046f)
                            Stamp("MilkFlowers",p,scale,Range(0,360),true);
                    }
                }
            }
            PlantShelf(transform.Find("Sunfall • Wind-cut sandstone"));
            PlantShelf(transform.Find("D • Mural backing"),true);
            foreach(var part in transform.root.GetComponentsInChildren<MeshFilter>())
                if(part.name=="DownstreamWest")PlantShelf(part.transform);
            Flush("Sunfall • Shelf grasses");
            // Tens of thousands of clumps: write the turf straight into the batch instead of the general Stamp.
            void PlantTurf(string name,V root,float scale,float angle)
            {
                if(!pieces.TryGetValue(name,out var part))return;
                int first=verts.Count;
                float c=Cos(angle*Deg2Rad)*scale,s=Sin(angle*Deg2Rad)*scale;
                foreach(var q in part.points)
                {
                    verts.Add(new V(root.x+q.x*c+q.z*s,root.y+q.y*scale,root.z+q.z*c-q.x*s));
                    normals.Add(U);
                }
                colors.AddRange(part.paint);
                foreach(int index in part.indices)tris.Add(first+index);
                MarkWind(first,root,scale*.205f,false);
            }
            var clumps=preparedMeadow??SurveyMeadow();
            preparedMeadow=null;
            foreach(var (root,cover,warmth) in clumps)
                {
                    if(cover<.16f || Range(0,1)>cover)continue;
                    float shade=warmth+Range(-.18f,.18f);
                    PlantTurf(turfNames[shade>.69f?1:shade<.38f?2:0],root,Range(.75f,1.2f)*Sqrt(cover),Range(-52,52));
                    if(cover>.76f && Noise(root.x*.7f+25,root.z*.73f+11)>.69f && Range(0,1)<.093f)
                        Stamp("MilkFlowers",root,Range(.77f,1.04f),Range(0,360),true);
                }
            Flush("Sunfall • Short meadow");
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
            cliff.transform.SetPositionAndRotation(WestShift,Quaternion.identity);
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
