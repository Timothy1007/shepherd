using UnityEngine;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;
using C = UnityEngine.Color;

namespace PetProto.Study
{
    // Scene-owned subscription survives map changes, including R and F5.
    public sealed class PaintedWorld : MonoBehaviour
    {
        [SerializeField] bool cliffOpening;
        [SerializeField] bool startInWorkshop;
        void OnEnable()
        {
            PetGame.VistaPreview=cliffOpening;
            PetGame.LandscapeReady+=Dress;
        }
        void OnDisable()
        {
            PetGame.LandscapeReady-=Dress;
            if(cliffOpening)PetGame.VistaPreview=false;
        }
        void Start()
        {
            if (startInWorkshop) return; // PetGame.Boot owns the workshop and its existing light.
            // Keep daylight alive when the outgoing game root is destroyed on F5 or restart.
            var light=gameObject.AddComponent<Light>();
            light.type=LightType.Directional;
            light.shadows=LightShadows.Soft;
            RenderSettings.sun=light;
            PetGame.CreateRedEarth(false);
        }

        public static void Dress(PetGame game)
        {
            var root=new GameObject("D • Painted landscape");
            root.transform.SetParent(game.transform,false);
            root.AddComponent<PlateauStudy>().BuildWorld(game);
        }
    }

    public sealed partial class PlateauStudy
    {
        bool world, large;
        PetGame owner;
        V AtGround(float x,float z) => P(x,large?PetGreybox.Height(x,z):PetRedEarth.Height(x,z),z);

        Material fordWall;
        readonly Vector4[] fordBalls=new Vector4[3];

        // Only the mural ridge can cover the ford in the normal exploration view.
        void UpdateFordOutline()
        {
            if(!fordWall || owner.Trio==null)return;
            var feet=PetRiver.Lc(owner.Player.transform.position);
            bool nearFord=feet.x<0 && feet.x>PetRiver.Downstream && Abs(feet.z)<=PetRiver.Width(feet.x)+1.5f;
            fordWall.SetFloat("_Landscape",mat.GetFloat("_Landscape"));
            fordWall.SetFloat("_FordOutline",nearFord ? 1 : 0);
            if(!nearFord)return;
            for(int i=0;i<fordBalls.Length;i++)
            {
                var ball=owner.Trio.BallTransform(i);
                fordBalls[i]=ball.position;
                fordBalls[i].w=owner.Trio.Has(i) ? PetTrio.Radius(i)*ball.lossyScale.x : 0;
            }
            fordWall.SetVectorArray("_FordBalls",fordBalls);
        }

        void LateUpdate()
        {
            if(!world || !owner || !mat)return;
            mat.SetFloat("_Landscape",owner.VistaPlaying ?
                V.Distance(cam.transform.position,owner.Player.transform.position) : owner.Rig.Distance);
            if(large)return;
            UpdateFordOutline();
            Shader.SetGlobalVector("_D2Walker",owner.Player.transform.position);
            Shader.SetGlobalFloat("_D2Clock",Time.time);
            if(owner.VistaPlaying || owner.RiverBusy)return;
            if(Input.GetKeyDown(KeyCode.F2)) { owner.VisitRiverFord(); return; }
            if(owner.AtFishingPier)return;
            for(int k=0;k<4;k++)
                if(k!=1 && Input.GetKeyDown(KeyCode.F1+k)) Visit(k);
        }

        public void Visit(int stop)
        {
            if(!owner.Trio.AllTogether || owner.Trio.Busy || owner.FireActLock)
            {
                owner.Banner("先讓三顆球集合，等動作結束再換景。",2);
                return;
            }
            V pos=stop==1?P(-3,0,-2):stop==2?P(17,0,8):
                  stop==3?PetRedEarth.MouthC-Z*3.8f+X*2.75f:P(1.2f,0,-13.6f);
            pos=PetRedEarth.OnGround(pos,.05f);
            owner.Player.Teleport(pos,45);
            owner.Pet.PopTo(pos+P(-.7f,.45f,.4f));
            owner.Rig.Snap();
            owner.Rig.Follow(0);
        }

        public void BuildWorld(PetGame game)
        {
            world=true;
            owner=game;
            large=game.IsGreybox;
            game.Rig.FrameHighland=!large;
            if(!large)
            {
                Shader.SetGlobalVector("_D2Walker",game.Player.transform.position);
                Shader.SetGlobalFloat("_D2Clock",Time.time);
            }
            cam=game.Rig.Camera;
            if(PetGame.VistaPreview && !large)
            {
                if(!cam.TryGetComponent<Skybox>(out var sky)) sky=cam.gameObject.AddComponent<Skybox>();
                sky.material=new Material(Resources.Load<Shader>("VistaHorizon"));
                worldMaterials.Add(sky.material);
                cam.clearFlags=CameraClearFlags.Skybox;
            }
            cam.GetUniversalAdditionalCameraData().renderPostProcessing=false;
            mat=new Material(Resources.Load<Shader>("PlateauGouache"));
            if (!large)
            {
                var feet = PetMural.SingerFeet;
                mat.SetVector("_SingerContact", new Vector4(feet.x, feet.y, feet.z, 1));
            }
            mat.SetFloat("_Highland",large?0:1);
            mat.SetFloat("_Landscape",game.Rig.Distance);
            SetStyle(3);
            foreach(var light in FindObjectsOfType<Light>())
                if(light.type==LightType.Directional)
                {
                    light.transform.rotation=Quaternion.Euler(42,83,0);
                    light.shadowBias=.042f;light.shadowNormalBias=.19f;
                    RenderSettings.sun=light;
                }
            var map=game.transform.Find("Map");
            var ground=map.Find("GroundVisual").GetComponent<MeshFilter>();
            var mesh=ground.sharedMesh;
            var positions=mesh.vertices;
            var paint=mesh.colors;
            var normals=mesh.normals;
            // Every vertex is pure maths and independent. Spreading it over all cores cuts ~0.9 s
            // from the black screen when the workshop tunnel drops into the plateau.
            System.Threading.Tasks.Parallel.For(0,positions.Length,i=>
            {
                var p=positions[i];
                float grain=Noise(p.x*.68f+20,p.z*.78f+10);
                float road=SmoothStep(0,1,InverseLerp(.61f,.86f,paint[i].r));
                C clay=C.Lerp(Paint(0xb15739),Paint(0xe69b61),grain);
                C path=C.Lerp(Paint(0xdc8050),Paint(0xf8bf7c),grain);
                C tint=C.Lerp(clay,path,road*.85f);
                if(PetGame.VistaPreview && !large && normals[i].y>.82f)
                {
                    float trail=1-SmoothStep(0,1,InverseLerp(.46f,1.46f,PetRedEarth.TrailDist(p)+.27f*(grain-.5f)));
                    tint=C.Lerp(tint,Tone(Paint(0xffbf7c),.79f+.21f*grain),trail*.65f);
                }
                if(large || p.y<-.38f) tint=C.Lerp(tint,paint[i].linear,.45f);
                if(normals[i].y<.76f) tint=C.Lerp(Paint(0x944334),Paint(0xda8050),Repeat(p.y*1.74f+grain*.38f,1));
                if(!large && p.y<-.15f)
                {
                    var channel=PetRiver.Lc(p);
                    float distance=channel.x>0 && channel.x<=PetRiver.Length ? Abs(channel.z) : PetRedEarth.RiverDist(p);
                    float bed=1-SmoothStep(0,1,InverseLerp(1.2f,2.75f,distance));
                    tint=C.Lerp(tint,paint[i].linear,bed*.9f);
                }
                paint[i]=Tone(tint,.88f+.22f*grain);
            });
            mesh.colors=paint;
            ground.GetComponent<Renderer>().sharedMaterial=mat;

            // Convert only static vertex-colour batches. Live puzzle pieces keep their own materials.
            foreach(var r in map.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(r.name=="GroundVisual") continue;
                if(r.name=="Hearth" || r.name=="RedEarthProps" || r.name=="MuralStatic" || r.name=="FarMesas" ||
                   r.name=="CaveMouth" || r.name=="BrokenBridge" ||
                   (!large && (r.name=="Cairn" || r.name=="StairsMesh" || r.name=="Dam" || r.name=="DamGate")))
                {
                    var m=r.GetComponent<MeshFilter>().sharedMesh;
                    var colors=m.colors;
                    for(int k=0;k<colors.Length;k++)
                    {
                        C c=colors[k].linear;
                        c.a=1;
                        colors[k]=Tone(c,1.22f);
                    }
                    m.colors=colors;
                    r.sharedMaterial=mat;
                }
                if(large && r.sharedMaterial && (r.sharedMaterial.name=="GreyLeaf" ||
                    r.sharedMaterial.name=="GreyTrunk" || r.sharedMaterial.name=="GreyBaobab"))
                    r.enabled=false;
                // Inactive Stream meshes belong to SetupRiver. StepRiver owns visibility and height.
                if(!large && r.transform.parent==map && r.name.StartsWith("Stream") &&
                   int.TryParse(r.name.Substring(6),out int section))
                    DressStream(r,section);
                if(large && (r.name.StartsWith("River")||r.name=="SaltLake"))
                {
                    var water=new Material(mat);
                    water.SetFloat("_WaterOnly",1);
                    r.sharedMaterial=water;
                    worldMaterials.Add(water);
                }
            }
            if(large) DressRegion(map);
            else DressHighland(map);
        }

        readonly System.Collections.Generic.List<Material> worldMaterials=new System.Collections.Generic.List<Material>();

        // Reuse the study's local modelling tools on sloping ground and on the rotated mural.
        void Place(int start,V offset,Quaternion rotation)
        {
            for(int i=start;i<verts.Count;i++)
            {
                verts[i]=offset+rotation*verts[i];
                normals[i]=rotation*normals[i];
            }
        }
        void Mesa(V foot,float rx,float rz,float height)
        {
            int start=verts.Count;
            Ridge(0,0,rx,rz,height);
            Place(start,foot,Quaternion.identity);
            if(large || foot.x>29 || foot.x< -31 || foot.z< -26)return;
            footprints.Add(new Bounds(foot+U*(height*.5f),P(rx*2.12f,height+1,rz*2.12f)));
            rockFeet.Add((foot,rx,rz));
        }

        readonly System.Collections.Generic.List<(V foot,float rx,float rz)> rockFeet=new System.Collections.Generic.List<(V,float,float)>();
        void Scree(V foot,float rx,float rz)
        {
            // Low chips around exposed toes soften the join without blocking routes.
            for(int i=0;i<22;i++)
            {
                float a=i*2.4f;
                V p=AtGround(foot.x+Cos(a)*rx*R(.95f,1.28f),foot.z+Sin(a)*rz*R(.95f,1.28f));
                if(Abs(p.y-foot.y)>.85f || PetMural.Busy(p) || PetRedEarth.RiverDist(p)<2.4f ||
                    PetRedEarth.TrailDist(p)<1 || PetRiver.InTrench(p,1))continue;
                float size=R(.07f,.28f);
                Form(p-U*size*.44f,size*1.34f,size,size*.81f,Paint(0xb96545,R(.8f,1.24f)),.7f,a,7);
            }
        }

        readonly System.Collections.Generic.List<Bounds> footprints=new System.Collections.Generic.List<Bounds>();

        void FlushRock(string label)
        {
            Flush(label);
            var g=transform.GetChild(transform.childCount-1);
            g.gameObject.AddComponent<MeshCollider>().sharedMesh=g.GetComponent<MeshFilter>().sharedMesh;
        }

        void CacheFootprints(Transform map)
        {
            foreach(var col in map.GetComponentsInChildren<Collider>())
            {
                if(!col.enabled || col.isTrigger || col.name=="Ground" || col.name=="SafetyFloor")continue;
                var box=col.bounds;
                box.Expand(.36f);
                footprints.Add(box);
            }
            foreach(var solid in GetComponentsInChildren<Collider>())
                if(!(solid is MeshCollider))footprints.Add(solid.bounds);
            foreach(Transform t in transform)
                if(t.TryGetComponent<MeshCollider>(out var wall) && wall.name=="D • Mural backing")
                    footprints.Add(wall.bounds);
        }

        bool ClearSite(V p)
        {
            if(PetMural.Busy(p) || PetRiver.InTrench(p,.6f) || PetRedEarth.TrailDist(p)<.87f)return false;
            var probe=p+U*.14f;
            foreach(var b in footprints) if(b.Contains(probe))return false;
            return Abs(AtGround(p.x+.16f,p.z).y-p.y)<.105f && Abs(AtGround(p.x-.16f,p.z).y-p.y)<.105f &&
                   Abs(AtGround(p.x,p.z+.16f).y-p.y)<.105f && Abs(AtGround(p.x,p.z-.16f).y-p.y)<.105f;
        }

        void Baobab(V p,float s)
        {
            int startIndex=verts.Count;
            C bark=Paint(0x896451);
            // Continuous fluted trunk. Each buttress widens into the local slope.
            const int count=48;
            V[] prev=new V[count],row=new V[count];
            float[] heights={-.26f,.055f,.28f,.76f,1.62f,2.85f,3.72f,4.36f,4.88f};
            float[] radii={1.52f,1.44f,1.34f,1.26f,1.31f,1.24f,1.08f,.8f,.48f};
            float[] flare={.69f,.61f,.4f,.19f,.055f,.045f,.04f,.06f,.04f};
            for(int k=0;k<heights.Length;k++)
            {
                float h=heights[k];
                for(int i=0;i<count;i++)
                {
                    float a=i*2*PI/count;
                    float rib=Pow(Max(0,Cos(8*a+.36f*Sin(3*a)+h*.39f)),2)*(.85f+.2f*Sin(5*a));
                    float r=radii[k]*(1+.038f*Cos(3*a+h*.3f))+flare[k]*rib;
                    V q=p+s*P(r*Cos(a)+.11f*Sin(h*.94f),0,r*Sin(a));
                    float rise=k<4?(AtGround(q.x,q.z).y-p.y)*(1-k/4f):0;
                    row[i]=q+U*(h*s+rise);
                }
                if(k>0)for(int i=0;i<count;i++)
                {
                    int j=(i+1)%count;
                    C tint=Tone(bark,1+.052f*Sin(i*4.7f));
                    Face(prev[j],prev[i],row[i],Tone(tint,k<3?.71f:.96f),tint,row[j]);
                }
                var tmp=prev;prev=row;row=tmp;
            }
            for(int i=2;i<count;i++) Face(prev[0],prev[i],prev[i-1],bark,bark);
            for(int i=0;i<10;i++)
            {
                float a=i*2.4f;
                V d=P(Cos(a),0,Sin(a));
                V start=p+U*4.38f*s;
                V joint=start+(d*R(.9f,1.6f)+U*R(.6f,1.2f))*s;
                Branch(start,joint,.34f*s,.16f*s,bark);
                for(int j=-1;j<=1;j+=2)
                {
                    V end=joint+(d*.58f+V.Cross(d,U)*j*.43f+U*R(.48f,1.25f))*s;
                    Branch(joint,end,.17f*s,.06f*s,bark);
                    Form(end-U*.12f*s,.9f*s,.71f*s,.42f*s,Paint(0x778135),.86f,a,10,.18f);
                    Form(end+U*.16f*s,.64f*s,.57f*s,.36f*s,Paint(0xa0a344),.9f,a,9,.16f);
                }
            }
            MarkWind(startIndex,p,6.6f*s,true);
        }

        void SaltBasin()
        {
            // A distant, non-walkable catchment. Fade into the base of the east cliff.
            float Shore(float x,float z)
            {
                float u=(x-57)/16, v=(z-14)/10;
                return u*u+v*v+.39f*(Noise(x*.22f,z*.21f)-.5f);
            }
            V Point(float x,float z)
            {
                float d=Shore(x,z);
                float rise=SmoothStep(0,1,InverseLerp(1,1.8f,d));
                float relief=Noise(x*.078f,z*.094f)*1.55f+Noise(x*.32f,z*.29f)*.22f;
                return P(x,-12.48f+rise*relief*SmoothStep(0,1,InverseLerp(25,34,x)),z);
            }
            C Sand(float x,float z)
            {
                float d=Shore(x,z);
                var ochre=C.Lerp(Paint(0x98543d),Paint(0xdaa057),Noise(x*.16f,z*.19f));
                var pink=C.Lerp(Paint(0xc77d77),Paint(0xffcea3),Clamp01(d));
                return C.Lerp(pink,ochre,SmoothStep(0,1,InverseLerp(1,1.25f,d)));
            }
            for(int x=23;x<108;x++)
                for(int z=-62;z<86;z++)
                {
                    Face(Point(x,z),Point(x,z+1),Point(x+1,z+1),Sand(x,z),Sand(x+1,z+1),Point(x+1,z));
                    colors[colors.Count-3]=Sand(x,z+1);
                    colors[colors.Count-1]=Sand(x+1,z);
                }
            for(int i=0;i<195;i++)
            {
                var p=Point(R(31,74),R(-30,45));
                if(Shore(p.x,p.z)<1.35f)continue;
                float s=R(.42f,1.2f);
                Branch(p-U*.2f,p+U*s,.12f*s,.06f*s,Paint(0x764e38));
                Form(p+U*s,1.2f*s,.88f*s,.48f*s,Paint(0x87813d),.8f,0,7,.23f);
            }
            Flush("D • Salt basin");
        }

        void DressHorizon()
        {
            SaltBasin();
            // Recessive stepped silhouettes beyond the playable rim. No gameplay colliders.
            for(int i=0;i<11;i++)
            {
                float x=-35+i*6.4f;
                var south=AtGround(x,-29-R(0,3));
                if(PetRedEarth.RiverDist(south)>6) Mesa(south-U*.8f,R(3,5),3,R(2,5));
                var west=AtGround(-36-R(0,2),-28+i*5.3f);
                Mesa(west-U*1.2f,4,R(3,5),R(3,7));
            }
            // Lowland shelves and isolated flat-topped hills on the way to the salt lake.
            for(int i=0;i<16;i++)
            {
                var p=P(R(32,41),-12.61f,-34+i*5.6f);
                Form(p,R(4,8),R(3,6),R(.6f,1.6f),Paint(0xb56542),.76f,R(-.5f,.5f),13);
                if(i%3==1) Mesa(p,R(2,4),R(2,4),R(3,6));
            }
            if(PetGame.VistaPreview)
            {
                // Curved outer escarpment hides the straight edges of the lowland.
                for(int i=0;i<31;i++)
                {
                    float angle=-1.52f+i*.106f;
                    float range=R(53,60);
                    var at=P(Cos(angle)*range,-13,Sin(angle)*range);
                    float h=R(10,18);
                    Form(at,10,9,h,Paint(0x995343),.68f,angle,13);
                    Form(at+U*(h-.4f),8,7,1.1f,Paint(0xcc8551),.64f,angle,13);
                }
            }
            Flush("D • Distant escarpments");
        }

        void DressHighland(Transform map)
        {
            foreach(Transform t in map)
            {
                if(t.name.StartsWith("RedCliff") || t.name.StartsWith("RedSpire"))
                {
                    var renderers=t.GetComponentsInChildren<MeshRenderer>();
                    if(renderers.Length==0) continue;
                    Bounds b=renderers[0].bounds;
                    foreach(var r in renderers){ b.Encapsulate(r.bounds); r.enabled=false; }
                    var p=t.position;
                    if(t.name.StartsWith("RedSpire"))
                        Mesa(p,1.27f,1.11f,Min(6f,b.size.y));
                    else if(p.z < -21.5f)
                    {
                        var foot=P(p.x,-.2f,-23.65f);
                        if(PetRedEarth.RiverDist(foot)>5.4f) Mesa(foot,3.48f,1.8f,2.24f);
                    }
                    else if(p.x < -25)
                        Mesa(p-X*.65f,2.05f,3.36f,3.8f);
                    else
                        Mesa(P(p.x,-.26f,p.z),1.86f,2.16f,p.z < -11 ? 2.86f : 4.24f);
                }
            }
            for(int i=-6;i<=5;i++)
            {
                float x=i*4.8f;
                if(Abs(x-6)<8.5f)continue;
                Mesa(P(x,0,21),3.4f,2.7f,R(8,12));
            }
            // One mesh per reach for both the painted surface and collision. No extra scenery in the ford.
            FlushRock("D • Layered cliffs");
            const float capHeight=.23f; // Ridge cap starts .08 below the rim and is .31 thick.
            foreach(var rock in PetGame.RiverRocks)
            {
                int start=verts.Count;
                Ridge(0,0,rock.w,rock.w*.94f,rock.y-PetRiver.Water-capHeight,true);
                Place(start,PetRiver.W(rock.x,PetRiver.Water,rock.z),Quaternion.Euler(0,PetRiver.Yaw,0));
            }
            FlushRock("D • River sandstone");
            foreach(Transform t in map)
            {
                if(t.name=="BaobabTrunk")
                {
                    Baobab(AtGround(t.position.x,t.position.z),t.GetComponent<CapsuleCollider>().height/5.2f);
                    continue;
                }
                if(t.name!="AcaciaTrunk")continue;
                var trunk=t.GetComponent<CapsuleCollider>();
                float scale=trunk.height/2.2f;
                if(t.position.z < -18)scale*=.64f;
                // The valley tree predates the wider channel. Move its roots and trunk collider together.
                var site=t.position;
                var river=PetRiver.Lc(site);
                const float rootClearance=1.95f;
                if(river.x>=PetRiver.Downstream && river.x<0 && river.z<0)
                {
                    river.z=Min(river.z,-PetRiver.Width(river.x)-rootClearance);
                    site=PetRiver.W(river);
                }
                var root=AtGround(site.x,site.z)-U*.18f;
                Acacia(root.x,root.z,scale);
                var axis=P(.25f,2.29f,.03f)*scale;
                t.SetPositionAndRotation(root+axis*.5f,Quaternion.FromToRotation(U,axis));
                trunk.radius=.265f*scale;
                trunk.height=axis.magnitude+trunk.radius;
            }
            Flush("D • Thorn trees");
            // Front of the sandstone stays behind the actual stamp plane.
            int first=verts.Count;
            Ridge(-2.14f,1.84f,1.65f,1.35f,3.69f);
            Ridge(.05f,2.1f,1.7f,1.62f,4.62f);
            Ridge(2.38f,1.62f,1.37f,1.32f,3.41f);
            Place(first,PetMural.WallC,PetMural.WallRot);
            FlushRock("D • Mural backing");
            fordWall=new Material(mat);
            worldMaterials.Add(fordWall);
            transform.GetChild(transform.childCount-1).GetComponent<MeshRenderer>().sharedMaterial=fordWall;
            first=verts.Count;
            for(int i=0;i<4;i++)
                Form(P(0,i*.72f,.18f),3.63f,.72f,.84f,Paint(0xb85a39),.29f,0,18,.035f);
            Form(P(.03f,2.93f,.1f),3.73f,1.08f,.4f,Paint(0xde8151),.36f,.035f,20,.06f);
            Jar(-3.36f,-1.31f,.67f);Jar(-3,-1.47f,.42f);Jar(3,-1.12f,.86f);
            for(int j=0;j<6;j++)
                Form(P(-.35f-j*.27f,-.079f,-1.84f-j*.61f),.41f,.24f,.13f,Paint(0xe9a26a),.71f,.24f,9);
            Place(first,PetMural.WallC,PetMural.WallRot);
            Flush("D • Painted sandstone");
            transform.GetChild(transform.childCount-1).GetComponent<MeshRenderer>().sharedMaterial=fordWall;
            Painting();
            for(int i=0;i<3;i++)
            {
                var p=PetMural.Pits[i].P;
                int hue=i==0?0xc83b21:i==1?0xf8a528:0x2264c7;
                Form(p-U*.18f,.91f,.77f,.29f,Paint(0x994e36));
                Form(p+U*.07f,.74f,.62f,.105f,Paint(hue,1,.44f),.9f);
                for(int j=0;j<11;j++)
                {
                    float a=j*.571f,s=R(.085f,.195f);
                    V pos=p+P(.9f*Cos(a),-.045f,.77f*Sin(a));
                    Form(pos,s*1.31f,s,s*1.3f,Paint(j%3==0?hue:0xd98b56),.69f,a,7);
                    PetArt.Solid(transform,"Pigment rim",pos+U*.044f,P(s*1.92f,s*1.98f,s*1.6f),a*Mathf.Rad2Deg);
                    if(i==1) Tuft(pos,.37f,false,true);
                }
            }
            Flush("D • Pigments");
            foreach(var rock in rockFeet) Scree(rock.foot,rock.rx,rock.rz);
            Flush("D • Sandstone chips");
            DressHorizon();
            if(PetGame.VistaPreview) DressLookout();
            Physics.SyncTransforms();
            CacheFootprints(map);
            RiverBanks();
            if(PetGame.VistaPreview) DressSavanna();
            for(int i=0;i<5600;i++)
            {
                float x=R(-28,24),z=R(-22,18);
                V p=AtGround(x,z);
                if(p.y<-.2f || !ClearSite(p))continue;
                if(i%4==0) Gravel(p);
                if(Noise(x*.67f+12,z*.68f+10)<.51f) continue;
                for(int j=0;j<3;j++)
                {
                    var seed=AtGround(x+R(-.3f,.3f),z+R(-.3f,.3f));
                    if(ClearSite(seed)) Tuft(seed-U*.04f,R(.16f,.42f),false,R()<.08f);
                }
            }
            for(int i=0;i<200;i++)
            {
                V p=AtGround(R(-3,4.5f),R(-19,-10));
                if(!ClearSite(p)||p.y<-.07f||Abs(PetMural.ToLocal(p).x)<.95f)continue;
                Tuft(p-U*.02f,R(.18f,.35f),false,R()<.32f);
            }
            // Finer clusters in the playable valley.
            for(int i=0;i<820;i++)
            {
                V p=AtGround(R(-3.6f,7.7f),R(-20,-8));
                var l=PetMural.ToLocal(p);
                if(!ClearSite(p) || p.y<-.18f || l.z>-.8f || Abs(l.x-.45f*(l.z+1))<.78f)continue;
                if(i%4==0)Gravel(p);
                if(Noise(p.x*.81f,p.z*.8f)<.45f)continue;
                Tuft(p-U*.03f,R(.19f,.48f),false,R()<.22f);
            }
            Flush("D • Golden grass and shale");
            // Sparse sunlit seeds, anchored outside the puzzle routes and the river.
            for(int i=0;i<380;i++)
            {
                var p=AtGround(R(-26,22),R(-21,17));
                if(!ClearSite(p) || PetRedEarth.RiverDist(p)<4 || p.y<-.1f)continue;
                p+=U*R(.24f,1.2f);
                float r=R(.012f,.033f);
                var light=Paint(0xffdb8a,1,.12f);
                Face(p-X*r,p+U*r,p+X*r,light,light,p-U*r);
                var seed=new Vector4(p.x,p.z,R(),73);
                for(int j=0;j<4;j++)motion.Add(seed);
            }
            Flush("D • Drifting seeds");
            var seeds=transform.GetChild(transform.childCount-1);
            seeds.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var mesh=seeds.GetComponent<MeshFilter>().sharedMesh;
            var bounds=mesh.bounds;bounds.Expand(6);mesh.bounds=bounds;
        }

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
            for(int i=0;i<15;i++)
            {
                var p=AtGround(-22.85f+.22f*Sin(i),-6.45f-.49f*i);
                Form(p-U*.075f,.22f,.17f,.2f,Paint(0xecac67),.72f,i,8);
            }
            Flush("D4 • Hoof trail");
        }

        void DressSavanna()
        {
            // Cluster grass on the middle terrace and in the southern basin. Keep crests open.
            for(int tile=-3;tile<3;tile++)
            {
                for(int i=0;i<1100;i++)
                {
                    var p=AtGround(tile*9+R(0,9),R(-20,10));
                    if(p.y>7 || p.y<-.12f || PetRedEarth.RiverDist(p)<2.9f ||
                        PetMural.Dist(p)<5 || V.Distance(p,PetRedEarth.VillageC)<6.6f)continue;
                    float patch=Noise(p.x*.15f+43,p.z*.26f+10)+.33f*Noise(p.x*.61f,p.z*.74f);
                    if(patch<.66f || !ClearSite(p))continue;
                    for(int k=0;k<4;k++)
                    {
                        var q=AtGround(p.x+R(-.34f,.34f),p.z+R(-.29f,.29f));
                        if(Abs(q.y-p.y)>.2f || PetRedEarth.TrailDist(q)<.82f)continue;
                        Tuft(q-U*.045f,R(.31f,.72f)*patch,false,R()<.035f);
                    }
                }
                if(verts.Count>0)Flush("D4 • Grassland "+tile);
            }
        }

        void Gravel(V p)
        {
            float s=R(.047f,.19f);
            Form(p-U*s*.2f,s*1.3f,s*.8f,s*.78f,Paint(0xb36241,R(.8f,1.38f)),.75f,R(0,6),7);
        }
        // Keep each gameplay transform. Consecutive sections share a miter at every bend.
        void DressStream(MeshRenderer renderer,int section)
        {
            var path=PetRedEarth.RiverPts;
            if(section<1 || section+1>=path.Length)return;
            Vector2 Across(int i)
            {
                var before=(path[i]-path[i-1]).normalized;
                var after=i+1<path.Length?(path[i+1]-path[i]).normalized:before;
                var along=(before+after).normalized;
                return new Vector2(-along.y,along.x)/Max(.8f,Vector2.Dot(before,along));
            }
            const int width=20;
            var a=path[section];
            var b=path[section+1];

            var left=Across(section);
            var right=Across(section+1);
            int rows=CeilToInt(Vector2.Distance(a,b)*3);
            var points=new V[(width+1)*(rows+1)];
            var tint=new C[points.Length];
            var indices=new int[rows*width*6];
            int index=0;
            for(int row=0;row<=rows;row++)
            {
                float t=(float)row/rows;
                for(int col=0;col<=width;col++)
                {
                    float cross=2f*col/width-1;
                    var q=Vector2.Lerp(a,b,t)+Vector2.Lerp(left,right,t)*(cross*2.55f);
                    int k=row*(width+1)+col;
                    points[k]=renderer.transform.InverseTransformPoint(P(q.x,renderer.transform.position.y,q.y));
                    tint[k]=C.Lerp(Paint(0x256875,1,.5f),Paint(0x96d3ac,1,.5f),SmoothStep(0,1,Abs(cross)));
                    if(row==0 || col==0)continue;
                    int prev=k-width-1;
                    indices[index++]=prev-1; indices[index++]=prev; indices[index++]=k;
                    indices[index++]=prev-1; indices[index++]=k; indices[index++]=k-1;
                }
            }
            var stream=renderer.GetComponent<MeshFilter>().sharedMesh;
            stream.Clear();
            stream.vertices=points;
            stream.colors=tint;
            stream.triangles=indices;
            stream.RecalculateNormals();
            renderer.sharedMaterial=mat;
        }

        void RiverBanks()
        {
            var pts=PetRedEarth.RiverPts;
            for(int j=3;j<pts.Length-1;j++)
            {
                Vector2 a=pts[j],b=pts[j+1];
                var dir=(b-a).normalized;
                var side=new Vector2(-dir.y,dir.x);
                V At(float t,float k)
                {
                    var q=Vector2.LerpUnclamped(a,b,t)+side*k;
                    return P(q.x,-.56f,q.y);
                }
                for(int k=0;k<100;k++)
                {
                    V p=At(R(),(k%2==0?1:-1)*R(1.9f,2.65f));
                    var bank=AtGround(p.x,p.z);
                    if(bank.y>-.6f && ClearSite(bank)) Tuft(bank-U*.05f,R(.21f,.61f),false,R()<.08f);
                }
            }
            Flush("D • Riverbank grasses");
        }
        void DressRegion(Transform map)
        {
            var start=PetGreybox.StartPos;
            for(int i=0;i<14;i++)
            {
                float a=i*2.4f;
                V p=AtGround(start.x+Cos(a)*R(5,19),start.z+Sin(a)*R(5,19));
                if(Abs(p.y-start.y)>2 || (p-PetGreybox.WorkshopC).sqrMagnitude<36) continue;
                if(i%3==0)Acacia(p.x,p.z,.86f);
                else Form(p-U*.13f,R(.55f,1.39f),.65f,R(.45f,1.1f),Paint(0xd98152));
            }
            Flush("D • Upper plateau");
            // Tile the larger route study to keep off-screen vegetation culled.
            for(int x=-160;x<160;x+=40)for(int z=-125;z<125;z+=42)
            {
                for(int i=0;i<155;i++)
                {
                    V p=AtGround(x+R(0,40),z+R(0,42));
                    if(p.y<-.25f)continue;
                    Tuft(p-U*.05f,R(.25f,.68f),false,R()<.11f);
                    if(i%5==0)Gravel(p);
                }
                Flush("D • Regional grass");
            }
            foreach(Transform t in map)
            {
                if(t.name=="TreeCol"||t.name=="BaobabCol")
                {
                    Acacia(t.position.x,t.position.z,t.name=="BaobabCol"?1.55f:R(.8f,1.18f));
                    if(verts.Count>60000) Flush("D • Regional grove");
                }
                if(t.name=="WorkshopRock"){
                    t.GetComponent<Renderer>().enabled=false;
                    Mesa(t.position-U*7,9,5,15);
                }
            }
            Flush("D • Regional cliffs");
            // Scattered ledges rooted on steep terrain. Never block flat routes or bridge decks.
            for(int x=-155;x<156;x+=24)for(int z=-120;z<120;z+=24)
            {
                for(int i=0;i<16;i++){
                    V p=AtGround(x+R(0,23),z+R(0,23));
                    float dy=Max(AtGround(p.x+1.6f,p.z).y,AtGround(p.x,p.z+1.6f).y)-p.y;
                    if(dy>2.4f) Mesa(p-U*.35f,1.36f,1.35f,Min(5f,dy));
                }
                if(verts.Count>20000)Flush("D • Regional ledges");
            }
            if(verts.Count>0)Flush("D • Regional ledges");
        }
    }
}
