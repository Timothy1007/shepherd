using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 第 1 區「赤土高原」的第一小塊（使用者 2026-12-12：先弄一小塊；有限地圖、一整塊陸地，像原神那樣用地形本身分隔）。
    /// 設計文件：docs/design/REGION_01_RED_EARTH_PLATEAU_V0_1.md
    ///
    /// 地形（x＝東、z＝北；鏡頭從西南往東北看）：
    /// - 西南角的高台（工坊就在這裡，走出東邊的門就是高台邊緣）→ 兩段坡道一路往東北下降 → 紅土平原。
    /// - 平原東邊有一條乾河道（之後的第一個異域），河對岸是聚落外圍的荊棘圍籬和圓形泥屋（先只是輪廓）。
    /// - 北邊是大裂谷的高牆、東邊是高原的斷崖邊（往下看得到遠方的低地和粉紅色的鹽湖）＝這塊地的自然邊界。
    /// 參考：察沃的紅土（肯亞）、大裂谷的斷崖、馬達加斯加的猴麵包樹、東非草原的金合歡和白蟻丘、提貝雷的彩繪泥屋。
    /// </summary>
    public static class PetRedEarth
    {
        public const float HalfW = 30f, HalfD = 24f;
        /// <summary>山洞口（使用者 2026-12-12：工坊在山裡面，出來只看到山的口，後面是一整座大山）。口朝南；山洞往北鑽進山裡。</summary>
        public static readonly Vector3 MouthC = new Vector3(-22f, 0f, 11f);
        /// <summary>山洞地板的高度（＝洞口外高台的高度）。</summary>
        public static float MouthFloor => BaseHeight(MouthC.x, MouthC.z - 1.5f);
        /// <summary>從管道深處（北）到洞口外（南）的路線，跟工坊那頭的管道接起來。</summary>
        public static Vector3[] TunnelPath => new[] { new Vector3(MouthC.x, MouthFloor, MouthC.z + 10f), new Vector3(MouthC.x, MouthFloor, MouthC.z - 3f) };
        public const float TunnelDuctEnd = 4.5f, TunnelMouthS = 10f, TunnelStartS = 1.5f;
        public static Vector3 StartPos => new Vector3(MouthC.x, MouthFloor, MouthC.z + 10f - TunnelStartS);
        public static readonly Vector3 VillageC = new Vector3(18.4f, 0f, 9.5f);
        public const float VillageR = 6.2f;
        /// <summary>長影族的遮棚屋（Blender 模型 LongShadowShelter）的位置和朝向（開口朝向聚落中間）。</summary>
        public static readonly Vector3 ShelterC = VillageC + new Vector3(-1.2f, 0f, 2.4f);
        public const float ShelterYaw = 180f;   // 模型的開口在 +Z（Blender 的 -Y 匯進來變 +Z），轉 180° 讓開口朝南、對著聚落中間
        public const float EastEdge = 24.5f;

        // 高台：r＝往西北的「高度方向」（使用者 2026-12-12：山要在鏡頭的後面，才不會擋住角色）。r 越大越高，跨過門檻就是一層斷崖。
        private const float Mesa = 18f, Mid = 9f, Rise = 2.6f, MesaTop = 2f * Rise;
        // 坡道：高台 → 中台、中台 → 平原（端點都離斷崖門檻 2 m 以上，地形雜訊不會讓端點跑到別層）。
        private static readonly Vector2 RampA0 = new Vector2(-24f, 7f), RampA1 = new Vector2(-18f, 1f);
        private static readonly Vector2 RampB0 = new Vector2(-15f, 3f), RampB1 = new Vector2(-7f, -3f);
        private const float RampHalfW = 1.7f;
        // 乾河道（使用者 2026-12-12：整條是「沒有顏色的河」）：上游從大裂谷高牆上的乾瀑布下來（聚落旁邊是一條深溝＝異域，PetRiver），下游往南流出這塊地（之後接壁畫谷）。
        private static readonly Vector2[] DryCourse = { new Vector2(6.0f, 26f), new Vector2(6.4f, 21f), new Vector2(9.6f, 0.5f), new Vector2(10.8f, -3.5f), new Vector2(9.5f, -7f), new Vector2(12f, -17f), new Vector2(10f, -27f) };
        private static readonly Vector2[] PaintedCourse = { DryCourse[0], DryCourse[1], DryCourse[2],
            DryCourse[3], DryCourse[4], new Vector2(10.4f,-13f), new Vector2(-1.9f,-41f) };
        private static Vector2[] River => PetGame.PaintedPreview ? PaintedCourse : DryCourse;
        public static Vector2[] RiverPts => River;
        /// <summary>河上的斷橋（西端、東端）：河水回來以後要收集漂流木修好它。</summary>
        public static readonly Vector3 BridgeA = new Vector3(7.0f, 0f, -3.2f), BridgeB = new Vector3(14.6f, 0f, -1.4f);
        /// <summary>河水回來以後被沖上東岸的漂流木。</summary>
        public static readonly Vector3[] DriftLogs = { new Vector3(14.6f, 0f, -6.2f), new Vector3(16.4f, 0f, -11.5f), new Vector3(15.6f, 0f, -17.6f), new Vector3(18.6f, 0f, 1.6f) };
        // 腳下的小路（顏色比較淺、被踩實的紅土）：山洞口 → 兩段坡道 → 河邊 → 斷橋 → 對岸聚落。
        private static readonly Vector2[] Trail = { new Vector2(-22f, 9.6f), new Vector2(-23f, 8.2f), RampA0, RampA1, new Vector2(-16.5f, 2.2f), RampB0, RampB1, new Vector2(2f, -2.4f), new Vector2(6.4f, -3.4f), new Vector2(15.2f, -1.2f), new Vector2(VillageC.x - 4f, VillageC.z - 3f) };
        public static Vector3 Waystone => OnGround(new Vector3(-19,0,-12.4f));
        static readonly Vector2[] VistaTrail = {
            new Vector2(-22,10.2f),new Vector2(-22,8.55f),new Vector2(-17.55f,6.25f),
            new Vector2(-21.7f,5.1f),new Vector2(-24.5f,4.5f),new Vector2(-21,-6),
            new Vector2(-16,-5),new Vector2(-8,2.5f),new Vector2(-7.7f,1.5f),
            new Vector2(-7.1f,-3),Trail[7],Trail[8],Trail[9],Trail[10]
        };


        // ── 壁畫谷西邊的山脊（使用者 2026-12-13）──
        // 一道南北向的紅砂岩山脊，北端離主路幾公尺，往南一路接到地圖南邊的崖。壁畫谷＝山脊（西）、乾河道（東）、南崖之間，
        // 只能從北邊主路走進去；鏡頭從西南看，山脊也會擋住一部分谷裡（從坡道下來時看不到壁畫）。
        private static readonly Vector2[] MuralRidgeLine = { new Vector2(-5.8f, -8.6f), new Vector2(-6.4f, -14f), new Vector2(-6.0f, -19f), new Vector2(-6.6f, -26f) };
        /// <summary>山脊的高度：北端（主路旁）高、往南斜降（使用者 2026-12-13：太高會把谷裡的顏料坑整個擋住——鏡頭從西南看，高東西會擋住它東北邊）。</summary>
        public static float MuralRidgeTop(float z) => Mathf.Lerp(6f, 2.9f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-9f, -13f, z)));
        private static float MuralRidge(float x, float z)
        {
            float d = PolyDist(new Vector2(x, z), MuralRidgeLine) + (Mathf.PerlinNoise(x * 0.6f + 17f, z * 0.6f + 3f) - 0.5f) * 0.5f;
            float top = 1f - Smooth(1.5f, 2.6f, d);
            return (PetGame.PaintedPreview ? Mathf.Min(3.4f,MuralRidgeTop(z)) : MuralRidgeTop(z)) * 0.85f * top * (0.88f + 0.22f * Mathf.PerlinNoise(x * 0.3f + 5f, z * 0.3f + 8f));
        }
        // ── Blender 做的紅砂岩模型（使用者 2026-12-13：山體太醜 → 一件一件做的分層砂岩；原始腳本 tools/blender/red_earth/build_rocks.py）──
        // 地形還是負責高低和碰撞，岩壁模型沿著山脊、南邊和西邊的崖排一排，把地形拉出來的「軟軟的布」蓋住。
        private static void RockModels(Transform root)
        {
            if (PetCozy.Load("RedCliff0") == null) return;
            var rr = new System.Random(5);
            // 壁畫谷西邊的山脊：岩壁沿著山脊線一段接一段
            for (int s = 0; s + 1 < MuralRidgeLine.Length; s++)
                CliffRow(root, MuralRidgeLine[s], MuralRidgeLine[s + 1], 3.6f, new Vector3(1.15f, 1.0f, 1.2f), 3.4f, rr, s == 0, z => MuralRidgeTop(z) / 9f);
            // 南邊的崖（乾河道出口留開）
            CliffRow(root, new Vector2(-27f, -23.2f), new Vector2(6.5f, -23.2f), 6.2f, new Vector3(1.25f, 0.36f, 1.0f), 2.2f, rr, true);
            CliffRow(root, new Vector2(15.5f, -23.2f), new Vector2(23.5f, -23.2f), 6.2f, new Vector3(1.25f, 0.36f, 1.0f), 2.2f, rr, true);
            // 西邊的崖（北邊接大山）
            CliffRow(root, new Vector2(-28.8f, -21f), new Vector2(-28.8f, 5f), 6.2f, new Vector3(1.25f, 0.78f, 1.0f), 2.6f, rr, true);
            // 平原上的岩柱（地標，不多）
            foreach (var (x, z, s, yaw) in new[] { (-15.5f, -19.5f, 1.0f, 20f), (PetGame.VistaPreview ? -24.9f : -23f, -12.5f, 0.8f, 70f) })
            {
                var p = OnGround(new Vector3(x, 0f, z), -0.3f);
                var t = PetCozy.Spawn(x < -20f ? "RedSpire1" : "RedSpire0", root, p, s, yaw);
                if (!PetGame.PaintedPreview) PetArt.SolidCylinder(root, "SpireCol", p, 1.1f * s, 5f * s);
            }
        }
        /// <summary>沿著 a→b 每隔 step 放一段岩壁（模型的長邊順著線），高度、角度一點點亂。底部貼著兩側比較低的地面。</summary>
        private static void CliffRow(Transform root, Vector2 a, Vector2 b, float step, Vector3 scl, float side, System.Random rr, bool includeStart, System.Func<float, float> yScaleAt = null)
        {
            var d = b - a; float len = d.magnitude; var dir = d / len; var perp = new Vector2(-dir.y, dir.x);
            float yaw = Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg;
            for (float u = includeStart ? 0f : step; u <= len + 0.01f; u += step)
            {
                var q = a + dir * u;
                float y = Mathf.Min(Height(q.x + perp.x * side, q.y + perp.y * side), Height(q.x - perp.x * side, q.y - perp.y * side)) - 0.25f;
                float k = 0.92f + (float)rr.NextDouble() * 0.2f;
                var t = PetCozy.Spawn("RedCliff" + rr.Next(3), root, new Vector3(q.x, y, q.y), 1f, yaw + ((float)rr.NextDouble() - 0.5f) * 14f + (rr.NextDouble() < 0.5 ? 180f : 0f));
                if (t != null) t.localScale = new Vector3(scl.x * (0.95f + (float)rr.NextDouble() * 0.1f), (yScaleAt != null ? yScaleAt(q.y) : scl.y) * k, scl.z);
            }
        }
        /// <summary>壁畫谷裡的小東西：石頭、乾灌木、花叢，讓它像一塊有生態的地方，不是空地。</summary>
        private static void MuralEco(List<Vector3> v, List<Color> c, List<int> tr, Transform root, System.Random rng)
        {
            var red = PetMural.Pits[0].P; var yel = PetMural.Pits[1].P; var blu = PetMural.Pits[2].P;
            // 紅坑：山脊腳下被挖開的地方，崩下來的紅石頭
            foreach (var (dx, dz, s) in new[] { (-1.3f, 0.5f, 0.45f), (-1.1f, -0.7f, 0.3f), (-0.6f, 1.2f, 0.22f), (-1.7f, -0.1f, 0.6f) }) Rock(v, c, tr, OnGround(red + new Vector3(dx, 0f, dz), -0.05f), s, rng);
            Shrub(v, c, tr, OnGround(red + new Vector3(0.9f, 0f, 1.3f)), 0.5f, rng);
            // 黃坑：一片黃花
            foreach (var (dx, dz, n) in new[] { (-1.2f, 0.6f, 8), (1.1f, 0.9f, 6), (0.3f, -1.4f, 7), (-1.6f, -1.0f, 5), (2.2f, -0.6f, 4) }) PetMural.Flowers(v, c, tr, yel + new Vector3(dx, 0f, dz), n, rng);
            Shrub(v, c, tr, OnGround(yel + new Vector3(-2.1f, 0f, 1.6f)), 0.45f, rng);
            // 藍坑：河岸角落的灰石頭裡夾著藍礦
            foreach (var (dx, dz, s) in new[] { (1.2f, 0.4f, 0.5f), (0.9f, -0.9f, 0.35f), (-0.8f, -1.1f, 0.25f) }) Rock(v, c, tr, OnGround(blu + new Vector3(dx, 0f, dz), -0.05f), s, rng, true);
            Shrub(v, c, tr, OnGround(blu + new Vector3(-1.5f, 0f, 1.1f)), 0.4f, rng);
            // 水窪：滲水的石頭
            var pw = PetMural.PuddleC;
            foreach (var (dx, dz, s) in new[] { (-1.3f, -0.2f, 0.3f), (-1.0f, 0.8f, 0.22f), (0.9f, 0.9f, 0.18f) }) Rock(v, c, tr, OnGround(pw + new Vector3(dx, 0f, dz), -0.05f), s, rng, true);
            // 其他：零星的灌木、石頭、花
            for (int i = 0, made = 0; i < 80 && made < 14; i++)
            {
                var p = new Vector3(PetMural.ZoneC.x + ((float)rng.NextDouble() - 0.5f) * 13f, 0f, PetMural.ZoneC.y + ((float)rng.NextDouble() - 0.5f) * 13f);
                if (PetMural.Dist(p) > PetMural.ClearR || PetMural.Busy(p) || Slope(p) > 0.4f || TrailDist(p) < 1.6f || RiverDist(p) < 3f) continue;
                p = OnGround(p); made++;
                double k = rng.NextDouble();
                if (k < 0.4) Shrub(v, c, tr, p, 0.35f + (float)rng.NextDouble() * 0.25f, rng);
                else if (k < 0.75) Rock(v, c, tr, OnGround(p, -0.05f), 0.15f + (float)rng.NextDouble() * 0.3f, rng);
                else PetMural.Flowers(v, c, tr, p, 4, rng, 0.3f);
            }
        }
        // ── 顏色（設計文件第 3 節）──
        private static readonly Color Earth1 = Hex(0xA8503A), Earth2 = Hex(0x86412E), EarthLit = Hex(0xD9774A), Path1 = Hex(0xC9774A), Path2 = Hex(0xD68A58);
        private static readonly Color DryGrass = Hex(0xA8863F), Bed1 = Hex(0xB9A390), Bed2 = Hex(0x9C8878);
        private static readonly Color Strata1 = Hex(0x9A4A30), Strata2 = Hex(0xC2683E), Strata3 = Hex(0x7A3420), StrataPale = Hex(0xD9A07A);
        private static Color Hex(int h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);

        private static Material propMat;

        // ───────── 地形高度 ─────────
        private static float R(float x, float z)
        {
            float r = -0.6f * x + 0.8f * z;
            r += (Mathf.PerlinNoise(x * 0.07f + 11f, z * 0.07f + 4f) - 0.5f) * 2.2f + (Mathf.PerlinNoise(x * 0.3f + 2f, z * 0.3f + 9f) - 0.5f) * 0.7f;
            return r;
        }
        private static float Smooth(float a, float b, float v) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, v));

        /// <summary>不含坡道的地形（坡道的兩端用它取高度）。</summary>
        // Both the depression and its pigment follow this same irregular bank.
        private static float BedDistance(float x, float z) =>
            PolyDist(new Vector2(x, z), River) + (Mathf.PerlinNoise(x * 0.25f, z * 0.25f + 50f) - 0.5f) * 0.8f;

        private static float BaseHeight(float x, float z)
        {
            float r = R(x, z);
            // 洞口前留一塊平平的高台（站得住、看得到下面的高原）
            float land = 1f - Smooth(5f, 7.5f, Vector2.Distance(new Vector2(x, z), new Vector2(MouthC.x + 1f, MouthC.z - 4.5f)));
            r = Mathf.Max(r, Mathf.Lerp(r, 21f, land));
            float shoulder = PetGame.PaintedPreview ? .58f : .35f;
            float h = Rise * Smooth(Mid - shoulder, Mid + shoulder, r) + Rise * Smooth(Mesa - shoulder, Mesa + shoulder, r);
            if (PetGame.VistaPreview && x < -5 && z > -12)
            {
                float grain = Mathf.PerlinNoise(x*.38f+22,z*.38f+41)-.5f;
                float high = Mathf.Min(-15.85f-x,z-3.3f)+grain*.7f;
                float middle = Mathf.Min(-12.5f-x,z+7.65f)+grain;
                float shelf = 4.85f*Smooth(-.85f,.85f,middle)+5.45f*Smooth(-.85f,.85f,high);
                h = Mathf.Lerp(h,shelf,Smooth(-5,-8,x)*Smooth(-12,-9,z));
            }
            h += (Mathf.PerlinNoise(x * 0.18f + 30f, z * 0.18f + 30f) - 0.5f) * 0.3f;   // 平地上的小起伏
            // 壁畫謎題那一塊整平（顏料坑、水窪、小島都要平的）
            float pz = 1f - Smooth(PetMural.FlatR, PetMural.FlatR + 1.5f, Vector2.Distance(new Vector2(x, z), PetMural.ZoneC));
            h = Mathf.Lerp(h, 0f, pz);
            h = Mathf.Max(h, MuralRidge(x, z));   // 壁畫谷西邊的山脊
            // 乾河道
            float d = BedDistance(x, z);
            h -= 1.25f * (1f - Smooth(1.3f, 2.9f, d));
            // 邊界：北邊是裂谷高牆、西邊和南邊是比較矮的崖、東邊是高原的斷崖邊（往下掉到遠方的低地）
            float n = Mathf.PerlinNoise(x * 0.15f + 70f, z * 0.15f + 70f) * 2f;
            h += 8.5f * Smooth(19.5f, 23.5f, z + n);
            h += 4.5f * Smooth(-26.5f, -29.5f, x - n);
            float south = 2.5f * Smooth(-20.5f, -23.5f, z - n);
            if (PetGame.PaintedPreview)
            {
                // Cut the downstream channel through the rim, below StreamY.
                south *= Smooth(1.9f, 4.5f, d);
                float bed = Smooth(-6f, -9f, z) * (1f - Smooth(1.35f, 2.7f, d));
                h = Mathf.Lerp(h, -1.31f + .055f * Mathf.PerlinNoise(x, z), bed);
            }
            h += south;
            h -= 12f * Smooth(EastEdge + 0.3f, EastEdge + 2.2f, x + n * 0.6f);
            // 大山（西北）：洞口那一排先是一面 7 m 多的岩壁，再往北一路長高到 30 m 左右，往東慢慢收掉、接到裂谷的高牆
            float u = MouthC.z - z, lat = 1f - Smooth(-6f, 6f, x);
            float nm = Mathf.PerlinNoise(x * 0.2f + 90f, z * 0.2f + 90f);
            float m = 7.5f * Smooth(-0.15f, -0.85f, u - nm * 0.5f) + 21f * Smooth(-1f, -30f, u) + 6f * Mathf.PerlinNoise(x * 0.07f + 5f, z * 0.07f + 5f) * Smooth(-1f, -9f, u);
            h += m * lat;
            return h;
        }

        public static float Height(float x, float z)
        {
            float h = BaseHeight(x, z);
            if(PetGame.VistaPreview)
            {
                h=Ramp(h,new Vector2(x,z),VistaTrail[4],VistaTrail[5]);
                h=Ramp(h,new Vector2(x,z),VistaTrail[6],VistaTrail[7]);
                h=Ramp(h,new Vector2(x,z),new Vector2(-22,-5.8f),new Vector2(-22,-14));
            }
            else
            {
                h = Ramp(h, new Vector2(x, z), RampA0, RampA1);
                h = Ramp(h, new Vector2(x, z), RampB0, RampB1);
            }
            return PetRiver.Carve(x, z, h);   // 乾河道上游的深溝（異域）
        }
        public static float Height(Vector3 p) => Height(p.x, p.z);
        public static Vector3 OnGround(Vector3 p, float lift = 0f) => new Vector3(p.x, Height(p.x, p.z) + lift, p.z);

        private static float Ramp(float h, Vector2 p, Vector2 a, Vector2 b)
        {
            float d = SegDist(p, a, b, out float t);
            if (d > RampHalfW + 0.8f || t <= 0f || t >= 1f) return h;
            float ha = BaseHeight(a.x, a.y), hb = BaseHeight(b.x, b.y);
            float on = Mathf.Lerp(ha, hb, Mathf.SmoothStep(0f, 1f, t));
            float k = 1f - Smooth(RampHalfW, RampHalfW + 0.8f, d);
            return Mathf.Lerp(h, on, k);
        }

        private static float SegDist(Vector2 p, Vector2 a, Vector2 b, out float t)
        {
            var ab = b - a;
            t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }
        private static float PolyDist(Vector2 p, Vector2[] line)
        {
            float best = float.MaxValue;
            for (int i = 0; i + 1 < line.Length; i++) best = Mathf.Min(best, SegDist(p, line[i], line[i + 1], out _));
            return best;
        }
        private static float Slope(Vector3 p)
        {
            const float e = 0.35f;
            float hx = Height(p.x + e, p.z) - Height(p.x - e, p.z), hz = Height(p.x, p.z + e) - Height(p.x, p.z - e);
            return new Vector2(hx, hz).magnitude / (2f * e);
        }
        public static float RiverDist(Vector3 p) => PolyDist(new Vector2(p.x, p.z), River);
        public static float TrailDist(Vector3 p) => PolyDist(new Vector2(p.x, p.z), PetGame.VistaPreview ? VistaTrail : Trail);
        private static bool Inside(Vector3 p, float pad, bool mural = false) => p.x > -HalfW + pad && p.x < EastEdge - pad && p.z > -HalfD + pad && p.z < HalfD - 4f - pad && !(p.x < 6f && p.z > MouthC.z + 0.4f - pad) && (mural || PetMural.Dist(p) > PetMural.ClearR + pad) && !PetRiver.NearTrench(p, pad);

        // ───────── 建場景 ─────────
        public static PetMap.Layout Build(Transform parent)
        {
            var root = new GameObject("Map").transform;
            root.SetParent(parent, false);
            var L = new PetMap.Layout { PlayerStart = StartPos + Vector3.up * 0.05f };
            PetMap.Occluders.Clear();
            var rng = new System.Random(23);
            propMat = PetCozy.NewMaterial("RedEarthProps");
            Shader.SetGlobalVector("_PetVoid", Vector4.zero);   // 這裡沒有異域（之後乾河道才會有）

            // 邊界：看不見的牆（東邊斷崖邊一定要擋住，不然會掉下去）
            float h = 12f;
            PetArt.Solid(root, "EdgeE", new Vector3(EastEdge + 0.3f, 2f, 0f), new Vector3(0.6f, h, HalfD * 2f + 8f));
            PetArt.Solid(root, "EdgeW", new Vector3(-HalfW - 0.5f, 2f, 0f), new Vector3(1f, h, HalfD * 2f + 8f));
            PetArt.Solid(root, "EdgeN", new Vector3(0f, 2f, HalfD - 2.5f), new Vector3(HalfW * 2f + 8f, h, 1f));
            PetArt.Solid(root, "EdgeS", new Vector3(0f, 2f, -HalfD + 1.5f), new Vector3(HalfW * 2f + 8f, h, 1f));

            if(PetGame.VistaPreview)
            {
                // Guard only the abrupt drop. The open end at the camp leads to the winding trail.
                PetArt.Solid(root,"OverlookLip",new Vector3(-16.55f,10.55f,7.5f),new Vector3(.22f,3,7.85f));
                PetArt.Solid(root,"OverlookReturn",new Vector3(-19.15f,10.55f,3.91f),new Vector3(5.4f,3,.22f));
            }
            BuildGround(root);
            BuildDistance(root);
            BuildMouth(root);
            // 大山腳下擋起來（山坡不陡、會被走上去）；洞口留一個缺口。走出洞口以後洞口會擋住（要回去按 E）
            float fy = MouthFloor;
            PetArt.Solid(root, "MountainFootW", new Vector3((-HalfW - 1f + MouthC.x - 1.2f) / 2f, fy + 2f, MouthC.z + 0.9f), new Vector3(MouthC.x - 1.2f + HalfW + 1f, 8f, 0.5f));
            PetArt.Solid(root, "MountainFootE", new Vector3((MouthC.x + 1.2f + 4.4f) / 2f, 2f, MouthC.z + 0.9f), new Vector3(4.4f - MouthC.x - 1.2f, 16f, 0.5f));   // 東端停在深溝的西岸前
            var mb = PetArt.Solid(root, "MouthBlock", new Vector3(MouthC.x, fy + 1.2f, MouthC.z - 0.15f), new Vector3(2.6f, 2.4f, 0.3f));
            mb.GetComponent<Collider>().enabled = false;
            PetTunnel.Build(root, new[]
            {
                new PetTunnel.Seg { A = new Vector3(MouthC.x, fy, MouthC.z + 14f), B = new Vector3(MouthC.x, fy, MouthC.z + 10f - TunnelDuctEnd), W = 0.7f, H = 0.55f, CapA = true },
                new PetTunnel.Seg { A = new Vector3(MouthC.x, fy, MouthC.z + 10f - TunnelDuctEnd), B = new Vector3(MouthC.x, fy, MouthC.z - 0.25f), W = 1.6f, H = 2.0f },
            }, Vector3.left, p => Height(p.x, p.z));

            PetMural.Build(root, propMat);   // 第一個顏色謎題：褪色的壁畫
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            MuralEco(v, c, tr, root, rng);
            // Independent seed keeps the rest of the map stable.
            var grove = new System.Random(1826);
            var valleyTrees = PetGame.PaintedPreview
                ? new[] { (-1.65f,-5.1f,.54f), (14.25f,-10.4f,.56f), (3.05f,-19.35f,.62f) }
                : new[] { (-1.65f,-5.1f,.54f), (7.55f,-13.65f,.72f), (4.8f,-20.3f,.62f) };
            foreach (var (x, z, scale) in valleyTrees)
                Acacia(v,c,tr,root,OnGround(new Vector3(x,0,z)),scale,35f,grove);
            // Small clumps around the perimeter; keep the three colour routes readable.
            for(int n=0;n<46;n++)
            {
                float angle=n*2.4f;
                float radius=3.5f+1.9f*(float)grove.NextDouble();
                var spot=OnGround(new Vector3(PetMural.ZoneC.x+Mathf.Cos(angle)*radius,0,
                    PetMural.ZoneC.y+Mathf.Sin(angle)*radius));
                if (PetMural.Busy(spot) || Slope(spot)>.3f || PetMural.ToLocal(spot).z>0) continue;
                PetMural.Reeds(v,c,tr,spot,4,grove);
                if(n%3==0) PetMural.Flowers(v,c,tr,spot,5,grove,.32f);
                Rock(v,c,tr,spot-Vector3.up*.035f,.13f,grove);
            }
            // ── 金合歡（平頂的樹）──
            var acacias = new List<Vector3>();
            var plains = PetGame.VistaPreview ? new[] {
                (-26.7f,9.5f,.42f),(-26.1f,-6.8f,.74f),(-25.1f,-8.9f,.52f),
                (-18.7f,1.1f,.67f),(-15.6f,2.2f,.86f),(-16.9f,1.45f,.46f),
                (-8.8f,-6.8f,.57f),(-16.1f,-14.3f,.78f),(-17.6f,-16.6f,.5f),
                (3.45f,.65f,.7f),(-6f,7.4f,.64f),(21.45f,-7.9f,.96f),(19f,-9.4f,.5f),
                (21f,1f,.85f),(14.4f,15.4f,.69f),(19.6f,16.9f,.93f),(19.1f,-16.7f,.8f)
            } : new[] { (-9f, -6f, 1.0f), (3.6f, -0.1f, 1.15f), (-1f, 6f, 0.9f), (-12f, 3f, 1.05f), (21.45f, -7.9f, 1.0f), (21f, 1f, 0.85f), (-3f, -14f, 1.1f), (15f, 15f, 0.95f), (-17f, -3f, 0.9f), (-25f, 3.5f, 0.8f) };
            foreach (var (x,z,s) in plains)
            {
                var p = OnGround(new Vector3(x, 0f, z));
                if (Slope(p) > 0.5f || PetMural.Dist(p) < PetMural.ClearR) continue;   // 斷崖邊、壁畫區不種
                Acacia(v, c, tr, root, p, s, (float)rng.NextDouble() * 360f, rng);
                acacias.Add(p);
            }
            // ── 猴麵包樹（地標）──
            Baobab(v, c, tr, root, OnGround(new Vector3(-1.6f, 0f, PetGame.VistaPreview ? 4.65f : 2.8f)), PetGame.VistaPreview ? 1.34f : 1f, rng);   // 主路北邊（不在鏡頭那一側，不會擋住角色）
            Baobab(v, c, tr, root, OnGround(new Vector3(-13f, 0f, -16.5f)), 0.8f, rng);
            // ── 白蟻丘 ──
            foreach (var (x, z, s) in new[] { (0f, -9.5f, 1.0f), (-7.5f, 2.5f, 0.75f), (4.4f, 2.4f, 1.25f), (-13f, -6f, 0.9f), (18.5f, -14f, 0.8f), (3.5f, -16f, 0.7f) })
                if ((!PetGame.VistaPreview || TrailDist(new Vector3(x,0,z))>2.4f) && Slope(OnGround(new Vector3(x, 0f, z))) < 0.5f && PetMural.Dist(new Vector3(x, 0f, z)) > PetMural.ClearR) Mound(v, c, tr, root, OnGround(new Vector3(x, 0f, z), -0.05f), s, rng);
            // ── 紅砂岩的大石頭堆（kopje）──
            foreach (var (x, z, s) in new[] { (-11f, -11f, 1.0f), (8.5f, -14f, 0.8f), (-2f, 9f, 1.2f), (13f, 8f, 0.7f), (-20f, -8f, 1.1f), (20f, -4f, 0.9f) })
                if ((!PetGame.VistaPreview || TrailDist(new Vector3(x,0,z))>2.4f) && Slope(OnGround(new Vector3(x, 0f, z))) < 0.5f && PetMural.Dist(new Vector3(x, 0f, z)) > PetMural.ClearR + 1f) Kopje(v, c, tr, root, OnGround(new Vector3(x, 0f, z), -0.15f), s, rng);
            // ── 斷崖腳下的碎石、乾灌木 ──
            for (int i = 0; i < 260; i++)
            {
                var p = new Vector3(-HalfW + (float)rng.NextDouble() * (EastEdge + HalfW), 0f, -HalfD + (float)rng.NextDouble() * HalfD * 2f);
                if (!Inside(p, 1f) || TrailDist(p) < 1.6f) continue;
                float sl = Slope(p);
                p = OnGround(p);
                if (sl > 1.2f && rng.NextDouble() < 0.6)
                {
                    var foot = p + Downhill(p) * 0.6f; foot = OnGround(foot, -0.05f);
                    Rock(v, c, tr, foot, 0.15f + (float)rng.NextDouble() * 0.35f, rng);
                }
                else if (sl < 0.4f && RiverDist(p) > 3.2f && rng.NextDouble() < 0.35)
                    Shrub(v, c, tr, p, 0.35f + (float)rng.NextDouble() * 0.35f, rng);
            }
            // ── 乾河道：河底的卵石、斷掉的橋 ──
            for (int i = 0; i < 70; i++)
            {
                float t = (float)rng.NextDouble();
                int seg = Mathf.Min(River.Length - 2, (int)(t * (River.Length - 1)));
                var a = River[seg]; var b = River[seg + 1];
                var q = Vector2.Lerp(a, b, (float)rng.NextDouble()) + new Vector2((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f) * 2.4f;
                var p = OnGround(new Vector3(q.x, 0f, q.y), -0.03f);
                if (!Inside(p, 0.5f)) continue;
                Rock(v, c, tr, p, 0.08f + (float)rng.NextDouble() * 0.12f, rng, true);
            }
            Village(v, c, tr, root, rng);
            Mesh(root, "RedEarthProps", v, c, tr);
            BrokenBridge(v, c, tr, root);
            Mesh(root, "BrokenBridge", v, c, tr);
            // 乾河道異域（深溝裡的東西）＋修橋要用的新橋、漂流木
            PetRiver.BuildInto(root);
            PetRiver.BuildBridgeRepair(root, BridgeA, BridgeB, DriftLogs);
            PetRiver.BuildPuddles(root);

            RockModels(root);
            SpringBearer.Spawn(root);
            if (!PetGame.PaintedPreview) BuildGrass(root, rng);
            L.World = new PetWorldLayout { Plate = new Vector3(0f, -40f, 300f), Gate = new Vector3(20f, -40f, 300f), Exit = new Vector3(0f, -40f, 999f), Crates = new (Vector3, bool)[0], Hidden = true };
            L.Labels.Add(("乾河道", OnGround(new Vector3(11f, 0f, -2f))));
            Physics.SyncTransforms();
            return L;
        }

        private static Vector3 Downhill(Vector3 p)
        {
            float hx = Height(p.x + 0.3f, p.z) - Height(p.x - 0.3f, p.z), hz = Height(p.x, p.z + 0.3f) - Height(p.x, p.z - 0.3f);
            var d = -new Vector3(hx, 0f, hz);
            return d.sqrMagnitude > 1e-5f ? d.normalized : Vector3.zero;
        }

        private static void Mesh(Transform root, string name, List<Vector3> v, List<Color> c, List<int> tr)
        {
            if (v.Count == 0) return;
            for (int i = 0; i < c.Count; i++) { var k = c[i]; k.a = 1f; c[i] = k; }   // CozyToon：alpha＝自發光，一律關掉
            var go = PetGlade.MeshObject(root, name, v, c, tr, propMat);
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            v.Clear(); c.Clear(); tr.Clear();
        }

        // ───────── 地面 ─────────
        private static void BuildGround(Transform root)
        {
            float x0 = -HalfW - 22f, x1 = EastEdge + 6f, z0 = -HalfD - (PetGame.PaintedPreview ? 18f : 4f),
                z1 = HalfD + 32f, step = PetGame.PaintedPreview ? .25f : 1f / 3f;
            int nx = Mathf.RoundToInt((x1 - x0) / step), nz = Mathf.RoundToInt((z1 - z0) / step);
            var verts = new Vector3[(nx + 1) * (nz + 1)];
            var cols = new Color[verts.Length];
            var bedTags = new Vector4[verts.Length];
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float x = x0 + i * step, z = z0 + j * step;
                    verts[j * (nx + 1) + i] = new Vector3(x, Height(x, z), z);
                }
            var tris = new int[nx * nz * 6];
            int ti = 0;
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    int a = j * (nx + 1) + i, b = a + 1, cc = a + nx + 1, d = cc + 1;
                    // 山洞口：岩壁上挖一個洞（洞口的石頭框住邊緣）
                    float cx = x0 + (i + 0.5f) * step, cz = z0 + (j + 0.5f) * step;
                    float cy = (verts[a].y + verts[b].y + verts[cc].y) / 3f;
                    if (Mathf.Abs(cx - MouthC.x) < 1.3f && cz > MouthC.z - 0.6f && cz < MouthC.z + 1.9f && cy < MouthFloor + 2.35f) { tris[ti++] = a; tris[ti++] = a; tris[ti++] = a; tris[ti++] = a; tris[ti++] = a; tris[ti++] = a; continue; }
                    tris[ti++] = a; tris[ti++] = cc; tris[ti++] = b;
                    tris[ti++] = b; tris[ti++] = cc; tris[ti++] = d;
                }
            var mesh = new Mesh { name = "RedEarthGround", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.vertices = verts; mesh.triangles = tris;
            mesh.RecalculateNormals();
            var normals = mesh.normals;
            for (int k = 0; k < verts.Length; k++)
            {
                var p = verts[k];
                float big = Mathf.PerlinNoise(p.x * 0.06f + 3f, p.z * 0.06f + 3f);
                float fine = Mathf.PerlinNoise(p.x * 0.9f, p.z * 0.9f);
                var col = Color.Lerp(Earth2, Earth1, Mathf.Clamp01(big * 0.8f + fine * 0.35f));
                // 乾草地（顏色偏金黃，草會長在這裡）
                float grass = Smooth(0.42f, 0.62f, Mathf.PerlinNoise(p.x * 0.11f + 40f, p.z * 0.11f + 40f));
                col = Color.Lerp(col, Color.Lerp(DryGrass, Earth1, fine * 0.5f), grass * 0.55f);
                // 被踩實的小路
                float trail = 1f - Smooth(0.7f, 1.6f, TrailDist(p) + (fine - 0.5f) * 0.6f);
                col = Color.Lerp(col, Color.Lerp(Path1, Path2, fine), trail * 0.8f);
                float valley = 1f - Smooth(3.2f, 6.4f, PetMural.Dist(p) + fine);
                if (valley > 0f)
                {
                    var mural = PetMural.ToLocal(p);
                    float track = Mathf.Abs(mural.x - .46f*(mural.z+1f)) + fine*.55f;
                    float worn = 1f - Smooth(.45f, 1.7f, track);
                    col = Color.Lerp(col, Color.Lerp(Path1, Path2, fine), valley*(.31f + .56f*worn));
                }
                // 乾河道：灰灰的、龜裂的泥（之後的異域）
                var local = PetRiver.Lc(p);
                float bed = local.x >= 0f
                    ? (1f - Smooth(PetRiver.HalfW - .12f, PetRiver.HalfW + .15f, Mathf.Abs(local.z)))
                        * (1f - Smooth(PetRiver.Length, PetRiver.Length + .3f, local.x))
                    : 1f - Smooth(1.82f, 2.48f, BedDistance(p.x, p.z));
                // Negative UV3.w is reserved for the terrain. Props never receive this tag.
                bedTags[k] = new Vector4(bed, 0f, 0f, -1f);
                float crack = 1f - 0.12f * Smooth(0.03f, 0f, Mathf.Abs(Mathf.PerlinNoise(p.x * 1.6f, p.z * 1.6f) - 0.5f));
                col = Color.Lerp(col, Color.Lerp(Bed1, Bed2, fine) * crack, bed);
                // 斷崖：一層一層的紅色岩層
                float cliff = Smooth(0.82f, 0.55f, normals[k].y);
                float band = Mathf.Repeat(p.y * 1.7f + fine * 0.35f + big * 0.6f, 1f);
                var rock = band < 0.3f ? Strata1 : band < 0.55f ? Strata2 : band < 0.62f ? StrataPale : band < 0.85f ? Strata3 : Strata2;
                rock = Color.Lerp(rock, rock * 0.85f, fine);
                col = Color.Lerp(col, rock, cliff);
                // 大山：越高越是裸露的深色岩石
                col = Color.Lerp(col, Color.Lerp(Hex(0x7E3E2A), Hex(0x96503A), fine), Smooth(MesaTop + 2.5f, MesaTop + 9f, p.y) * 0.8f);
                // 斷崖頂邊緣一點亮色（夕陽照到的邊）
                col = Color.Lerp(col, EarthLit, Smooth(0.86f, 0.95f, normals[k].y) * Smooth(0.2f, 1.5f, Slope(p)) * 0.25f);
                col.a = 1f;
                cols[k] = col;
            }
            mesh.colors = cols;
            mesh.SetUVs(3, bedTags);
            mesh.RecalculateBounds();
            var go = new GameObject("GroundVisual");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mat = PetCozy.NewMaterial("RedEarthGround");
            if (mat != null) { mat.SetFloat("_RimStrength", 0f); mat.SetFloat("_ShadeEdge", -0.35f); }
            go.AddComponent<MeshRenderer>().sharedMaterial = mat != null ? mat : PetRoom.Mat("Ground", Earth1);
            var col2 = new GameObject("Ground");
            col2.transform.SetParent(root, false);
            col2.AddComponent<MeshCollider>().sharedMesh = mesh;
            PetArt.Solid(root, "SafetyFloor", new Vector3(0f, -14f, 0f), new Vector3(200f, 0.5f, 200f));
        }

        /// <summary>斷崖外面：遠方的低地（帶霧）、粉紅色的鹽湖、更遠的平頂山。</summary>
        private static void BuildDistance(Transform root)
        {
            if (PetGame.PaintedPreview) return; // D builds the full basin and salt flats.
            var low = PetRoom.Part(root, PrimitiveType.Cube, new Vector3(60f, -12.6f, 0f), new Vector3(140f, 0.2f, 180f), PetRoom.Mat("Lowland", Hex(0x9C5A3C)));
            low.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Object.DestroyImmediate(low.GetComponent<Collider>());
            var lake = PetRoom.Part(root, PrimitiveType.Cylinder, new Vector3(58f, -12.45f, 14f), new Vector3(34f, 0.02f, 20f), PetRoom.Mat("SaltLake", Hex(0xE7A9A0)));
            lake.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Object.DestroyImmediate(lake.GetComponent<Collider>());
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            var rng = new System.Random(5);
            // 遠方的平頂山（mesa），顏色偏淡，像隔著熱空氣
            foreach (var (x, z, w, hh) in new[] { (48f, -18f, 9f, 7f), (70f, 2f, 14f, 10f), (52f, 34f, 10f, 8f), (82f, 26f, 8f, 6f), (40f, 44f, 12f, 9f) })
            {
                var col = Color.Lerp(Hex(0xB0603E), Hex(0xE4B496), 0.45f);
                Cyl(v, c, tr, new Vector3(x, -12.5f, z), w * 0.55f, hh, col, 9, w * 0.42f);
                Cyl(v, c, tr, new Vector3(x, -12.5f + hh, z), w * 0.42f, 0.25f, col * 1.05f, 9, w * 0.4f);
            }
            for (int i = 0; i < c.Count; i++) { var k = c[i]; k.a = 1f; c[i] = k; }
            var go = PetGlade.MeshObject(root, "FarMesas", v, c, tr, propMat);
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ───────── 山洞口（使用者 2026-12-12：做個門口就好；工坊在山的肚子裡）─────────
        private static void BuildMouth(Transform root)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            var rng = new System.Random(9);
            float fy = MouthFloor;
            var o = new Vector3(MouthC.x, fy, MouthC.z);
            var r1 = Hex(0x7A3A26); var r2 = Hex(0x93492F); var r3 = Hex(0x5E2C1E);
            // 兩邊的門柱石：一顆一顆疊起來的大石頭
            foreach (float sd in new[] { -1f, 1f })
                for (int k = 0; k < 4; k++)
                {
                    var p = o + new Vector3(sd * (1.55f + (float)rng.NextDouble() * 0.25f), 0.45f + k * 0.75f, 0.3f + (float)rng.NextDouble() * 0.6f);
                    var size = new Vector3(0.75f, 0.55f, 0.95f) * (1f + (float)rng.NextDouble() * 0.35f);
                    Ellipsoid(v, c, tr, p, size, Color.Lerp(r1, r2, (float)rng.NextDouble()), 5, 8, r3, Quaternion.Euler(0f, (float)rng.NextDouble() * 60f, ((float)rng.NextDouble() - 0.5f) * 20f));
                }
            // 洞口上方：往外凸出來的大岩石（蓋住岩壁上挖開的地方）
            for (int k = 0; k < 9; k++)
            {
                float t = k / 8f;
                var p = o + new Vector3(Mathf.Lerp(-2.1f, 2.1f, t), 2.75f + Mathf.Sin(t * Mathf.PI) * 0.35f + (float)rng.NextDouble() * 0.3f, 0.35f + (float)rng.NextDouble() * 0.5f);
                Ellipsoid(v, c, tr, p, new Vector3(0.85f, 0.65f, 1.1f) * (1f + (float)rng.NextDouble() * 0.3f), Color.Lerp(r1, r2, (float)rng.NextDouble()), 5, 8, r3, Quaternion.Euler(((float)rng.NextDouble() - 0.5f) * 20f, (float)rng.NextDouble() * 90f, 0f));
            }
            for (int k = 0; k < 6; k++)
            {
                var p = o + new Vector3(Mathf.Lerp(-1.8f, 1.8f, k / 5f), 4.2f + (float)rng.NextDouble() * 1.4f, 1.1f + (float)rng.NextDouble() * 0.5f);
                Ellipsoid(v, c, tr, p, new Vector3(1.1f, 0.9f, 1.0f) * (1f + (float)rng.NextDouble() * 0.3f), Color.Lerp(r1, r2, (float)rng.NextDouble()), 5, 8, r3);
            }
            // 門框：兩根木柱＋一根橫樑（像礦坑的入口），樑上掛一串小陶片當風鈴
            var wood = Hex(0x5A3E2A); var wood2 = Hex(0x6E4C32);
            foreach (float sd in new[] { -0.82f, 0.82f })
                PetGlade.AddBox(v, c, tr, o + new Vector3(sd, 1.05f, 0.25f), new Vector3(0.2f, 2.1f, 0.2f), Quaternion.Euler(0f, 0f, sd * 2f), wood);
            PetGlade.AddBox(v, c, tr, o + new Vector3(0f, 2.15f, 0.25f), new Vector3(2.0f, 0.22f, 0.26f), Quaternion.identity, wood2);
            for (int k = 0; k < 5; k++)
            {
                var p = o + new Vector3(-0.4f + k * 0.2f, 1.85f - (k % 2) * 0.08f, 0.14f);
                PetGlade.AddBox(v, c, tr, p + Vector3.up * 0.13f, new Vector3(0.01f, 0.22f, 0.01f), Quaternion.identity, Hex(0x3A2A20));
                Cyl(v, c, tr, p - Vector3.up * 0.05f, 0.05f, 0.09f, Hex(0xC27A4E), 6, 0.035f);
            }
            // 門口：晾著的陶罐、一小堆柴（看得出是陶匠住的地方）
            foreach (var (x, z, s) in new[] { (-1.25f, -0.55f, 0.9f), (-1.0f, -1.05f, 0.65f), (1.35f, -0.7f, 1.05f), (1.1f, -0.25f, 0.6f) })
            {
                if (PetGame.VistaPreview) continue;
                var p = new Vector3(o.x + x, BaseHeight(o.x + x, o.z + z), o.z + z);
                Cyl(v, c, tr, p, 0.18f * s, 0.12f * s, Hex(0xA9583A), 9, 0.3f * s);
                Cyl(v, c, tr, p + Vector3.up * 0.12f * s, 0.3f * s, 0.28f * s, Hex(0xB86440), 9, 0.16f * s);
                Cyl(v, c, tr, p + Vector3.up * 0.4f * s, 0.16f * s, 0.1f * s, Hex(0xA9583A), 9, 0.2f * s);
            }
            for (int k = 0; k < 6; k++)
            {
                var p = new Vector3(o.x + 1.95f, BaseHeight(o.x + 1.95f, o.z - 0.4f) + 0.08f + (k / 3) * 0.14f, o.z - 0.75f + (k % 3) * 0.16f);
                PetGlade.AddBox(v, c, tr, p, new Vector3(0.7f, 0.12f, 0.12f), Quaternion.Euler(0f, 5f * k, 0f), Color.Lerp(wood, wood2, (float)rng.NextDouble()));
            }
            for (int i = 0; i < c.Count; i++) { var k = c[i]; k.a = 1f; c[i] = k; }
            var go = PetGlade.MeshObject(root, "CaveMouth", v, c, tr, propMat);
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            foreach (float sd in new[] { -1f, 1f }) PetArt.Solid(root, "MouthJamb", o + new Vector3(sd * 1.7f, 1.5f, 0.6f), new Vector3(0.9f, 3f, 1.6f));
        }
        // ───────── 植物、石頭 ─────────
        private static void Acacia(List<Vector3> v, List<Color> c, List<int> tr, Transform root, Vector3 p, float s, float yaw, System.Random rng)
        {
            int first=v.Count, index=tr.Count;
            var bark = Hex(0x4A3326); var leaf1 = Hex(0x5E6B2E); var leaf2 = Hex(0x7A8540); var under = Hex(0x3F4A22);
            var q = Quaternion.Euler(0f, yaw, 0f);
            float trunkH = 2.2f * s;
            var lean = q * new Vector3(0.5f, 0f, 0.15f) * s;
            var top = p + Vector3.up * trunkH + lean;
            Limb(v, c, tr, p, top, 0.17f * s, 0.11f * s, bark);
            // 主幹往上分成三到四根枝，撐起一片平平的樹冠
            float crownY = trunkH + 1.6f * s;
            int nb = 3 + rng.Next(2);
            var crownC = p + Vector3.up * crownY + lean * 1.3f;
            for (int i = 0; i < nb; i++)
            {
                float a = yaw * Mathf.Deg2Rad + i * Mathf.PI * 2f / nb + (float)rng.NextDouble() * 0.6f;
                var tip = crownC + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 1.5f * s + Vector3.down * 0.15f * s;
                Limb(v, c, tr, top, tip, 0.1f * s, 0.05f * s, bark);
            }
            // 平頂的樹冠：幾片扁扁的橢圓疊在一起，底面顏色比較深
            for (int i = 0; i < 5; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, d = i == 0 ? 0f : (0.9f + (float)rng.NextDouble() * 0.9f) * s;
                var cc = crownC + new Vector3(Mathf.Cos(a) * d, 0.1f * s + (float)rng.NextDouble() * 0.25f * s, Mathf.Sin(a) * d);
                float rr = (i == 0 ? 2.1f : 1.3f + (float)rng.NextDouble() * 0.5f) * s;
                Ellipsoid(v, c, tr, cc, new Vector3(rr, 0.42f * s, rr * 0.85f), Color.Lerp(leaf1, leaf2, (float)rng.NextDouble()), 4, 9, under);
            }
            // Shared sunlit crown tufts, independent of the placement RNG.
            for (int j=0; j<7; ++j)
            {
                float a = j*2.4f + yaw*Mathf.Deg2Rad;
                var offset = new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*(j*.235f*s);
                var high = crownC + offset + Vector3.up*((.75f-j*.044f)*s);
                Ellipsoid(v,c,tr,high,new Vector3(.92f,.42f,.81f)*s,
                    Color.Lerp(leaf2,Hex(0xAFB458),.8f-j*.10f),3,8,leaf1);
            }
            // Keep RNG consumption and collision consistent across both art passes.
            if (PetGame.PaintedPreview) {
                v.RemoveRange(first,v.Count-first);
                c.RemoveRange(first,c.Count-first);
                tr.RemoveRange(index,tr.Count-index);
            }
            PetArt.SolidCylinder(root, "AcaciaTrunk", p, 0.22f * s, trunkH);
        }

        private static void Baobab(List<Vector3> v, List<Color> c, List<int> tr, Transform root, Vector3 p, float s, System.Random rng)
        {
            int first = v.Count, index = tr.Count;
            var bark1 = Hex(0x8D7466); var bark2 = Hex(0x9E8676);
            // 像瓶子一樣的胖樹幹
            float h = 5.2f * s;
            Cyl(v, c, tr, p + Vector3.down * 0.2f, 1.25f * s, h * 0.45f, bark1, 12, 1.45f * s);
            Cyl(v, c, tr, p + Vector3.up * h * 0.45f, 1.45f * s, h * 0.35f, bark2, 12, 1.1f * s);
            Cyl(v, c, tr, p + Vector3.up * h * 0.8f, 1.1f * s, h * 0.2f, bark1, 12, 0.7f * s);
            // 頂上短短的枝，像樹根長在天上
            var top = p + Vector3.up * h;
            for (int i = 0; i < 7; i++)
            {
                float a = i * 0.9f + (float)rng.NextDouble() * 0.5f;
                var tip = top + new Vector3(Mathf.Cos(a) * 1.6f * s, (0.8f + (float)rng.NextDouble() * 0.7f) * s, Mathf.Sin(a) * 1.6f * s);
                Limb(v, c, tr, top - Vector3.up * 0.2f, tip, 0.22f * s, 0.07f * s, bark2);
                Ellipsoid(v, c, tr, tip + Vector3.up * 0.15f * s, new Vector3(0.7f, 0.35f, 0.7f) * s, Hex(0x6F7A36), 3, 7);
            }
            if (PetGame.PaintedPreview)
            {
                v.RemoveRange(first, v.Count - first);
                c.RemoveRange(first, c.Count - first);
                tr.RemoveRange(index, tr.Count - index);
            }
            PetArt.SolidCylinder(root, "BaobabTrunk", p, 1.3f * s, h);
        }

        private static void Mound(List<Vector3> v, List<Color> c, List<int> tr, Transform root, Vector3 p, float s, System.Random rng)
        {
            var m1 = Hex(0xB5532F); var m2 = Hex(0xC9683A); var m3 = Hex(0x9C4428);
            // 一根主塔＋幾根小尖塔，表面一圈一圈的
            Spire(v, c, tr, p, 0.75f * s, 2.8f * s, m1, m3, rng);
            for (int i = 0; i < 3; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                var q = OnGround(p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.6f * s, -0.05f);
                Spire(v, c, tr, q, (0.3f + (float)rng.NextDouble() * 0.2f) * s, (1.0f + (float)rng.NextDouble() * 1.0f) * s, m2, m3, rng);
            }
            PetArt.SolidCylinder(root, "MoundCol", p, 0.8f * s, 2.5f * s);
        }

        private static void Spire(List<Vector3> v, List<Color> c, List<int> tr, Vector3 p, float r, float h, Color a, Color b, System.Random rng)
        {
            int rings = 5;
            for (int i = 0; i < rings; i++)
            {
                float t0 = i / (float)rings, t1 = (i + 1) / (float)rings;
                float r0 = r * (1f - t0 * 0.8f), r1 = r * (1f - t1 * 0.8f);
                var off = new Vector3(((float)rng.NextDouble() - 0.5f) * 0.08f, 0f, ((float)rng.NextDouble() - 0.5f) * 0.08f) * r;
                Cyl(v, c, tr, p + Vector3.up * h * t0 + off * i, r0, h * (t1 - t0), Color.Lerp(a, b, (i % 2) * 0.5f + (float)rng.NextDouble() * 0.2f), 8, r1);
            }
            Cyl(v, c, tr, p + Vector3.up * h, r * 0.2f, r * 0.35f, a, 6, 0.01f);
        }

        private static void Kopje(List<Vector3> v, List<Color> c, List<int> tr, Transform root, Vector3 p, float s, System.Random rng)
        {
            var r1 = Hex(0xA5502F); var r2 = Hex(0xC06A42); var r3 = Hex(0x8A3F26);
            int n = 3 + rng.Next(3);
            for (int i = 0; i < n; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, d = i == 0 ? 0f : (0.6f + (float)rng.NextDouble() * 0.9f) * s;
                var size = new Vector3(1.2f + (float)rng.NextDouble(), 0.8f + (float)rng.NextDouble() * 0.9f, 1.0f + (float)rng.NextDouble()) * s * (i == 0 ? 1.3f : 0.8f);
                var q = OnGround(p + new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d), size.y * 0.35f);
                var rot = Quaternion.Euler(((float)rng.NextDouble() - 0.5f) * 14f, (float)rng.NextDouble() * 180f, ((float)rng.NextDouble() - 0.5f) * 14f);
                var bt = PetCozy.Load("RedBoulder0") != null ? PetCozy.Spawn("RedBoulder" + rng.Next(4), root, q - Vector3.up * size.y * 0.5f, 1f, rot.eulerAngles.y) : null;   // Blender 做的分層大石頭
                if (bt != null) bt.localScale = new Vector3(size.x * 0.95f, size.y * 1.55f, size.z * 0.95f);
                else Ellipsoid(v, c, tr, q, size * 0.55f, Color.Lerp(r1, r2, (float)rng.NextDouble()), 5, 7, r3, rot);
                if (i == 0) PetArt.Solid(root, "KopjeCol", q, size * 0.95f, rot.eulerAngles.y);
            }
        }

        private static void Rock(List<Vector3> v, List<Color> c, List<int> tr, Vector3 p, float s, System.Random rng, bool pebble = false)
        {
            var col = pebble ? Color.Lerp(Hex(0xA89484), Hex(0xC8B4A2), (float)rng.NextDouble()) : Color.Lerp(Hex(0x8A3F26), Hex(0xB65A38), (float)rng.NextDouble());
            var rot = Quaternion.Euler((float)rng.NextDouble() * 30f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 30f);
            Ellipsoid(v, c, tr, p + Vector3.up * s * 0.3f, new Vector3(s, s * 0.6f, s * 0.85f), col, 3, 6, col * 0.8f, rot);
        }

        private static void Shrub(List<Vector3> v, List<Color> c, List<int> tr, Vector3 p, float s, System.Random rng)
        {
            // 乾乾的荊棘灌木：一叢細枝，頂上一點點灰綠
            var twig = Hex(0x5C4030); var tip = Color.Lerp(Hex(0x7E7A48), Hex(0x9A8E58), (float)rng.NextDouble());
            int n = 6 + rng.Next(4);
            for (int i = 0; i < n; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                var end = p + new Vector3(Mathf.Cos(a) * 0.45f, 0.5f + (float)rng.NextDouble() * 0.5f, Mathf.Sin(a) * 0.45f) * s * 1.6f;
                Limb(v, c, tr, p, end, 0.025f, 0.012f, twig);
                if (rng.NextDouble() < 0.6) Ellipsoid(v, c, tr, end, Vector3.one * 0.12f * s * 1.6f, tip, 2, 5);
            }
        }

        // ───────── 乾河道的斷橋、聚落外圍 ─────────
        private static void BrokenBridge(List<Vector3> v, List<Color> c, List<int> tr, Transform root)
        {
            var wood = Hex(0x6A4A32); var wood2 = Hex(0x7E5A3C);
            var a = BridgeA; var b = BridgeB;
            var dir = (b - a).normalized; var side = Vector3.Cross(Vector3.up, dir);
            // 兩岸各剩一截，中間斷掉、掉在河底
            foreach (var (t0, t1) in new[] { (0f, 0.28f), (0.72f, 1f) })
            {
                for (float t = t0; t < t1; t += 0.05f)
                {
                    var p = Vector3.Lerp(a, b, t); float y = Mathf.Max(Height(p), Mathf.Lerp(Height(a), Height(b), t)) + 0.12f;
                    PetGlade.AddBox(v, c, tr, new Vector3(p.x, y, p.z), new Vector3(1.5f, 0.07f, 0.3f), Quaternion.LookRotation(side), (Mathf.RoundToInt(t * 40) % 2 == 0) ? wood : wood2);
                }
                foreach (float sd in new[] { -0.7f, 0.7f })
                {
                    var p = Vector3.Lerp(a, b, t0 + 0.02f) + side * sd;
                    Cyl(v, c, tr, OnGround(p, -0.3f), 0.08f, 1.3f, wood, 6);
                }
            }
            for (int i = 0; i < 4; i++)
            {
                var p = Vector3.Lerp(a, b, 0.4f + i * 0.06f) + side * (i % 2 == 0 ? 0.3f : -0.4f);
                PetGlade.AddBox(v, c, tr, OnGround(p, 0.05f), new Vector3(1.4f, 0.07f, 0.3f), Quaternion.LookRotation(side) * Quaternion.Euler(0f, i * 23f, 8f), wood);
            }
        }

        private static void Village(List<Vector3> v, List<Color> c, List<int> tr, Transform root, System.Random rng)
        {
            var ctr = OnGround(VillageC);
            var wall = Hex(0xA9583A); var white = Hex(0xEFE3CF); var black = Hex(0x2B2420); var thatch = Hex(0xC9A35A); var thatch2 = Hex(0xB08A45);
            // 荊棘圍籬：一圈亂亂的乾枝（西邊留一個入口）
            for (float a = 0f; a < Mathf.PI * 2f; a += 0.09f)
            {
                if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 200f)) < 14f) continue;
                var p = OnGround(ctr + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * VillageR);
                if (PetPhys.FlatDist(p, ShelterC) < 4.4f) continue;
                Shrub(v, c, tr, p, 0.55f + (float)rng.NextDouble() * 0.2f, rng);
            }
            // 長影族的遮棚屋（獨立模型）＋碰撞：六根柱子、中柱、睡台、大陶甕
            var sp = OnGround(ShelterC, -0.04f);
            var shelter = PetCozy.Spawn("LongShadowShelter", root, sp, 1f, ShelterYaw);
            var sq = Quaternion.Euler(0f, ShelterYaw, 0f);
            for (int i = 0; i < 6; i++)
            {
                float a = (90f + 60f * i) * Mathf.Deg2Rad;
                PetArt.SolidCylinder(root, "ShelterPole", sp + sq * new Vector3(2.9f * Mathf.Cos(a), 0f, -2.9f * Mathf.Sin(a)), 0.16f, 3.6f);   // Blender (x,y) → Unity (x,-z)
            }
            PetArt.SolidCylinder(root, "ShelterPole", sp, 0.2f, 5f);
            PetArt.Solid(root, "ShelterBed", sp + sq * new Vector3(0f, 0.3f, -1.85f), new Vector3(2.6f, 0.6f, 1.1f), ShelterYaw);
            foreach (var (x, y, s) in new[] { (-2.0f, -0.6f, 1.0f), (-2.3f, 0.3f, 0.8f), (2.1f, 0.4f, 0.9f) })
                PetArt.SolidCylinder(root, "ShelterJar", sp + sq * new Vector3(x, 0f, -y), 0.55f * s, 1.1f * s);
            if (shelter == null)   // 沒有模型時的退路：簡單的木架＋布頂
                Cyl(v, c, tr, sp + Vector3.up * 3.4f, 3.6f, 1.6f, Hex(0x9C4A32), 6, 0.05f);
            // 中間：牲口欄（照平背牛的尺寸，主角從欄杆下面鑽得過去）
            var pen = ctr + new Vector3(2.6f, 0f, -2.6f);
            for (float a = 0f; a < Mathf.PI * 2f; a += 0.4f)
            {
                if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 200f)) < 18f) continue;
                var p = OnGround(pen + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 2.1f);
                Cyl(v, c, tr, p, 0.08f, 1.5f, Hex(0x6A4A32), 5);
                var q = OnGround(pen + new Vector3(Mathf.Cos(a + 0.4f), 0f, Mathf.Sin(a + 0.4f)) * 2.1f);
                if (Mathf.Abs(Mathf.DeltaAngle((a + 0.4f) * Mathf.Rad2Deg, 200f)) >= 18f)
                {
                    var mid = (p + q) * 0.5f; var dir = q - p;
                    PetGlade.AddBox(v, c, tr, mid + Vector3.up * 1.35f, new Vector3(0.07f, 0.08f, dir.magnitude + 0.1f), Quaternion.LookRotation(dir), Hex(0x7A5A3E));
                    PetGlade.AddBox(v, c, tr, mid + Vector3.up * 0.85f, new Vector3(0.06f, 0.07f, dir.magnitude + 0.1f), Quaternion.LookRotation(dir), Hex(0x7A5A3E));
                }
            }
        }

        // ───────── 草 ─────────
        private static void BuildGrass(Transform root, System.Random rng)
        {
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var cols = new List<Color>(); var tris = new List<int>();
            var gBase = Hex(0x8C6A2E); var tip1 = Hex(0xD8B25A); var tip2 = Hex(0xE8CC80); var tip3 = Hex(0xB9A04A);
            int tufts = 0;
            for (int tries = 0; tries < 80000 && tufts < 12000; tries++)
            {
                var p = new Vector3(-HalfW + (float)rng.NextDouble() * (EastEdge + HalfW), 0f, -HalfD + (float)rng.NextDouble() * HalfD * 2f);
                if (!Inside(p, 0.5f, true) || PetMural.Busy(p)) continue;   // 壁畫谷裡也長草（壁畫前、坑邊除外）
                float clump = Mathf.PerlinNoise(p.x * 0.11f + 40f, p.z * 0.11f + 40f);
                if (clump < 0.45f + (float)rng.NextDouble() * 0.12f) continue;
                if (TrailDist(p) < 1.1f || RiverDist(p) < 2.6f || Slope(p) > 0.5f) continue;
                if (PetPhys.FlatDist(p, MouthC) < 3.5f || PetPhys.FlatDist(p, VillageC) < VillageR - 0.5f) continue;
                p.y = Height(p);
                tufts++;
                int blades = 8 + rng.Next(6);
                for (int b = 0; b < blades; b++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                    var side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.035f;
                    var off = new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * 0.4f;
                    float hgt = 0.16f + (float)rng.NextDouble() * 0.24f;
                    var lean = new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * 0.14f;
                    float pick = (float)rng.NextDouble();
                    var tip = pick < 0.45f ? tip1 : pick < 0.8f ? tip2 : tip3;
                    int i0 = verts.Count;
                    verts.Add(p + off - side); verts.Add(p + off + side); verts.Add(p + off + lean + Vector3.up * hgt);
                    uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(1f, 0f)); uvs.Add(new Vector2(0.5f, 1f));
                    cols.Add(gBase); cols.Add(gBase); cols.Add(tip);
                    tris.Add(i0); tris.Add(i0 + 2); tris.Add(i0 + 1);
                }
            }
            var mesh = new Mesh { name = "RedEarthGrass", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetColors(cols); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject("Grass");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r2 = go.AddComponent<MeshRenderer>();
            var sh = Shader.Find("PetProto/CozyGrass");
            r2.sharedMaterial = sh != null ? new Material(sh) { name = "RedEarthGrass" } : PetArt.GrassMat(gBase, tip1);
            r2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ───────── 小工具：圓柱、橢圓球、樹枝 ─────────
        private static void Cyl(List<Vector3> v, List<Color> c, List<int> tr, Vector3 bottom, float r, float h, Color col, int sides = 10, float rTop = -1f)
        {
            if (rTop < 0f) rTop = r;
            int i0 = v.Count;
            for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v.Add(bottom + d * r); v.Add(bottom + d * rTop + Vector3.up * h);
                c.Add(col * 0.88f); c.Add(col);
            }
            for (int i = 0; i < sides; i++)
            {
                int a = i0 + i * 2;
                tr.Add(a); tr.Add(a + 1); tr.Add(a + 2);
                tr.Add(a + 2); tr.Add(a + 1); tr.Add(a + 3);
            }
            // 頂蓋
            int ct = v.Count; v.Add(bottom + Vector3.up * h); c.Add(col);
            for (int i = 0; i < sides; i++) { tr.Add(ct); tr.Add(i0 + (i + 1) * 2 + 1); tr.Add(i0 + i * 2 + 1); }
        }

        private static void Ellipsoid(List<Vector3> v, List<Color> c, List<int> tr, Vector3 center, Vector3 radii, Color col, int lat, int lon, Color? bottom = null, Quaternion? rot = null)
        {
            var q = rot ?? Quaternion.identity;
            var low = bottom ?? col * 0.82f;
            int i0 = v.Count;
            for (int i = 0; i <= lat; i++)
            {
                float t = i / (float)lat, phi = Mathf.Lerp(-Mathf.PI / 2f, Mathf.PI / 2f, t);
                for (int j = 0; j <= lon; j++)
                {
                    float th = j * Mathf.PI * 2f / lon;
                    var d = new Vector3(Mathf.Cos(phi) * Mathf.Cos(th) * radii.x, Mathf.Sin(phi) * radii.y, Mathf.Cos(phi) * Mathf.Sin(th) * radii.z);
                    v.Add(center + q * d);
                    c.Add(Color.Lerp(low, col, Mathf.SmoothStep(0f, 1f, t * 1.3f)));
                }
            }
            for (int i = 0; i < lat; i++)
                for (int j = 0; j < lon; j++)
                {
                    int a = i0 + i * (lon + 1) + j, b = a + lon + 1;
                    tr.Add(a); tr.Add(b); tr.Add(a + 1);
                    tr.Add(a + 1); tr.Add(b); tr.Add(b + 1);
                }
        }

        private static void Limb(List<Vector3> v, List<Color> c, List<int> tr, Vector3 a, Vector3 b, float r0, float r1, Color col)
        {
            var d = b - a; float len = d.magnitude;
            if (len < 1e-4f) return;
            var q = Quaternion.FromToRotation(Vector3.up, d / len);
            const int sides = 6;
            int i0 = v.Count;
            for (int i = 0; i <= sides; i++)
            {
                float ang = i * Mathf.PI * 2f / sides;
                var o = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                v.Add(a + q * (o * r0)); v.Add(b + q * (o * r1));
                c.Add(col * 0.85f); c.Add(col);
            }
            for (int i = 0; i < sides; i++)
            {
                int k = i0 + i * 2;
                tr.Add(k); tr.Add(k + 1); tr.Add(k + 2);
                tr.Add(k + 2); tr.Add(k + 1); tr.Add(k + 3);
            }
        }
    }
}
