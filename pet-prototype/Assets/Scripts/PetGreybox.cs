using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 赤土高原「整區灰盒」（使用者 2026-12-12：照俯視區域圖 v1 拉灰盒）。
    /// 只有地形高低、顏色分區、吊橋、方塊標記，用來實際走一遍，看大小、距離、視線。美術之後再做。
    /// 座標：區域圖上 1 像素＝0.5 m，圖的 (340,270) 是世界原點；北方＝+Z。整區約 320 m × 250 m。
    /// </summary>
    public static class PetGreybox
    {
        public const float Px = 0.5f;
        public const float HalfX = 160f, HalfZ = 125f;
        public const float HighH = 14f, MesaH = 16f, CanyonFloor = -10f, LakeFloor = -9f;

        public static Vector3 W(float mx, float my) => new Vector3((mx - 340f) * Px, 0f, (270f - my) * Px);
        private static Vector2 W2(float mx, float my) => new Vector2((mx - 340f) * Px, (270f - my) * Px);

        // ── 地形的骨架（全部照區域圖的位置）──
        private static readonly Vector2[] Escarp = { W2(260, 20), W2(220, 90), W2(140, 130), W2(20, 150) };
        private static readonly Vector2 RampA = W2(118, 92), RampB = W2(205, 165);
        private const float RampHalfW = 2.4f;
        private static readonly Vector2[] River = { W2(470, 14), W2(440, 70), W2(400, 110), W2(380, 150), W2(355, 200), W2(335, 240), W2(330, 262), W2(326, 300), W2(330, 340), W2(345, 410), W2(370, 445), W2(400, 462), W2(450, 458), W2(500, 452) };
        private static readonly Vector2[] Canyon = { W2(322, 298), W2(330, 340), W2(345, 410), W2(370, 445), W2(400, 462), W2(450, 458), W2(480, 456) };
        private static readonly Vector2[] DryBed = { W2(266, 236), W2(230, 262), W2(200, 278), W2(160, 286), W2(118, 296), W2(100, 312) };
        private static readonly Vector2[] MuralCanyon = { W2(100, 312), W2(108, 360), W2(112, 420), W2(122, 492) };
        private static readonly Vector2 LakeC = W2(560, 452);
        private const float LakeRX = 36f, LakeRZ = 20f;
        public static readonly Vector3 VillageC = W(300, 232);
        private const float VillageR = 17f;
        private static readonly Vector2 GrassC = W2(522, 272);
        private const float GrassR = 64f;
        private static readonly (Vector2 c, float r)[] Mesas = { (W2(540, 100), 13f), (W2(600, 85), 11f), (W2(620, 150), 12f) };
        public static readonly Vector3 WorkshopC = W(71, 46);
        public static Vector3 StartPos => OnGround(W(84, 78), 0.05f);
        private const float ExitZ = -91f;
        public static readonly Vector3 ExitPos = new Vector3(HalfX - 6f, 0f, ExitZ);
        // 畫出的橋：金色草原 → 第三座平頂山（之後要靠壁畫解鎖；灰盒先直接放著）
        private static readonly Vector2 PaintedA = W2(560, 240);
        private static readonly Vector2 BridgeA = W2(304, 372), BridgeB = W2(374, 388);

        private static Color Hex(int h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);
        private static float Smooth(float a, float b, float v) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, v));

        // ───────── 地形高度 ─────────
        private static float PolyDist(Vector2 p, Vector2[] line, out float t)
        {
            float best = float.MaxValue, total = 0f, acc = 0f, bestAt = 0f;
            for (int i = 0; i + 1 < line.Length; i++) total += Vector2.Distance(line[i], line[i + 1]);
            for (int i = 0; i + 1 < line.Length; i++)
            {
                var a = line[i]; var ab = line[i + 1] - a; float L = ab.magnitude;
                float k = Mathf.Clamp01(Vector2.Dot(p - a, ab) / (L * L));
                float d = Vector2.Distance(p, a + ab * k);
                if (d < best) { best = d; bestAt = acc + k * L; }
                acc += L;
            }
            t = bestAt / total;
            return best;
        }
        private static float PolyDist(Vector2 p, Vector2[] line) => PolyDist(p, line, out _);

        /// <summary>工坊高地：斷崖線的西北邊（正值＝在高地上，單位 m）。</summary>
        private static float HighSide(Vector2 p)
        {
            float d = PolyDist(p, Escarp);
            // 斷崖線由西南往東北畫：線的左手邊（西北）是高地
            float best = float.MaxValue; float side = 1f;
            for (int i = 0; i + 1 < Escarp.Length; i++)
            {
                var a = Escarp[i]; var b = Escarp[i + 1]; var ab = b - a;
                float k = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                float dd = Vector2.Distance(p, a + ab * k);
                if (dd < best) { best = dd; side = Mathf.Sign(ab.x * (p.y - a.y) - ab.y * (p.x - a.x)); }
            }
            // Escarp 是從東北往西南排的，叉積為負＝西北
            return -side * d;
        }

        private static float LakeE(Vector2 p) { var d = p - LakeC; return Mathf.Sqrt(d.x * d.x / (LakeRX * LakeRX) + d.y * d.y / (LakeRZ * LakeRZ)); }
        private static float GrassK(Vector2 p) => 1f - Smooth(0.82f, 1.05f, Vector2.Distance(p, GrassC) / GrassR + (Mathf.PerlinNoise(p.x * 0.04f + 7f, p.y * 0.04f) - 0.5f) * 0.3f);

        private static float BaseHeight(float x, float z)
        {
            var p = new Vector2(x, z);
            float h = (Mathf.PerlinNoise(x * 0.035f + 3f, z * 0.035f + 8f) - 0.5f) * 1.6f + (Mathf.PerlinNoise(x * 0.15f, z * 0.15f + 20f) - 0.5f) * 0.35f;
            // 金色草原：緩緩起伏的草坡
            h += GrassK(p) * (Mathf.PerlinNoise(x * 0.025f + 40f, z * 0.025f + 40f) - 0.35f) * 4f;
            // 工坊高地：一整面 14 m 的斷崖
            float hs = HighSide(p) + (Mathf.PerlinNoise(x * 0.08f + 50f, z * 0.08f) - 0.5f) * 3f;
            h += HighH * Smooth(-2f, 2f, hs) + Smooth(2f, 40f, hs) * Mathf.PerlinNoise(x * 0.05f, z * 0.05f + 60f) * 5f;
            // 聚落：整平
            float dv = Vector2.Distance(p, new Vector2(VillageC.x, VillageC.z));
            h = Mathf.Lerp(h, 0.1f, 1f - Smooth(VillageR, VillageR + 6f, dv));
            // 紅河：平原上是淺淺的河床（走得過去）
            float dr = PolyDist(p, River);
            h -= 1.3f * (1f - Smooth(1.6f, 4f, dr));
            // 乾河道：灰色的淺河床，往西南流進壁畫谷
            float db = PolyDist(p, DryBed);
            h -= 0.9f * (1f - Smooth(3f, 5.5f, db));
            // 平頂山：16 m 高、四面是峭壁
            foreach (var (c, r) in Mesas)
            {
                float dm = Vector2.Distance(p, c) + (Mathf.PerlinNoise(x * 0.2f, z * 0.2f + 80f) - 0.5f) * 2f;
                h = Mathf.Max(h, Mathf.Lerp(h, MesaH + (Mathf.PerlinNoise(x * 0.1f, z * 0.1f) - 0.5f) * 0.6f, 1f - Smooth(r - 1.2f, r + 1.4f, dm)));
            }
            // 鹽湖：一大片往下凹的湖盆（緩坡，走得下去）
            float e = LakeE(p);
            h = Mathf.Lerp(h, LakeFloor, 1f - Smooth(1.15f, 2.4f, e));
            // 紅河谷：深 10 m 的峽谷，東南端接到湖盆（從湖那邊可以走進谷底）
            float dc = PolyDist(p, Canyon, out float tc) + (Mathf.PerlinNoise(x * 0.12f + 5f, z * 0.12f) - 0.5f) * 1.6f;
            float floorC = Mathf.Lerp(CanyonFloor, LakeFloor, Smooth(0.8f, 1f, tc));
            h = Mathf.Min(h, Mathf.Lerp(floorC, h, Smooth(5f, 8.5f, dc)));
            // 壁畫谷：乾河道往南慢慢切下去，變成兩邊是岩壁的窄峽谷
            float dw = PolyDist(p, MuralCanyon, out float tw) + (Mathf.PerlinNoise(x * 0.15f + 9f, z * 0.15f) - 0.5f) * 1.2f;
            float depth = 8f * Smooth(0f, 0.35f, tw);
            h = Mathf.Min(h, Mathf.Lerp(-0.9f - depth, h, Smooth(4.2f, 4.2f + 0.45f * depth + 0.6f, dw)));
            // 吊橋兩頭的地面壓低一點（橋面才不會陷進土裡）
            var bq = p - BridgeA; var bab = BridgeB - BridgeA; float bt = Mathf.Clamp01(Vector2.Dot(bq, bab) / bab.sqrMagnitude);
            float bd = Vector2.Distance(p, BridgeA + bab * bt);
            h = Mathf.Lerp(h, Mathf.Min(h, -0.3f), 1f - Smooth(2f, 4f, bd));
            // 邊界：四周是更高的山，東邊沿著湖留一個出口（往下一區）
            float edge = Mathf.Min(HalfX - Mathf.Abs(x), HalfZ - Mathf.Abs(z));
            float rim = 24f * Smooth(16f, 2f, edge + (Mathf.PerlinNoise(x * 0.06f, z * 0.06f + 30f) - 0.5f) * 6f);
            if (x > 100f) rim *= Smooth(8f, 14f, Mathf.Abs(z - ExitZ));
            h += rim;
            return h;
        }

        public static float Height(float x, float z)
        {
            float h = BaseHeight(x, z);
            // 斷崖小徑：從高地斜斜切下去的坡道
            var p = new Vector2(x, z); var ab = RampB - RampA;
            float t = Mathf.Clamp01(Vector2.Dot(p - RampA, ab) / ab.sqrMagnitude);
            float d = Vector2.Distance(p, RampA + ab * t);
            if (d < RampHalfW + 1f && t > 0f && t < 1f)
            {
                float on = Mathf.Lerp(BaseHeight(RampA.x, RampA.y), BaseHeight(RampB.x, RampB.y), t);
                h = Mathf.Lerp(h, on, 1f - Smooth(RampHalfW, RampHalfW + 1f, d));
            }
            return h;
        }
        public static Vector3 OnGround(Vector3 p, float lift = 0f) => new Vector3(p.x, Height(p.x, p.z) + lift, p.z);

        // ───────── 區域 ─────────
        /// <summary>這個位置在哪一區（灰盒用：走進新的一區就跳名字）。</summary>
        public static string Zone(Vector3 q)
        {
            var p = new Vector2(q.x, q.z);
            foreach (var (c, r) in Mesas) if (Vector2.Distance(p, c) < r + 2f && q.y > MesaH - 3f) return "斷崖高台（第二異域）";
            if (HighSide(p) > 0f) return "工坊高地";
            var ab = RampB - RampA; float t = Mathf.Clamp01(Vector2.Dot(p - RampA, ab) / ab.sqrMagnitude);
            if (Vector2.Distance(p, RampA + ab * t) < 6f) return "斷崖小徑";
            if (LakeE(p) < 2.2f) return "鹽湖";
            if (PolyDist(p, Canyon) < 9f && q.y < -3f) return "紅河谷（谷底）";
            if (PolyDist(p, MuralCanyon) < 8f) return "壁畫谷";
            if (Vector2.Distance(p, new Vector2(VillageC.x, VillageC.z)) < VillageR + 6f) return "聚落（主城）";
            if (PolyDist(p, DryBed) < 7f) return "乾河道（第一異域）";
            if (GrassK(p) > 0.5f) return "金色草原";
            if (PolyDist(p, Canyon) < 14f) return "紅河谷";
            return "赤土高原";
        }

        // ───────── 建場景 ─────────
        private static Material propMat;

        public static PetMap.Layout Build(Transform parent)
        {
            var root = new GameObject("Map").transform;
            root.SetParent(parent, false);
            var L = new PetMap.Layout { PlayerStart = StartPos };
            PetMap.Occluders.Clear();
            Shader.SetGlobalVector("_PetVoid", Vector4.zero);
            propMat = PetCozy.NewMaterial("GreyboxProps");
            var rng = new System.Random(31);

            // 看不見的邊界牆（四周的山也會擋，但山腳不陡）
            float wh = 90f;
            PetArt.Solid(root, "EdgeE", new Vector3(HalfX - 3f, 15f, 0f), new Vector3(1f, wh, HalfZ * 2f));
            PetArt.Solid(root, "EdgeW", new Vector3(-HalfX + 3f, 15f, 0f), new Vector3(1f, wh, HalfZ * 2f));
            PetArt.Solid(root, "EdgeN", new Vector3(0f, 15f, HalfZ - 3f), new Vector3(HalfX * 2f, wh, 1f));
            PetArt.Solid(root, "EdgeS", new Vector3(0f, 15f, -HalfZ + 3f), new Vector3(HalfX * 2f, wh, 1f));
            PetArt.Solid(root, "SafetyFloor", new Vector3(0f, -30f, 0f), new Vector3(HalfX * 2.5f, 1f, HalfZ * 2.5f));

            BuildGround(root);
            BuildWater(root);
            BuildMarkers(root, rng);

            L.World = new PetWorldLayout { Plate = new Vector3(0f, -60f, 600f), Gate = new Vector3(20f, -60f, 600f), Exit = new Vector3(0f, -60f, 999f), Crates = new (Vector3, bool)[0], Hidden = true };
            void Lb(string n, Vector3 at, float lift = 0.5f) => L.Labels.Add((n, OnGround(at, lift)));
            Lb("工坊（山洞口）", WorkshopC + new Vector3(0f, 0f, -7f), 3f);
            Lb("聚落（主城）", VillageC, 4f);
            Lb("吊橋", (W(306, 374) + W(372, 386)) * 0.5f, 1.2f);
            Lb("畫出的橋（之後要靠壁畫解鎖）", W(575, 225), 2f);
            Lb("往下一區（還沒做）", ExitPos, 1.5f);
            Lb("壁畫", W(112, 420), 2f);
            Lb("乾河道（第一異域）", W(200, 278), 1f);
            Lb("瞭望台遺跡", new Vector3(Mesas[0].c.x, 0f, Mesas[0].c.y), 6f);
            Physics.SyncTransforms();
            return L;
        }

        private static void BuildGround(Transform root)
        {
            const float step = 0.8f;
            int nx = Mathf.RoundToInt(HalfX * 2f / step), nz = Mathf.RoundToInt(HalfZ * 2f / step);
            var verts = new Vector3[(nx + 1) * (nz + 1)];
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float x = -HalfX + i * step, z = -HalfZ + j * step;
                    verts[j * (nx + 1) + i] = new Vector3(x, Height(x, z), z);
                }
            var tris = new int[nx * nz * 6];
            int ti = 0;
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                    tris[ti++] = b; tris[ti++] = c; tris[ti++] = d;
                }
            var mesh = new Mesh { name = "GreyboxGround", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.vertices = verts; mesh.triangles = tris;
            mesh.RecalculateNormals();
            var n = mesh.normals;
            var cols = new Color[verts.Length];
            Color earth1 = Hex(0xA8503A), earth2 = Hex(0x8E4330), high = Hex(0x8A3E2A), gold = Hex(0xC99A42), gold2 = Hex(0xB08236);
            Color bed = Hex(0xA49C92), path = Hex(0xCF8656), floorC = Hex(0x6E3424), salt = Hex(0xEAD9CF), mesaTop = Hex(0xB5583A), rock = Hex(0x7A3A26);
            for (int k = 0; k < verts.Length; k++)
            {
                var p = verts[k]; var q = new Vector2(p.x, p.z);
                float fine = Mathf.PerlinNoise(p.x * 0.7f, p.z * 0.7f);
                var col = Color.Lerp(earth2, earth1, Mathf.PerlinNoise(p.x * 0.05f + 3f, p.z * 0.05f + 3f) * 0.8f + fine * 0.3f);
                col = Color.Lerp(col, Color.Lerp(gold2, gold, fine), GrassK(q) * 0.9f);
                col = Color.Lerp(col, Color.Lerp(high, earth2, fine), Smooth(-1f, 3f, HighSide(q)));
                col = Color.Lerp(col, Color.Lerp(bed, bed * 0.88f, fine), 1f - Smooth(3f, 6f, PolyDist(q, DryBed)));
                col = Color.Lerp(col, Color.Lerp(path, path * 0.92f, fine), 1f - Smooth(VillageR - 3f, VillageR + 2f, Vector2.Distance(q, new Vector2(VillageC.x, VillageC.z))));
                col = Color.Lerp(col, salt, (1f - Smooth(1.0f, 1.7f, LakeE(q))) * 0.85f);
                if (p.y < -3f) col = Color.Lerp(col, Color.Lerp(floorC, floorC * 1.15f, fine), Smooth(-3f, -7f, p.y) * (1f - Smooth(1.0f, 1.5f, LakeE(q))));
                foreach (var (c, r) in Mesas) if (p.y > MesaH - 1f && Vector2.Distance(q, c) < r + 2f) col = Color.Lerp(mesaTop, mesaTop * 0.9f, fine);
                // 峭壁：一層一層的岩層（灰盒也看得出哪裡是牆、哪裡走得上去）
                float cliff = Smooth(0.8f, 0.55f, n[k].y);
                float band = Mathf.Repeat(p.y * 0.9f + fine * 0.3f, 1f);
                var strata = band < 0.35f ? Hex(0x9A4A30) : band < 0.6f ? Hex(0xC2683E) : band < 0.68f ? Hex(0xD9A07A) : Hex(0x7A3420);
                col = Color.Lerp(col, strata, cliff);
                col = Color.Lerp(col, Color.Lerp(rock, rock * 1.2f, fine), Smooth(8f, 18f, p.y) * Smooth(MesaH + 1f, MesaH + 3f, p.y + (HighSide(q) > 0f ? -6f : 0f)) * 0.7f);
                col.a = 1f;
                cols[k] = col;
            }
            mesh.colors = cols;
            mesh.RecalculateBounds();
            var go = new GameObject("GroundVisual");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mat = PetCozy.NewMaterial("GreyboxGround");
            if (mat != null) { mat.SetFloat("_RimStrength", 0f); mat.SetFloat("_ShadeEdge", -0.35f); }
            go.AddComponent<MeshRenderer>().sharedMaterial = mat != null ? mat : PetRoom.Mat("Ground", earth1);
            var colGo = new GameObject("Ground");
            colGo.transform.SetParent(root, false);
            colGo.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        private static void BuildWater(Transform root)
        {
            var river = PetRoom.Mat("GreyRiver", Hex(0xB4462E));
            for (int i = 0; i + 1 < River.Length; i++)
            {
                var a = new Vector3(River[i].x, 0f, River[i].y); var b = new Vector3(River[i + 1].x, 0f, River[i + 1].y);
                a.y = Height(a.x, a.z) + 0.3f; b.y = Height(b.x, b.z) + 0.3f;
                var d = b - a;
                var w = PetRoom.Part(root, PrimitiveType.Cube, (a + b) * 0.5f, new Vector3(i >= 7 ? 3.6f : 2.6f, 0.06f, d.magnitude + 1.2f), river);
                w.transform.rotation = Quaternion.LookRotation(d);
                w.name = "River" + i;
                w.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var lake = PetRoom.Part(root, PrimitiveType.Cylinder, new Vector3(LakeC.x, LakeFloor + 0.35f, LakeC.y), new Vector3(LakeRX * 2f * 1.1f, 0.02f, LakeRZ * 2f * 1.1f), PetRoom.Mat("GreyLake", Hex(0xE7A9B4)));
            lake.name = "SaltLake";
            lake.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static void BuildMarkers(Transform root, System.Random rng)
        {
            Bridges.Clear();
            var wood = PetRoom.Mat("GreyWood", Hex(0x8A5A3C));
            var rope = PetRoom.Mat("GreyRope", Hex(0xE8D2A8));
            var painted = PetRoom.Mat("GreyPainted", Hex(0xF08A3C));
            var stone = PetRoom.Mat("GreyStone", Hex(0x7A3A26));
            var dark = PetRoom.Mat("GreyCave", Hex(0x1A0E0A));

            // ── 工坊：高地北邊的大岩山＋山洞口 ──
            var wc = OnGround(WorkshopC);
            PetRoom.Box(root, "WorkshopRock", wc + new Vector3(0f, 6f, 4f), new Vector3(18f, 16f, 10f), stone, new Vector3(0f, 8f, 0f));
            PetRoom.Part(root, PrimitiveType.Cube, wc + new Vector3(0f, 1.3f, -1.05f), new Vector3(2.6f, 2.6f, 0.2f), dark);

            // ── 聚落：真正的遮棚屋和守群者（看大小）＋幾間方塊房子、大燈 ──
            var vc = OnGround(VillageC);
            var sh = PetCozy.Spawn("LongShadowShelter", root, vc + new Vector3(-3f, 0f, 4f), 1f, 180f);
            if (sh != null) PetArt.SolidCylinder(root, "ShelterPole", vc + new Vector3(-3f, 0f, 4f), 0.4f, 4f);
            foreach (var (o, yaw) in new[] { (new Vector3(5f, 0f, -3f), 200f), (new Vector3(-7f, 0f, -6f), 140f) })
            {
                PetCozy.Spawn("LongShadowGuard", root, OnGround(vc + o), 1f, yaw);
                PetArt.SolidCylinder(root, "GuardCol", OnGround(vc + o), 0.55f, 2.4f);
            }
            var hut = PetRoom.Mat("GreyHut", Hex(0xC9925E)); var roof = PetRoom.Mat("GreyRoof", Hex(0x9A6A3A));
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad + 0.4f;
                var hp = OnGround(vc + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 12f);
                PetRoom.Part(root, PrimitiveType.Cylinder, hp + Vector3.up * 1.4f, new Vector3(4f, 1.4f, 4f), hut);
                PetRoom.Part(root, PrimitiveType.Sphere, hp + Vector3.up * 3f, new Vector3(5f, 2.2f, 5f), roof);
                PetArt.SolidCylinder(root, "HutCol", hp, 2f, 3f);
            }
            PetRoom.Part(root, PrimitiveType.Cylinder, vc + new Vector3(2f, 3f, 2f), new Vector3(0.3f, 3f, 0.3f), wood);
            var lamp = PetRoom.Part(root, PrimitiveType.Sphere, vc + new Vector3(2f, 6.4f, 2f), Vector3.one * 1.1f, PetArt.Glow("GreyLamp", new Color(1f, 0.75f, 0.4f), 2.5f));

            // ── 吊橋：紅河谷上面（長影族的尺寸，很寬）──
            Bridge(root, new Vector3(BridgeA.x, 0f, BridgeA.y), new Vector3(BridgeB.x, 0f, BridgeB.y), 2.2f, wood, rope);
            // ── 平頂山之間的吊橋 ──
            Vector3 MesaEdge(int i, Vector3 toward) { var c = new Vector3(Mesas[i].c.x, MesaH, Mesas[i].c.y); var d = toward - c; d.y = 0f; return c + d.normalized * (Mesas[i].r - 1.6f); }
            Vector3 M(int i) => new Vector3(Mesas[i].c.x, MesaH, Mesas[i].c.y);
            Bridge(root, MesaEdge(0, M(1)), MesaEdge(1, M(0)), 1.6f, wood, rope);
            Bridge(root, MesaEdge(1, M(2)), MesaEdge(2, M(1)), 1.6f, wood, rope);
            // ── 畫出的橋：草原 → 第三座平頂山（之後要用壁畫畫出來；灰盒先放著，才上得去）──
            var pa = OnGround(new Vector3(PaintedA.x, 0f, PaintedA.y), 0.05f);
            Bridge(root, pa, MesaEdge(2, pa), 2f, painted, painted);
            // ── 瞭望台遺跡（第一座平頂山上，第二異域）──
            var grey = PetRoom.Mat("GreyRuin", Hex(0x9C948C));
            var tower = M(0);
            PetRoom.Box(root, "Watchtower", tower + new Vector3(0f, 3f, 0f), new Vector3(4f, 6f, 4f), grey);
            PetRoom.Part(root, PrimitiveType.Cube, tower + new Vector3(0f, 6.4f, 0f), new Vector3(5.5f, 0.6f, 5.5f), grey);

            // ── 壁畫谷：峽谷兩邊岩壁上的壁畫 ──
            var plaster = PetRoom.Mat("GreyPlaster", Hex(0xD8C2A0));
            var chips = new[] { PetRoom.Mat("ChipR", Hex(0xD63D2E)), PetRoom.Mat("ChipY", Hex(0xF5C838)), PetRoom.Mat("ChipB", Hex(0x3D75E6)) };
            for (int i = 0; i < 5; i++)
            {
                float t = 0.42f + i * 0.13f;
                PointOn(MuralCanyon, t, out var c2, out var dir2);
                var side = new Vector2(dir2.y, -dir2.x) * (i % 2 == 0 ? 1f : -1f);
                var floor = OnGround(new Vector3(c2.x, 0f, c2.y));
                var wallAt = new Vector3(c2.x + side.x * 4.6f, floor.y + 1.6f, c2.y + side.y * 3.4f);
                var face = Quaternion.LookRotation(new Vector3(-side.x, 0f, -side.y));
                var pnl = PetRoom.Part(root, PrimitiveType.Cube, wallAt, new Vector3(4.5f, 2f, 0.3f), plaster);
                pnl.transform.rotation = face;
                for (int k = 0; k < 3; k++)
                {
                    var ch = PetRoom.Part(root, PrimitiveType.Cylinder, wallAt + face * new Vector3(-1.3f + k * 1.3f, 0f, -0.17f), new Vector3(0.7f, 0.02f, 0.7f), chips[(k + i) % 3]);
                    ch.transform.rotation = face * Quaternion.Euler(90f, 0f, 0f);
                }
            }

            // ── 金色草原：金合歡、猴麵包樹（之後換成真正的模型）──
            var trunk = PetRoom.Mat("GreyTrunk", Hex(0x6A4A34)); var leaf = PetRoom.Mat("GreyLeaf", Hex(0x7A8A3A)); var bao = PetRoom.Mat("GreyBaobab", Hex(0x9C8670));
            int placed = 0;
            for (int i = 0; i < 400 && placed < 46; i++)
            {
                var q = new Vector2(-HalfX + (float)rng.NextDouble() * HalfX * 2f, -HalfZ + (float)rng.NextDouble() * HalfZ * 2f);
                bool grass = GrassK(q) > 0.6f;
                if (!grass && rng.NextDouble() > 0.12) continue;
                var p = OnGround(new Vector3(q.x, 0f, q.y));
                if (p.y < -1.5f || p.y > 4f || Mathf.Abs(HighSide(q)) < 6f || HighSide(q) > 0f || PolyDist(q, River) < 6f || Vector2.Distance(q, new Vector2(VillageC.x, VillageC.z)) < VillageR + 4f) continue;
                bool nearMesa = false; foreach (var (c, r) in Mesas) if (Vector2.Distance(q, c) < r + 5f) nearMesa = true;
                if (nearMesa || PolyDist(q, Canyon) < 12f || PolyDist(q, MuralCanyon) < 10f || LakeE(q) < 2.5f) continue;
                if (rng.NextDouble() < 0.12)
                {
                    PetRoom.Part(root, PrimitiveType.Cylinder, p + Vector3.up * 3f, new Vector3(3.2f, 3f, 3.2f), bao);
                    PetArt.SolidCylinder(root, "BaobabCol", p, 1.6f, 6f);
                    PetRoom.Part(root, PrimitiveType.Sphere, p + Vector3.up * 6.4f, new Vector3(6f, 1.6f, 6f), leaf);
                }
                else
                {
                    float s = 0.8f + (float)rng.NextDouble() * 0.5f;
                    var tk = PetRoom.Part(root, PrimitiveType.Cylinder, p + Vector3.up * 1.5f * s, new Vector3(0.35f, 1.5f * s, 0.35f), trunk);
                    PetArt.SolidCylinder(root, "TreeCol", p, 0.3f, 2f);
                    var cn = PetRoom.Part(root, PrimitiveType.Sphere, p + Vector3.up * 3.2f * s, new Vector3(4.2f, 0.7f, 4.2f) * s, leaf);
                }
                placed++;
            }
        }

        private static void PointOn(Vector2[] line, float t, out Vector2 at, out Vector2 dir)
        {
            float total = 0f; for (int i = 0; i + 1 < line.Length; i++) total += Vector2.Distance(line[i], line[i + 1]);
            float s = t * total, acc = 0f;
            for (int i = 0; i + 1 < line.Length; i++)
            {
                float L = Vector2.Distance(line[i], line[i + 1]);
                if (s <= acc + L || i + 2 == line.Length) { dir = (line[i + 1] - line[i]).normalized; at = Vector2.Lerp(line[i], line[i + 1], Mathf.Clamp01((s - acc) / L)); return; }
                acc += L;
            }
            at = line[0]; dir = Vector2.up;
        }

        /// <summary>灰盒的橋：木板橋面（有碰撞）＋兩邊的扶手（擋住不會掉下去）＋兩頭的柱子。</summary>
        /// <summary>所有的橋（兩端，給測試走路用）：0＝紅河谷吊橋、1、2＝平頂山之間、3＝畫出的橋。</summary>
        public static readonly List<(Vector3 a, Vector3 b)> Bridges = new List<(Vector3, Vector3)>();

        private static void Bridge(Transform root, Vector3 a, Vector3 b, float width, Material deck, Material rail)
        {
            // 兩頭貼著地面（橋面頂端只比地面高一點點，走得上去，不會被橋頭的邊擋住）
            a = OnGround(a, -0.09f); b = OnGround(b, -0.09f);
            Bridges.Add((a, b));
            var d = b - a; float len = d.magnitude;
            var rot = Quaternion.LookRotation(d);
            var mid = (a + b) * 0.5f;
            var dk = PetRoom.Box(root, "BridgeDeck", mid, new Vector3(width, 0.25f, len + 3f), deck);
            dk.transform.rotation = rot;
            foreach (float sd in new[] { -1f, 1f })
            {
                var off = rot * new Vector3(sd * (width * 0.5f + 0.05f), 0.55f, 0f);
                var r = PetRoom.Part(root, PrimitiveType.Cube, mid + off, new Vector3(0.1f, 0.08f, len + 1.5f), rail);
                r.transform.rotation = rot;
                var wall = new GameObject("BridgeRail");
                wall.transform.SetParent(root, false);
                wall.transform.SetPositionAndRotation(mid + rot * new Vector3(sd * (width * 0.5f + 0.1f), 0.6f, 0f), rot);
                wall.AddComponent<BoxCollider>().size = new Vector3(0.2f, 1.4f, len + 1.2f);
                foreach (var end in new[] { a, b })
                    PetRoom.Part(root, PrimitiveType.Cylinder, end + rot * new Vector3(sd * (width * 0.5f + 0.1f), 0.7f, 0f), new Vector3(0.22f, 0.8f, 0.22f), deck);
            }
        }
    }
}
