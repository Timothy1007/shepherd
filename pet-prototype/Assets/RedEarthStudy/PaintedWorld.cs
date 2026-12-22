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
            if(cliffOpening)PetRedEarth.UseLatestWest(true);
            PetGame.LandscapeReady+=Dress;
            if(cliffOpening)PetRedEarth.GroundPrepared+=PlateauStudy.PrepareMeadow;
        }
        void OnDisable()
        {
            PetGame.LandscapeReady-=Dress;
            PetRedEarth.GroundPrepared-=PlateauStudy.PrepareMeadow;
            if(cliffOpening){ PetGame.VistaPreview=false; PetRedEarth.UseLatestWest(false); }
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
        V AtGround(float x,float z) => P(x,large?PetGreybox.Height(x,z):PetRedEarth.ShownHeight(x,z),z);

        void LateUpdate()
        {
            if(!world || !owner || !mat)return;
            float range=owner.VistaPlaying ? V.Distance(cam.transform.position,owner.Player.transform.position) : owner.Rig.Distance;
            // The new meadow is 40 m deeper. Keep the middle-distance grove visible through the opening haze.
            if(PetRedEarth.WestV43 && owner.VistaPlaying)range+=19f;
            mat.SetFloat("_Landscape",range);
            if(large)return;
            if(owner.Player)duskStars.Sway(owner.Player.transform.position,Time.time,Time.deltaTime);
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
            V pos=stop==1?P(-3,0,-2):stop==2?PetRedEarth.VillageC+P(-1.4f,0,-1.5f):
                  stop==3?PetRedEarth.MouthC-Z*3.8f+X*2.75f:P(PetMural.ZoneC.x,0,PetMural.ZoneC.y);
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
            if(large || foot.x>29 || foot.x< -1-PetRedEarth.WestReach || foot.z< -26)return;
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
            // Cheapest test first: the slope comes straight from the ground grid, the others walk whole paths.
            if(Abs(AtGround(p.x+.16f,p.z).y-p.y)>=.105f || Abs(AtGround(p.x-.16f,p.z).y-p.y)>=.105f ||
               Abs(AtGround(p.x,p.z+.16f).y-p.y)>=.105f || Abs(AtGround(p.x,p.z-.16f).y-p.y)>=.105f)return false;
            if(PetMural.Busy(p) || PetRiver.InTrench(p,.6f) || PetRedEarth.TrailDist(p)<.87f)return false;
            var probe=p+U*.14f;
            foreach(var b in footprints) if(b.Contains(probe))return false;
            return true;
        }
    }
}
