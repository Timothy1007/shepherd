using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 第一個異域：乾河道（使用者 2026-12-12，第一章第 3 段，拿回藍色）。灰盒等級，放在赤土高原（工坊出來那張圖）的乾河道上。
    /// 整條乾河道是「沒有顏色的河」（失序＝灰色）。上游（北邊、聚落旁）切成一條約 21 m 的深溝，一路通到大裂谷高牆下的乾瀑布。
    /// 深溝裡是異域：天暗下來，只有球自己發的光照到的地方是現實。
    /// 1) 光裡的橋（教學）→ 2) 長影族的舊水壩：一顆留在踏板上撐住閘門 → 3) 瀑布下的深潭：光裡才有水和石頭，珠子在中間的石頭上
    /// → 4) 珠子放回瀑布腳下的石堆：顏色回來、瀑布流下來、整條河有水。陶土怕水，河變成過不去的障礙 → 收集漂流木修好斷橋。
    /// 座標：「溝的座標」x 從溝口（南）往瀑布（北），y 是溝底的高度，z 往西（大山那邊）；-z 是東邊（聚落那邊）。
    /// </summary>
    public static class PetRiver
    {
        // ── 溝在地圖上的位置 ──
        public static readonly Vector3 A = new Vector3(9.6f, -2.2f, 0.5f);    // 溝口（南）：溝底的高度 -2.2
        public static readonly Vector3 B = new Vector3(6.4f, -2.2f, 21f);     // 瀑布腳下（北）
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
        public const float HalfW = 2f;            // 溝底半寬
        public const float WestSlope = 1.2f;      // 西邊（靠鏡頭那邊）是斜的岩壁，免得擋住溝底
        public const float RampEnd = 2.5f, BedTopY = 0.95f;   // 溝口：從淺淺的河床走下來
        public const float Chasm1A = 4.5f, Chasm1B = 7.5f;
        public const float DoorX = 11f, DoorHalf = 0.8f;
        public const float PoolA = 14f, PoolB = 17.6f;        // 瀑布下的深潭
        public const float LedgeA = 17.6f, LedgeB = 19.4f, LedgeY = 1.4f;   // 瀑布腳下的高台（水漲起來也淹不到）
        public const float DeepY = -6f;
        public const float WaterY = -0.45f;       // 光照到時潭裡的水面
        public const float FloodY = 1.15f;        // 修好以後整條溝的水面
        public const float RimY = 2.2f;
        public static readonly Vector3 PlateA = new Vector3(9.6f, 0f, 1.1f);
        public static readonly Vector3 PlateB = new Vector3(12.4f, 0f, -1.1f);
        public static readonly Vector3 CairnPos = new Vector3(20.1f, LedgeY, 0.9f);
        public static readonly Vector3 Torch1 = new Vector3(8.4f, 0f, -1.45f), Torch2 = new Vector3(13.2f, 0f, 1.45f);
        public static readonly float[] Checkpoints = { 3f, 8.4f, 13.2f, 19.9f };
        public const float VoidR = 3f;            // 灰色帶子的半寬

        /// <summary>某個溝的座標 x 的溝底高度（不含深坑）。</summary>
        public static float FloorAt(float lx)
        {
            if (lx < RampEnd) return Mathf.Lerp(BedTopY, 0f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, RampEnd, lx)));
            if (lx > LedgeA) return Mathf.Lerp(0f, LedgeY, Mathf.InverseLerp(LedgeA, LedgeB, lx));
            return 0f;
        }
        public static bool InDeep(float lx) => (lx > Chasm1A && lx < Chasm1B) || (lx > PoolA && lx < PoolB);

        /// <summary>給地形用：(x,z) 的高度被溝挖下去以後是多少（不在溝裡就回傳原本的 h）。</summary>
        public static float Carve(float x, float z, float h)
        {
            var l = Lc(new Vector3(x, Origin.y, z));
            if (l.x < -0.5f || l.x > Length + 0.6f) return h;
            float side = l.z > 0f ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(HalfW, HalfW + WestSlope, l.z)) : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(HalfW, HalfW + 0.25f, -l.z));
            float end = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Length, Length + 0.3f, l.x));
            float k = Mathf.Max(side, end);
            if (k >= 1f) return h;
            float lx = Mathf.Max(0f, l.x);
            float floor = Origin.y + (InDeep(lx) && Mathf.Abs(l.z) < HalfW - 0.05f ? DeepY : FloorAt(lx));
            // The solid platform and ramp supply the walking surface here.
            if (PetGame.PaintedPreview && lx >= LedgeA && lx <= Length && Mathf.Abs(l.z)<HalfW)
                floor -= .065f;
            return Mathf.Min(h, Mathf.Lerp(floor, h, k));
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

        /// <summary>只在現實裡存在的東西（要光照到才看得到、才踩得到）。At 是世界座標。</summary>
        public static GameObject FrozenFalls;
        public static readonly GameObject[] PlateSignals = new GameObject[2];
        public sealed class Piece { public GameObject Visual; public Vector3 At; public Collider Col; public float Reach; }
        public static readonly List<Piece> Planks = new List<Piece>();
        public static readonly List<Piece> Stones = new List<Piece>();
        public static readonly List<Piece> Water = new List<Piece>();
        public static Transform Slab, Bead;
        public static Collider SlabCol, FenceExit;
        public static Vector3 BeadPos;   // 溝的座標
        public static GameObject Flood, Falls, ExitStairs, PoolSurface;
        // 修橋
        public static readonly List<GameObject> BridgeParts = new List<GameObject>();
        public static readonly List<Transform> Logs = new List<Transform>();
        public static GameObject BridgeCol;

        static Material realMat, rockMat, waterMat;

        static Material RealmMat(string name, float realm)
        {
            var m = PetCozy.NewMaterial(name);
            if (m == null) return null;
            m.SetFloat("_Realm", realm);
            if (realm == 1f) m.SetFloat("_VoidImmune", 1f);
            return m;
        }

        static Color Hex(int h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);

        /// <summary>在赤土高原的乾河道蓋出異域的東西（地形的溝由 PetRedEarth.Height 挖）。</summary>
        public static void BuildInto(Transform map)
        {
            var root = new GameObject("RiverAnomaly").transform;
            root.SetParent(map, false);
            root.SetPositionAndRotation(Origin, Rot);
            Root = root;
            Planks.Clear(); Stones.Clear(); Water.Clear();
            rockMat = PetCozy.NewMaterial("RiverRock");
            realMat = RealmMat("RiverReal", 1f);

            waterMat = RealmMat("RiverWater", 1f);

            BuildWalls(root);
            BuildBridge(root);
            BuildSluice(root);
            BuildPool(root);
            BuildEnd(root);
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
        static void BuildWalls(Transform root)
        {
            float len = Length - 1f;
            LSolid(root, "FenceW", new Vector3(1f + len / 2f, 1.4f, HalfW + WestSlope + 0.15f), new Vector3(len, 5.2f, 0.3f));
            float ex = 14.6f;
            LSolid(root, "FenceE", new Vector3((1f + ex) / 2f, 1.4f, -HalfW - 0.35f), new Vector3(ex - 1f, 5.2f, 0.3f));
            FenceExit = LSolid(root, "FenceE2", new Vector3((ex + Length) / 2f, 1.4f, -HalfW - 0.35f), new Vector3(Length - ex, 5.2f, 0.3f)).GetComponent<Collider>();
            LSolid(root, "Abyss", new Vector3(Length / 2f, DeepY - 0.5f, 0f), new Vector3(Length, 1f, HalfW * 2f + 2f));
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            foreach (var (a, b) in new[] { (Chasm1A, Chasm1B), (PoolA, PoolB) })
                PetGlade.AddBox(v, c, tr, new Vector3((a + b) / 2f, DeepY + 0.05f, 0f), new Vector3(b - a, 0.1f, HalfW * 2f), Quaternion.identity, Hex(0x2E1E1A));
            // 乾瀑布：高牆上一道乾掉的水痕（灰白色的石頭）
            for (int i = 0; i < (PetGame.PaintedPreview ? 0 : 9); i++)
                PetGlade.AddBox(v, c, tr, new Vector3(Length + 0.05f, LedgeY + 0.6f + i * 0.85f, 0.3f * Mathf.Sin(i * 1.7f)), new Vector3(0.25f, 0.9f, 1.4f - 0.05f * i), Quaternion.Euler(0f, 0f, 4f * Mathf.Sin(i)), i % 2 == 0 ? Hex(0xB8B0A6) : Hex(0xA49C92));
            PetGlade.MeshObject(root, "TrenchDeco", v, c, tr, rockMat);
        }

        // ───────── 1) 光裡的橋：只存在現實的木板 ─────────
        static void BuildBridge(Transform root)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            var wood = Hex(0x8A5A36); var wood2 = Hex(0x75482A);
            int k = 0;
            for (float x = Chasm1A - 0.35f; x <= Chasm1B + 0.35f; x += 0.55f, k++)
            {
                var at = new Vector3(x, -0.06f, 0f);
                PetGlade.AddBox(v, c, tr, at, new Vector3(0.46f, 0.12f, 2.3f), Quaternion.Euler(0f, (k % 3 - 1) * 2f, 0f), k % 2 == 0 ? wood : wood2);
                var col = LSolid(root, "Plank", at + Vector3.down * 0.1f, new Vector3(0.56f, 0.3f, 2.3f)).GetComponent<Collider>();
                var plank = PetGlade.MeshObject(root, "LitPlank", v, c, tr, rockMat);
                v.Clear(); c.Clear(); tr.Clear();
                Planks.Add(new Piece { Visual = plank, At = W(at), Col = col });
            }
            foreach (int s in new[] { -1, 1 })
                PetGlade.AddBox(v, c, tr, new Vector3((Chasm1A + Chasm1B) / 2f, 0.55f, s * 1.1f), new Vector3(Chasm1B - Chasm1A + 0.8f, 0.05f, 0.05f), Quaternion.identity, Hex(0xC9A35A));
            PetGlade.MeshObject(root, "RealBridge", v, c, tr, realMat);
            // 斷掉的橋樁（兩端，異域裡也看得到）：告訴玩家「這裡原本有橋」
            var w = new List<Vector3>(); var wc = new List<Color>(); var wt = new List<int>();
            foreach (float x in new[] { Chasm1A - 0.45f, Chasm1B + 0.45f })
                foreach (int s in new[] { -1, 1 })
                    PetGlade.AddBox(w, wc, wt, new Vector3(x, 0.45f, s * 1.15f), new Vector3(0.16f, 0.9f, 0.16f), Quaternion.identity, wood2);
            PetGlade.MeshObject(root, "BridgePosts", w, wc, wt, rockMat);
        }

        // ───────── 2) 長影族的舊水壩：踏板只在光裡存在；踏著的時候閘門才會降下去 ─────────
        static void BuildSluice(Transform root)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            var stone = Hex(0x8E8378); var stone2 = Hex(0x7A7068);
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
            foreach (var p in new[] { PlateA, PlateB })
            {
                var pv = new List<Vector3>(); var pc = new List<Color>(); var pt = new List<int>();
                for (int i = 0; i < 2; i++) PetGlade.AddBox(pv, pc, pt, p + Vector3.up * 0.04f, new Vector3(1.2f, 0.08f, 1.2f), Quaternion.Euler(0f, i * 45f, 0f), Hex(0x6FA8C8));
                PetGlade.AddBox(pv, pc, pt, p + Vector3.up * 0.09f, new Vector3(0.55f, 0.03f, 0.55f), Quaternion.Euler(0f, 22f, 0f), Hex(0xE8E0C8));
                PetGlade.MeshObject(root, "Plate", pv, pc, pt, rockMat);
                pv.Clear(); pc.Clear(); pt.Clear();
                for (int i = 0; i < 8; i++)
                {
                    var rot = Quaternion.Euler(0, 45*i, 0);
                    PetGlade.AddBox(pv, pc, pt, p + Vector3.up*.115f + rot*Vector3.forward*.49f,
                        new Vector3(.34f,.035f,.085f), rot, Hex(0xFFB142));
                }
                var signal = PetGlade.MeshObject(root, "LitPlate", pv, pc, pt, rockMat);
                PlateSignals[p == PlateA ? 0 : 1] = signal;
                signal.SetActive(false);
            }
        }

        // ───────── 3) 瀑布下的深潭：光照到的地方有水、有石頭 ─────────
        static void BuildPool(Transform root)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            int nx = 3, nz = 3; float tx = (PoolB - PoolA) / nx, tz = HalfW * 2f / nz;
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    var at = new Vector3(PoolA + (i + 0.5f) * tx, WaterY, -HalfW + (j + 0.5f) * tz);
                    PetGlade.AddBox(v, c, tr, at + Vector3.down * 0.05f, new Vector3(tx, 0.1f, tz), Quaternion.identity, (i + j) % 2 == 0 ? Hex(0x4C8FC4) : Hex(0x5A9ACB));
                    var col = LSolid(root, "Water", at + Vector3.down * 0.3f, new Vector3(tx, 0.5f, tz)).GetComponent<Collider>();
                    Water.Add(new Piece { At = W(at), Col = col });
                }
            PoolSurface = PetGlade.MeshObject(root, "RealWater", v, c, tr, waterMat);
            // 石頭路：彎彎的五顆，中間那顆比較大（珠子在上面）
            var sv = new List<Vector3>(); var sc = new List<Color>(); var st = new List<int>();
            int n = 5;
            for (int i = 0; i < n; i++)
            {
                float x = PoolA + 0.2f + i * (PoolB - PoolA - 0.4f) / (n - 1);
                float z = i == 2 ? 0f : (i % 2 == 0 ? 1f : -1f) * 0.35f;
                float r = i == 2 ? 0.8f : 0.6f;
                var top = new Vector3(x, 0f, z);
                for (int k = 0; k < 2; k++)
                    PetGlade.AddBox(sv, sc, st, top + Vector3.down * 0.45f, new Vector3(r * 1.7f, 0.9f, r * 1.7f), Quaternion.Euler(0f, k * 45f + i * 17f, 0f), i % 2 == 0 ? Hex(0x9A8F84) : Hex(0x8A7F74));
                var col = LSolid(root, "Stone", top + Vector3.down * 0.6f, new Vector3(r * 1.55f, 1.2f, r * 1.55f), 45f + i * 17f).GetComponent<Collider>();
                var stone = PetGlade.MeshObject(root, "LitStone", sv, sc, st, rockMat);
                sv.Clear(); sc.Clear(); st.Clear();
                Stones.Add(new Piece { Visual = stone, At = W(top), Col = col, Reach = r });
                if (i == 2) BeadPos = top;
            }

        }

        // ───────── 4) 珠子、瀑布腳下的石堆；修好以後的水、瀑布、出口的石階 ─────────
        static void BuildEnd(Transform root)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            float rl = LedgeB - LedgeA, ang = Mathf.Atan2(LedgeY, rl) * Mathf.Rad2Deg, rlen = Mathf.Sqrt(rl * rl + LedgeY * LedgeY);
            // 高台＋斜坡（從深潭爬上來）
            PetGlade.AddBox(v, c, tr, new Vector3((LedgeB + Length) / 2f, LedgeY / 2f, 0f), new Vector3(Length - LedgeB + 0.2f, LedgeY, HalfW * 2f), Quaternion.identity, Hex(0x9C8878));
            LSolid(root, "Ledge", new Vector3((LedgeB + Length) / 2f, LedgeY / 2f, 0f), new Vector3(Length - LedgeB + 0.2f, LedgeY, HalfW * 2f));
            var rampC = new Vector3((LedgeA + LedgeB) / 2f, LedgeY / 2f - 0.1f, 0f);
            PetGlade.AddBox(v, c, tr, rampC, new Vector3(rlen, 0.2f, HalfW * 2f), Quaternion.Euler(0f, 0f, ang), Hex(0x9C8878));
            var ramp = LSolid(root, "LedgeRamp", rampC, new Vector3(rlen, 0.2f, HalfW * 2f));
            ramp.transform.localRotation = Quaternion.Euler(0f, 0f, ang);
            // 石堆
            for (int i = 0; i < 7; i++)
            {
                float a = i * 1.1f; float h = i < 5 ? 0.18f : 0.48f + (i - 5) * 0.25f;
                var p = CairnPos + new Vector3(Mathf.Cos(a) * (i < 5 ? 0.42f : 0.1f), h, Mathf.Sin(a) * (i < 5 ? 0.42f : 0.1f));
                PetGlade.AddBox(v, c, tr, p, new Vector3(0.4f, 0.28f, 0.34f) * (i < 5 ? 1f : 0.8f), Quaternion.Euler(0f, i * 40f, 0f), Hex(0x8C8076));
            }
            PetGlade.MeshObject(root, "Cairn", v, c, tr, rockMat);
            LCyl(root, "CairnCol", CairnPos, 0.55f, 0.8f);
            // 珠子（只存在現實）
            var bv = new List<Vector3>(); var bcl = new List<Color>(); var bt = new List<int>();
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * Mathf.PI * 2f;
                var p = new Vector3(Mathf.Cos(a) * 0.2f, 0f, Mathf.Sin(a) * 0.15f);
                PetGlade.AddBox(bv, bcl, bt, p, Vector3.one * 0.1f, Quaternion.Euler(45f, a * Mathf.Rad2Deg, 30f), i % 3 == 0 ? Hex(0xF2E8D0) : Hex(0x2F6FD0));
            }
            var bead = PetGlade.MeshObject(root, "Bead", bv, bcl, bt, realMat);
            bead.transform.localPosition = BeadPos + Vector3.up * 0.12f;
            Bead = bead.transform;

            // ── 修好以後才出現 ──
            var plain = PetCozy.NewMaterial("RiverFlood");
            var fv = new List<Vector3>(); var fc = new List<Color>(); var ft = new List<int>();
            PetGlade.AddBox(fv, fc, ft, new Vector3((0.2f + LedgeB) / 2f, -0.05f, 0f), new Vector3(LedgeB - 0.2f, 0.1f, HalfW * 2f + 0.3f), Quaternion.identity, Hex(0x4A8CC2));
            Flood = PetGlade.MeshObject(root, "Flood", fv, fc, ft, plain);
            Flood.transform.localPosition = new Vector3(0f, DeepY, 0f);   // 從潭底慢慢漲上來
            Flood.SetActive(false);
            var wv = new List<Vector3>(); var wc = new List<Color>(); var wt = new List<int>();
            for (int i = 0; i < 6; i++)
                PetGlade.AddBox(wv, wc, wt, new Vector3(Length - 0.15f, LedgeY + 0.5f + i * 1.2f, 0.25f * Mathf.Sin(i * 1.3f)), new Vector3(0.2f, 1.3f, 1.3f), Quaternion.identity, i % 2 == 0 ? Hex(0x8CC4EC) : Hex(0x6EAEE0));
            PetGlade.AddBox(wv, wc, wt, new Vector3(Length - 1.2f, LedgeY + 0.03f, 0.2f), new Vector3(1.6f, 0.04f, 1.8f), Quaternion.identity, Hex(0xDCEFFA));   // 瀑布打下來的白水花
            Falls = PetGlade.MeshObject(root, "Falls", wv, wc, wt, plain);
            Falls.SetActive(false);
            // Suspended ribbons of water taper into separated droplets.
            wv.Clear(); wc.Clear(); wt.Clear();
            for (int i = -5; i <= 5; i++)
            {
                float wave = Mathf.Sin(i*4.3f);
                float h = 2.5f + wave*.55f;
                var basePoint = new Vector3(Length-.24f-.13f*wave, LedgeY+3.65f-h, i*.17f);
                PetGlade.AddBox(wv,wc,wt,basePoint+Vector3.up*h*.5f,new Vector3(.15f,h,.165f),
                    Quaternion.Euler(0, 12*i, 0), Hex(i%2==0 ? 0xA6AFBF : 0xD8D8DA));
                for (int j=1; j<=3; j++)
                    PetGlade.AddBox(wv,wc,wt,basePoint-Vector3.up*(.18f*j)-Vector3.right*(.04f*j*j),
                        new Vector3(.07f,.14f,.07f),Quaternion.Euler(12,45,-10*j),Hex(0xDFE3EA));
            }
            FrozenFalls = PetGlade.MeshObject(root, "SuspendedWater", wv,wc,wt,rockMat);
            // 出口的石階：沿著東邊岩壁一路往上（水漲起來才露出來）
            var xv = new List<Vector3>(); var xc = new List<Color>(); var xt = new List<int>();
            ExitStairs = new GameObject("ExitStairs");
            ExitStairs.transform.SetParent(root, false);
            int steps = 7; float x0 = LedgeB + 0.3f, x1 = 14.8f, y0 = LedgeY, y1 = RimY + 0.1f;
            for (int i = 0; i < steps; i++)
            {
                float t0 = i / (float)steps, t1 = (i + 1) / (float)steps;
                float xa = Mathf.Lerp(x0, x1, t0), xb = Mathf.Lerp(x0, x1, t1), y = Mathf.Lerp(y0, y1, t1);
                var cen = new Vector3((xa + xb) / 2f, (y - 1.2f) / 2f, -1.675f);
                var size = new Vector3(Mathf.Abs(xb - xa) + (PetGame.PaintedPreview ? 0f : 0.05f), y + 1.2f, 1.35f);
                PetGlade.AddBox(xv, xc, xt, cen, size, Quaternion.identity, i % 2 == 0 ? Hex(0xA0948A) : Hex(0x928678));
                var col = new GameObject("Step"); col.transform.SetParent(ExitStairs.transform, false);
                col.transform.localPosition = cen; col.AddComponent<BoxCollider>().size = size;
            }
            PetGlade.MeshObject(ExitStairs.transform, "StairsMesh", xv, xc, xt, rockMat);
            ExitStairs.SetActive(false);
        }

        // ── 乾河道裡的小水坑（使用者 2026-12-13：乾河道也還有一點水）：陶土怕水，要繞過去 ──
        public sealed class Puddle { public Vector3 At; public float R; }
        public static readonly List<Puddle> Puddles = new List<Puddle>();
        public static GameObject PuddleRoot;
        // 溝裡（溝的座標 x, z, 半徑）、下游的河床（世界座標 x, z, 半徑）
        static readonly Vector3[] TrenchPuddles = { new Vector3(3.4f, -1.15f, 0.5f) };
        static readonly Vector3[] BedPuddles = { new Vector3(10.75f, -1.3f, 0.5f), new Vector3(9.7f, -5.6f, 0.65f), new Vector3(10.7f, -10.4f, 0.7f), new Vector3(11.2f, -14.8f, 0.55f) };
        // 不會害人的濕泥（只是看起來）
        static readonly Vector3[] TrenchStains = { new Vector3(1.7f, 1.0f, 0.55f), new Vector3(9.0f, -0.6f, 0.5f), new Vector3(12.9f, -1.3f, 0.45f) };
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
