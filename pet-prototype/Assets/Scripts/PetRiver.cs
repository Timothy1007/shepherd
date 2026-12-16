using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    // Local x heads upstream. Positive z is the west bank.
    public static partial class PetRiver
    {
        // ── 溝在地圖上的位置 ──
        public static readonly Vector3 A = new Vector3(9.6f, -2.2f, 0.5f);    // 溝口（南）：溝底的高度 -2.2
        public const float Extension=24f;
        public static readonly Vector3 B = A + new Vector3(-3.2f,0,20.5f).normalized * (new Vector2(3.2f,20.5f).magnitude+Extension);     // 瀑布腳下（北）
        public static readonly Vector3 Origin = A;
        public static readonly float Length = Vector2.Distance(new Vector2(A.x, A.z), new Vector2(B.x, B.z));
        static readonly Quaternion Rot = Quaternion.LookRotation(Vector3.Cross((B - A).normalized, Vector3.up), Vector3.up);
        public static float Yaw => Rot.eulerAngles.y;
        /// <summary>溝的座標 → 世界座標。</summary>
        public static Vector3 W(Vector3 local) => Origin + Rot * local;
        public static Vector3 W(float x, float y, float z) => W(new Vector3(x, y, z));
        /// <summary>世界座標 → 溝的座標。</summary>
        public static Vector3 Lc(Vector3 world) => Quaternion.Inverse(Rot) * (world - Origin);

        // ── 溝的形狀（溝的座標）──
        public const float HalfW = 2.85f;            // 溝底半寬
        public const float WestSlope = 1.2f;      // 西邊（靠鏡頭那邊）是斜的岩壁，免得擋住溝底
        public const float RampEnd = 2.5f, BedTopY = 0.95f;   // 溝口：從淺淺的河床走下來
        public const float Chasm1A = 4.15f, Chasm1B = 7.85f;
        public const float DoorX = 11f, DoorHalf = 0.8f;
        public const float PoolA = 14f+Extension;
        public const float DeepY = -6f;
        public const float WaterY = -0.45f;       // 深潭水面
        public const float FloodY = 1.15f;        // 修好以後整條溝的水面
        public const float RimY = 2.2f;
        public static readonly Vector3 PlateA = new Vector3(8.96f, 0f, 1.58f);
        public static readonly Vector3 PlateB = new Vector3(13.04f, 0f, -1.58f);
        public const float VoidR = 3f;            // 灰色帶子的半寬

        /// <summary>某個溝的座標 x 的溝底高度（不含深坑）。</summary>
        public static float FloorAt(float lx)
        {
            if (lx < RampEnd) return Mathf.Lerp(BedTopY, 0f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, RampEnd, lx)));
            return 0f;
        }
        public static bool InDeep(float lx) => (lx > Chasm1A && lx < Chasm1B) || lx > PoolA;

        static float Ease(float a,float b,float v)=>Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(a,b,v));
        public static float FordLine(float x)=>1.42f*Mathf.Sin((x-16)*.55f)*Ease(16,19,x)*Ease(36,33,x);
        public static float SpringLine(float x)=>.97f*Mathf.Sin((x-Length)*.41f)*Ease(Length,Length+4,x);
        public static float SpringLevel(float x)=>7.64f+.042f*(x-Length);
        public static float Basin(float x)=>Ease(Chasm1A-.24f,Chasm1A+.34f,x)*Ease(Chasm1B+.24f,Chasm1B-.34f,x)
            +Ease(PoolA-.23f,PoolA+.36f,x);
        public static float Ford(float x)=>Ease(15.5f,17.4f,x)*Ease(36.4f,34.6f,x);

        // One continuous height field drives both collision and the painted terrain.
        public static float Carve(float x,float z,float h)
        {
            var l=Lc(new Vector3(x,Origin.y,z));
            float u=l.x,v=l.z;
            if(u<-.55f || Mathf.Abs(v)>13) return h;
            float grain=Mathf.PerlinNoise(x*.32f+37,z*.28f+31)-.5f;
            if(u>Length)
            {
                float d=Mathf.Abs(v-SpringLine(u));
                float shelf=SpringLevel(u)-.32f+Ease(1.02f,2.36f,d)*(.98f+grain*.7f);
                return Mathf.Lerp(h,Origin.y+shelf,Ease(8,3,d));
            }
            float bank=HalfW+grain*.48f;
            float dist=Mathf.Abs(v);
            float path=Ease(14,19,u)*Ease(8,5,dist);
            float rim=v<0 ? 2.48f+.32f*Ease(18,40,u)+.18f*grain : 5.4f+grain*1.7f;
            float outer=Mathf.Lerp(h,Origin.y+rim,path);
            float floor=FloorAt(u)-1.38f*Basin(u);
            float across=Mathf.Abs(v-FordLine(u));
            floor+=Ford(u)*(.095f*grain-.95f*Ease(.56f,1.12f,across));
            float blend=Ease(bank-.17f,bank+(v<0?1.36f:2.35f),dist);
            float valley=Mathf.Lerp(Origin.y+floor,outer,blend);
            valley=Mathf.Lerp(valley,Origin.y+SpringLevel(u)-.32f,Ease(Length-.1f,Length+.38f,u)*Ease(6,3,dist));
            return Mathf.Lerp(h,valley,Ease(-.55f,.22f,u));
        }

        /// <summary>在溝裡（兩邊岩壁之間）。</summary>
        public static bool InTrench(Vector3 world, float pad = 0f)
        {
            var l = Lc(world);
            return l.x > -pad && l.x < Length + pad && l.z < HalfW + pad && l.z > -HalfW - pad;
        }
        /// <summary>溝和兩邊的岩壁（不要在這裡種東西）。</summary>
        public static bool NearTrench(Vector3 world, float pad)
        {
            var l = Lc(world);
            return l.x > -1f - pad && l.x < Length + 1f + pad && l.z < HalfW + WestSlope + pad && l.z > -HalfW - 0.3f - pad;
        }

        public static Transform Root;

        public static Transform Slab;
        public static Collider SlabCol;
        public static readonly List<GameObject> BridgeParts = new List<GameObject>();
        public static readonly List<Transform> Logs = new List<Transform>();
        public static GameObject BridgeCol;

        static Material rockMat;
        static Color Hex(int h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);

        /// <summary>在赤土高原的乾河道蓋出異域的東西（地形的溝由 PetRedEarth.Height 挖）。</summary>
        public static void BuildInto(Transform map)
        {
            var root = new GameObject("RiverAnomaly").transform;
            root.SetParent(map, false);
            root.SetPositionAndRotation(Origin, Rot);
            Root = root;
            rockMat = PetCozy.NewMaterial("RiverRock");

            BuildSluice(root);
            BuildClimb(root);
            Physics.SyncTransforms();
        }

        /// <summary>碰撞方塊（溝的座標）。</summary>
        static GameObject LSolid(Transform root, string name, Vector3 c, Vector3 size, float yaw = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.localPosition = c; go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.AddComponent<BoxCollider>().size = size;
            return go;
        }
        static void LCyl(Transform root, string name, Vector3 basePos, float r, float h)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.localPosition = basePos + Vector3.up * h / 2f;
            var c = go.AddComponent<CapsuleCollider>(); c.radius = r; c.height = h;
        }

        // ───────── 兩邊看不見的矮牆（不能從岸上直接跳下來跳過謎題）、深坑的底、乾瀑布 ─────────
        static void BuildSluice(Transform root)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            var stone = Hex(0x965538); var stone2 = Hex(0x763D2F);
            float side = HalfW + 0.4f - DoorHalf, h = RimY + 0.8f;
            foreach (int s in new[] { -1, 1 })
            {
                var cen = new Vector3(DoorX, h / 2f, s * (DoorHalf + side / 2f));
                PetGlade.AddBox(v, c, tr, cen, new Vector3(1.0f, h, side), Quaternion.identity, stone);
                LSolid(root, "DamWall", cen, new Vector3(1.0f, h, side));
            }
            PetGlade.AddBox(v, c, tr, new Vector3(DoorX, h + 0.15f, 0f), new Vector3(1.2f, 0.3f, HalfW * 2f + 0.8f), Quaternion.identity, stone2);   // 上面的橫樑
            PetGlade.MeshObject(root, "Dam", v, c, tr, rockMat);
            LSolid(root, "DamTop", new Vector3(DoorX, h + 1.2f, 0f), new Vector3(1.2f, 2f, HalfW * 2f + 0.8f));
            // 閘門（會上下動）
            var sv = new List<Vector3>(); var sc = new List<Color>(); var st = new List<int>();
            PetGlade.AddBox(sv, sc, st, Vector3.zero, new Vector3(0.45f, 2.6f, DoorHalf * 2f), Quaternion.identity, Hex(0x6E5A48));
            for (int i = 0; i < 3; i++) PetGlade.AddBox(sv, sc, st, new Vector3(-0.24f, -0.9f + i * 0.9f, 0f), new Vector3(0.06f, 0.12f, DoorHalf * 2f), Quaternion.identity, Hex(0x4E3E32));
            var slab = PetGlade.MeshObject(root, "DamGate", sv, sc, st, rockMat);
            slab.transform.localPosition = new Vector3(DoorX, 1.3f, 0f);
            var bc = slab.AddComponent<BoxCollider>(); bc.size = new Vector3(0.55f, 2.6f, DoorHalf * 2f);
            Slab = slab.transform; SlabCol = bc;
            BuildWorks(root);
        }

        // ───────── 3) 瀑布下的深潭：水面常在，受光的踏石可通行 ─────────
        public sealed class Puddle { public Vector3 At; public float R; }
        public static readonly List<Puddle> Puddles = new List<Puddle>();
        public static GameObject PuddleRoot;
        // 溝裡（溝的座標 x, z, 半徑）、下游的河床（世界座標 x, z, 半徑）
        static readonly Vector3[] TrenchPuddles = { new Vector3(3.4f, -1.15f, 0.5f) };
        static readonly Vector3[] BedPuddles = { new Vector3(10.75f, -1.3f, 0.5f), new Vector3(9.7f, -5.6f, 0.65f), new Vector3(10.7f, -10.4f, 0.7f), new Vector3(11.2f, -14.8f, 0.55f) };
        // 不會害人的濕泥（只是看起來）
        static readonly Vector3[] TrenchStains = { new Vector3(1.7f, 1.0f, 0.55f), new Vector3(9.0f, -0.6f, 0.5f), new Vector3(12.1f, .83f, 0.28f) };
        static readonly Vector3[] BedStains = { new Vector3(9.6f, -3.6f, 0.6f), new Vector3(10.0f, -8.0f, 0.5f), new Vector3(11.6f, -12.6f, 0.6f) };

        public static void BuildPuddles(Transform map)
        {
            Puddles.Clear();
            var root = new GameObject("Puddles").transform;
            root.SetParent(map, false);
            PuddleRoot = root.gameObject;
            // These dry-bed details disappear when the river refills.
            var water = PetRoom.Mat("PuddleWater", new Color(.46f, .46f, .46f));
            var mud = PetRoom.Mat("PuddleMud", new Color(.25f, .25f, .25f));
            Vector3 TW(Vector3 l) => W(new Vector3(l.x, FloorAt(l.x), l.y));
            Vector3 BW(Vector3 q) => PetRedEarth.OnGround(new Vector3(q.x, 0f, q.y));
            void Make(Vector3 at, float r, bool wet, int seed)
            {
                var rng = new System.Random(seed);
                float yaw = (float)rng.NextDouble() * 180f;
                // 濕掉的深色泥（比水大一圈，形狀不圓）
                for (int i = 0; i < 3; i++)
                {
                    var o = Quaternion.Euler(0f, yaw + i * 120f, 0f) * Vector3.forward * r * 0.35f;
                    PetRoom.Part(root, PrimitiveType.Cylinder, at + o + Vector3.up * 0.015f, new Vector3(r * (wet ? 1.7f : 1.5f), 0.012f, r * (wet ? 1.3f : 1.1f)), mud, new Vector3(0f, yaw + i * 60f, 0f));
                }
                if (!wet) return;
                PetRoom.Part(root, PrimitiveType.Cylinder, at + Vector3.up * 0.04f, new Vector3(r * 2f, 0.01f, r * 1.7f), water, new Vector3(0f, yaw, 0f));
                Puddles.Add(new Puddle { At = at + Vector3.up * 0.04f, R = r });
            }
            int s = 1;
            foreach (var p in TrenchPuddles) Make(TW(new Vector3(p.x, p.y, 0f)), p.z, true, s++);
            foreach (var p in BedPuddles) Make(BW(p), p.z, true, s++);
            foreach (var p in TrenchStains) Make(TW(new Vector3(p.x, p.y, 0f)), p.z, false, s++);
            foreach (var p in BedStains) Make(BW(p), p.z, false, s++);
        }

        /// <summary>踩進小水坑（河水回來以前）。</summary>
        public static bool InPuddle(Vector3 p)
        {
            foreach (var q in Puddles)
                if (PetPhys.FlatDist(p, q.At) < q.R * 0.85f && Mathf.Abs(p.y - q.At.y) < 0.5f) return true;
            return false;
        }

        /// <summary>修橋：新的橋分四段（每送來一根漂流木就多一段），還有散在東岸的漂流木。</summary>
        public static void BuildBridgeRepair(Transform map, Vector3 a, Vector3 b, Vector3[] logAt)
        {
            BridgeParts.Clear(); Logs.Clear();
            var mat = PetCozy.NewMaterial("RiverBridge");
            var dir = b - a; dir.y = 0f; float len = dir.magnitude; dir /= len;
            var side = Vector3.Cross(Vector3.up, dir);
            float deck = Mathf.Max(PetRedEarth.Height(a), PetRedEarth.Height(b)) + 0.14f;
            for (int k = 0; k < 4; k++)
            {
                var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
                float t0 = 1f - (k + 1) / 4f, t1 = 1f - k / 4f;   // 從東邊（聚落那邊）往西邊蓋過去
                for (float t = t0; t < t1 - 0.001f; t += 0.04f)
                {
                    var p = Vector3.Lerp(a, b, t + 0.02f);
                    PetGlade.AddBox(v, c, tr, new Vector3(p.x, deck, p.z), new Vector3(1.7f, 0.08f, 0.3f), Quaternion.LookRotation(dir), (Mathf.RoundToInt(t * 50) % 2 == 0) ? Hex(0x9A6A42) : Hex(0x8A5A36));
                }
                foreach (float sd in new[] { -0.85f, 0.85f })
                {
                    var p = Vector3.Lerp(a, b, (t0 + t1) / 2f) + side * sd;
                    PetGlade.AddBox(v, c, tr, new Vector3(p.x, deck + 0.5f, p.z), new Vector3(0.06f, 0.06f, len / 4f), Quaternion.LookRotation(dir), Hex(0xC9A35A));
                    var q = Vector3.Lerp(a, b, t0) + side * sd;
                    float gy = PetRedEarth.Height(q) - 0.3f;
                    PetGlade.AddBox(v, c, tr, new Vector3(q.x, (deck + 0.55f + gy) / 2f, q.z), new Vector3(0.12f, deck + 0.55f - gy, 0.12f), Quaternion.identity, Hex(0x6A4A32));
                }
                var go = PetGlade.MeshObject(map, "RepairedBridge" + k, v, c, tr, mat);
                go.SetActive(false);
                BridgeParts.Add(go);
            }
            var mid = (a + b) / 2f; mid.y = deck - 0.06f;
            BridgeCol = new GameObject("RepairedBridgeCol");
            BridgeCol.transform.SetParent(map, false);
            BridgeCol.transform.SetPositionAndRotation(mid, Quaternion.LookRotation(dir));
            BridgeCol.AddComponent<BoxCollider>().size = new Vector3(1.7f, 0.2f, len + 0.6f);
            foreach (float sd in new[] { -0.92f, 0.92f })
            {
                var rail = new GameObject("RepairedRail"); rail.transform.SetParent(BridgeCol.transform, false);
                rail.transform.localPosition = new Vector3(sd, 0.5f, 0f);
                rail.AddComponent<BoxCollider>().size = new Vector3(0.1f, 1f, len - 0.4f);
            }
            BridgeCol.SetActive(false);
            // 漂流木（河水回來以後才被沖上岸）
            foreach (var p in logAt)
            {
                var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
                PetGlade.AddBox(v, c, tr, Vector3.zero, new Vector3(0.95f, 0.18f, 0.2f), Quaternion.Euler(0f, 0f, 3f), Hex(0x8C6A4A));
                PetGlade.AddBox(v, c, tr, new Vector3(0.3f, 0.08f, 0.12f), new Vector3(0.35f, 0.05f, 0.05f), Quaternion.Euler(0f, 35f, 20f), Hex(0x6E5038));
                var log = PetGlade.MeshObject(map, "Driftwood", v, c, tr, mat);
                log.transform.SetPositionAndRotation(PetRedEarth.OnGround(p, 0.1f), Quaternion.Euler(0f, p.x * 37f, 0f));
                log.SetActive(false);
                Logs.Add(log.transform);
            }
        }
    }
}
