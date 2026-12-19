using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 傳火（使用者 2026-12-12）：場景裡燒著的火堆（可以吸火）、熄掉的火把（分一份火點亮）、大燈（要好幾份）。
    /// 赤土高原：石圈＋木柴、木柱＋火盆、發光的火焰＋點光源。
    /// </summary>
    public sealed class PetFireSpot
    {
        /// <summary>Campfire 火堆（吸火）；Torch 火把（照路）；Beacon 烽火石堆（路標，點亮以後變成可以吸火的休息點）；Brazier 火盆；GreatLamp 大燈。</summary>
        public enum Kind { Campfire, Torch, GreatLamp, Beacon, Brazier, Hearth, Fuse }   // Hearth：守火窟的火塘和火種罐（點亮後可以吸火）；Fuse：引線起點的油碗
        public Kind Type;
        public Vector3 Pos;          // 地面上的位置
        public Vector3 FlameAt;      // 火焰的位置
        public int Cost = 1;         // 點亮要幾份火
        public bool Lit;
        public bool Source => Type == Kind.Campfire || ((Type == Kind.Beacon || Type == Kind.Hearth) && Lit);   // 燒著的火堆、點亮的烽火：可以吸火（吸不完）
        /// <summary>E 提示的距離（從 Pos 算）。</summary>
        public float Reach = 1.5f;
        public int MinStack = 1;     // 要幾顆疊起來才搆得到（守火窟的高油碗要 2）
        public Transform Flame;
        public Light Light;
        public float LitT;           // 剛點亮的動畫
        public float BaseRange, BaseIntensity, FlameScale;
        public float Dip;            // 被吸的時候火變小（0..1，由遊戲設定）

        public void SetLit(bool on)
        {
            Lit = on; LitT = on ? 0f : -1f;
            if (Flame != null) Flame.gameObject.SetActive(on);
            if (Light != null) Light.enabled = on;
        }

        public void Step(float t, float dt)
        {
            if (!Lit || Flame == null) return;
            if (LitT >= 0f) LitT = Mathf.Min(1f, LitT + dt / 0.6f);
            float grow = (LitT < 0f ? 1f : Mathf.SmoothStep(0f, 1f, LitT)) * (1f - 0.45f * Dip);
            // 火焰形狀輕輕晃；照到地上的光幾乎不閃（使用者 2026-12-13：火一閃一閃不穩定）
            float f = 1f + 0.07f * Mathf.Sin(t * 8f + Pos.x) + 0.05f * Mathf.Sin(t * 3.7f + Pos.z);
            float lf = 1f + 0.035f * Mathf.Sin(t * 2.3f + Pos.x);
            Flame.localScale = new Vector3(FlameScale, FlameScale * f, FlameScale) * grow;
            if (Light != null) { Light.intensity = BaseIntensity * lf * grow; Light.range = BaseRange * Mathf.Lerp(0.3f, 1f, grow); }
        }
    }

    public static class PetFire
    {
        static Material flameMat;

        static void Mats()
        {
            if (flameMat != null) return;
            flameMat = PetArt.Glow("FireFlame", new Color(1f, 0.42f, 0.1f), 1.25f);
        }

        // Bevelled rings share one vertex-colour batch per hearth.
        static Material clay, livingFire;
        static Mesh plume;
        static void Hearth(Transform root, Vector3 ground, bool beacon, bool tower=false, bool torch=false)
        {
            var v = new List<Vector3>();
            var c = new List<Color>();
            var tr = new List<int>();
            Color Tint(int rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            var rng = new System.Random(137 + Mathf.RoundToInt(ground.x*13));
            float R() => (float)rng.NextDouble();
            var up = Vector3.up;
            Vector3 Rad(float a) => new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            void Block(Vector3 p, float rx, float rz, float h, int rgb, int n=12, float yaw=0, float taper=.88f)
            {
                var rot = Quaternion.Euler(0,yaw,0);
                Vector3 Pt(int i,float y,float r)
                {
                    var d=Rad(2*Mathf.PI*i/n);
                    return ground+p+rot*new Vector3(rx*r*d.x,h*y,rz*r*d.z);
                }
                for(int i=0;i<n;i++)
                {
                    void Band(float y,float r,float y2,float r2,float shade)
                    {
                        int b=v.Count;
                        v.Add(Pt(i,y,r)); v.Add(Pt(i,y2,r2)); v.Add(Pt(i+1,y2,r2)); v.Add(Pt(i+1,y,r));
                        Color col=Tint(rgb)*(shade*(.94f+.1f*R())); col.a=1;
                        for(int k=0;k<4;k++) c.Add(col);
                        if(r2>0){tr.Add(b);tr.Add(b+1);tr.Add(b+2);}
                        tr.Add(b);tr.Add(b+2);tr.Add(b+3);
                    }
                    Band(0,.79f,.19f,1,.68f);
                    Band(.19f,1,.78f,taper,.96f);
                    Band(.78f,taper,1,taper*.81f,1.12f);
                    Band(1,taper*.81f,1,0,1.04f);
                }
            }
            void Ring(int count,float r,float y,float h,float width,float depth)
            {
                int[] colors={0xa95539,0xd28454,0x874337,0xb46949,0xe19d68};
                for(int i=0;i<count;i++)
                {
                    float a=2*Mathf.PI*i/count+y*3;
                    Block(Rad(a)*(r+.025f*R())+up*y,depth,width,h*(.89f+.2f*R()),colors[rng.Next(colors.Length)],7,-a*Mathf.Rad2Deg+12*R());
                }
            }
            void Pattern(float y0,float radius,float size)
            {
                for(int i=0;i<12;i++)
                {
                    float a=(i+.5f)*Mathf.PI/6;
                    PetGlade.AddBox(v,c,tr,ground+Rad(a)*radius+up*y0,new Vector3(.065f,size,size),
                        Quaternion.Euler(0,-a*Mathf.Rad2Deg,0)*Quaternion.Euler(45,0,0),Tint(0xffcf80));
                }
            }
            if(torch)
            {
                Ring(6,.224f,-.12f,.3f,.146f,.135f);
                Block(-up*.12f,.126f,.126f,2.08f,0x82432b,8,0,.82f);
                Block(up*.17f,.15f,.15f,.28f,0x512c23,8);
                Block(up*1.22f,.128f,.128f,.36f,0x20717a,8);
                for(int i=0;i<3;i++) Block(up*(1.25f+i*.115f),.143f,.143f,.055f,0xf2b265,8);
                for(int i=0;i<7;i++)
                {
                    float a=360f*i/7;
                    var rot=Quaternion.Euler(0,a,0);
                    PetGlade.AddBox(v,c,tr,ground+up*1.88f+rot*Vector3.right*.138f,
                        new Vector3(.102f,.64f+.14f*R(),.13f),rot*Quaternion.Euler(0,0,-14),Tint(i%2==0?0x663328:0x3a2422));
                }
                Block(up*1.65f,.204f,.204f,.37f,0xb44b28,10,0,1.29f);
                for(int j=0;j<4;j++) Block(up*(1.68f+j*.089f),.217f+j*.019f,.217f+j*.019f,.072f,0xfcbd68,10,.0f,1);
                Block(up*2,.218f,.218f,.19f,0x382428,9);
            }
            else if(tower)
            {
                Ring(9,.7f,-.13f,.5f,.29f,.24f);
                Block(-up*.14f,.81f,.81f,.81f,0xa75335);
                Block(up*.54f,.83f,.83f,.22f,0xffbb6b);
                Block(up*.71f,.64f,.64f,1.32f,0xb9512c,12,0,.77f);
                Block(up*1.92f,.51f,.51f,1.94f,0xc56336,12,0,.8f);
                for(int k=0;k<3;k++)
                {
                    float h=1.01f+k*1.17f, r=.65f-k*.085f;
                    Block(up*h,r,r,.4f,0x22696b,12,0,.98f);
                    Pattern(h+.2f,r*.96f,.16f);
                    for(int i=0;i<2;i++) Block(up*(h-.026f+i*.352f),r+.06f,r+.06f,.105f,0xfbc472);
                }
                Block(up*3.77f,.55f,.55f,.35f,0x78362b,12,0,1.24f);
                Block(up*4,.69f,.69f,.62f,0xb84b2b,12,0,1.45f);
                Block(up*4.46f,1.035f,1.035f,.22f,0xfebb67);
            }
            else if(beacon)
            {
                Block(-up*.13f,1.09f,1.09f,.77f,0x713b30);
                Ring(11,.99f,-.14f,.54f,.35f,.32f);
                Ring(9,.78f,.28f,.43f,.34f,.31f);
                Block(up*.56f,.89f,.89f,.28f,0xe8a566);
                Block(up*.76f,.71f,.71f,1.1f,0xa74427,12,0,.72f);
                Block(up*.87f,.722f,.722f,.09f,0xffcc83);
                Block(up*1.02f,.68f,.68f,.36f,0x23686b);
                Pattern(1.2f,.624f,.17f);
                Block(up*1.39f,.62f,.62f,.09f,0xffcc83);
                Block(up*1.61f,.61f,.61f,.22f,0x763329);
                Block(up*1.76f,.57f,.57f,.42f,0xc06539,12,0,1.48f);
                Block(up*2.08f,.89f,.89f,.15f,0xf5b258);
            }
            if(!torch)
            {
                float y=tower?4.64f:beacon?2.2f:0;
                Block(up*(y-.06f),.69f,.69f,.145f,0x42262a);
                if(!beacon) Ring(10,.61f,-.08f,.32f,.223f,.178f);
                for(int i=0;i<18;i++)
                    Block(up*(y+.067f)+Rad(i*2.4f)*(.16f+.32f*R()),.108f,.08f,.1f*R()+.05f,i%3==0?0xde4920:0x51292a,6);
                for(int i=0;i<5;i++)
                {
                    float a=i*72+14;
                    var q=Quaternion.Euler(0,a,0)*Quaternion.Euler(0,0,-24);
                    var p=ground+up*(y+.239f)+Quaternion.Euler(0,a,0)*Vector3.right*.27f;
                    PetGlade.AddBox(v,c,tr,p,new Vector3(.64f,.14f,.17f),q,Tint(0x713321));
                    PetGlade.AddBox(v,c,tr,p+q*Vector3.right*.325f,new Vector3(.018f,.107f,.13f),q,Tint(0xefab63));
                    PetGlade.AddBox(v,c,tr,p-q*Vector3.right*.16f,new Vector3(.33f,.158f,.18f),q,Tint(0x341f24));
                }
            }
            if(!clay) clay=PetCozy.NewMaterial("Hearth");
            PetGlade.MeshObject(root,"Hearth",v,c,tr,clay);
        }
        static Mesh Plume()
        {
            if(plume) return plume;
            var v=new List<Vector3>();
            var uv=new List<Vector2>();
            var tr=new List<int>();
            for(int i=0;i<18;i++)
            {
                bool spark=i>=7;
                int n=spark?4:9;
                int bands=spark?2:6;
                float a=i*2.4f;
                var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                int start=v.Count;
                for(int j=0;j<=bands;j++)
                {
                    float t=(float)j/bands;
                    float r=spark?.044f*Mathf.Sin(t*Mathf.PI):
                        (i==0?.46f:.255f)*Mathf.Pow(1-t,.7f)*(.67f+.67f*Mathf.Sin(t*Mathf.PI));
                    float h=spark?t*.14f:(i==0?1.72f:1.04f+.28f*Mathf.Cos(a))*t;
                    var p=dir*(i==0?0:spark?.44f:.33f+t*t*.18f)+Vector3.up*h;
                    for(int k=0;k<n;k++)
                    {
                        float b=k*2*Mathf.PI/n;
                        int m=v.Count,l=start+j*n+(k+1)%n;
                        v.Add(p+r*new Vector3(Mathf.Cos(b),0,Mathf.Sin(b)));
                        uv.Add(new Vector2(t,i));
                        if(j==bands) continue;
                        tr.Add(m);tr.Add(m+n);tr.Add(l);
                        tr.Add(l);tr.Add(m+n);tr.Add(l+n);
                    }
                }
            }
            plume=new Mesh{name="Fire tongues"};
            plume.SetVertices(v);plume.SetUVs(0,uv);plume.SetTriangles(tr,0);
            plume.bounds=new Bounds(Vector3.up*1.4f,Vector3.one*5);
            return plume;
        }

        static Material coreMat;
        static Transform MakeFlame(Transform root, Vector3 at, float s, float range, float intensity, PetFireSpot sp)
        {
            if(!livingFire) livingFire=new Material(Resources.Load<Shader>("Cozy/LivingFire"));
            var f=new GameObject("Flame").transform;
            f.SetParent(root,false);
            f.position=at-Vector3.up*s*.38f;
            f.localScale=Vector3.one*s;
            f.gameObject.AddComponent<MeshFilter>().sharedMesh=Plume();
            var renderer=f.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=livingFire;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var lg = new GameObject("FireLight").AddComponent<Light>();
            lg.transform.SetParent(root, false);
            lg.transform.position = at + Vector3.up * 0.3f;
            lg.type = LightType.Point; lg.color = new Color(1f, 0.6f, 0.3f); lg.shadows = LightShadows.None;
            lg.range = range; lg.intensity = intensity;
            sp.Flame = f; sp.Light = lg; sp.FlameScale = s; sp.BaseRange = range; sp.BaseIntensity = intensity;
            return f;
        }

        /// <summary>點火時吐出去的小火球（發光的球＋一盞小光，光不照在陶土球身上）。</summary>
        public static Transform FireBall(Transform root, out Light light)
        {
            Mats();
            if (coreMat == null) coreMat = PetArt.Glow("FireCore", new Color(1f, 0.78f, 0.3f), 1.8f);
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = "SpitFireBall";
            go.transform.SetParent(root, false);
            var r = go.GetComponent<Renderer>(); r.sharedMaterial = flameMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var core = PetRoom.Part(go.transform, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.6f, coreMat);
            core.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            light = new GameObject("FireBallLight").AddComponent<Light>();
            light.transform.SetParent(go.transform, false);
            light.type = LightType.Point; light.color = new Color(1f, 0.6f, 0.3f); light.range = 2.6f; light.intensity = 1.2f; light.shadows = LightShadows.None;
            PetTrio.NoSelfLights.Add(light);
            go.SetActive(false);
            return go.transform;
        }

        /// <summary>燒著的火堆（石圈＋木柴）。可以吸火。</summary>
        public static PetFireSpot Campfire(Transform root, Vector3 ground)
        {
            Mats();
            var sp = new PetFireSpot { Type = PetFireSpot.Kind.Campfire, Pos = ground, FlameAt = ground + Vector3.up * 0.45f };
            Hearth(root, ground, false);
            MakeFlame(root, sp.FlameAt, .69f, 9f, 2.2f, sp);
            PetArt.SolidCylinder(root, "CampfireCol", ground, 0.55f, 0.4f);
            sp.SetLit(true);
            return sp;
        }

        /// <summary>
        /// 守火窟（02 小副本）的火：外觀在 FireCellar.fbx 裡，這裡只放火焰、光和碰撞。
        /// 熄著的時候是「點火」的對象，點亮以後跟營火一樣可以吸火。
        /// </summary>
        public static PetFireSpot CellarFire(Transform root, Vector3 ground, float flameHeight, float size, bool lit, float colliderRadius)
        {
            Mats();
            var sp = new PetFireSpot { Type = PetFireSpot.Kind.Hearth, Pos = ground, FlameAt = ground + Vector3.up * flameHeight, Reach = 1.7f };
            MakeFlame(root, sp.FlameAt, size, 9f * size / .69f, 2.2f, sp);
            if (colliderRadius > 0f) PetArt.SolidCylinder(root, "CellarFireCol", ground, colliderRadius, 0.45f);
            sp.SetLit(lit);
            return sp;
        }

        public static PetFireSpot Torch(Transform root, Vector3 ground, bool lit, bool roadside=false)
        {
            Mats();
            var sp = new PetFireSpot { Type=PetFireSpot.Kind.Torch, Pos=ground,
                FlameAt=ground+Vector3.up*2.25f, Reach=roadside?1.8f:1.5f };
            Hearth(root, ground, false, torch:true);
            MakeFlame(root, sp.FlameAt, .445f, 7f, 1.7f, sp);
            PetArt.SolidCylinder(root, "TorchCol", ground, roadside?.22f:.14f, 2.2f);
            sp.SetLit(lit);
            return sp;
        }

        /// <summary>烽火石堆（牧人疊的石堆，頂上一個火盆）：遠遠就看得到，光照得很遠；點亮以後可以回來吸火（休息點）。</summary>
        public static PetFireSpot Beacon(Transform root, Vector3 ground, bool lit)
        {
            Mats();
            var sp = new PetFireSpot { Type = PetFireSpot.Kind.Beacon, Pos = ground, FlameAt = ground + Vector3.up * 2.55f };
            Hearth(root, ground, true);
            MakeFlame(root, sp.FlameAt, .87f, 13f, 2.4f, sp);
            PetArt.SolidCylinder(root, "BeaconCol", ground, 1.1f, 2.2f);
            sp.Reach = 2.1f;
            sp.SetLit(lit);
            return sp;
        }

        public static PetFireSpot GreatLamp(Transform root, Vector3 ground, float topY, int cost)
        {
            Mats();
            var sp = new PetFireSpot { Type = PetFireSpot.Kind.GreatLamp, Pos = ground, FlameAt = new Vector3(ground.x, topY + .39f, ground.z), Cost = cost };
            Hearth(root, ground, true, tower:true);
            PetArt.SolidCylinder(root, "VillageBeacon", ground, .78f, 4.7f);
            MakeFlame(root, sp.FlameAt, 1.04f, 16f, 2.8f, sp);
            sp.SetLit(false);
            return sp;
        }
    }
}
