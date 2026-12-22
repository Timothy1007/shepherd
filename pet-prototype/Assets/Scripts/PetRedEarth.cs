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
    public static partial class PetRedEarth
    {
        public const float HalfW = 30f, HalfD = 24f;
        /// <summary>山洞口（使用者 2026-12-12：工坊在山裡面，出來只看到山的口，後面是一整座大山）。口朝南；山洞往北鑽進山裡。</summary>
        public static Vector3 MouthC => new Vector3(-22f, 0f, 11f) + WestShift;   // V4.2 灰盒整組往西搬（PetRedEarth.WestV42.cs）
        /// <summary>山洞地板的高度（＝洞口外高台的高度）。</summary>
        public static float MouthFloor => BaseHeight(MouthC.x, MouthC.z - 1.5f);
        /// <summary>從管道深處（北）到洞口外（南）的路線，跟工坊那頭的管道接起來。</summary>
        public static Vector3[] TunnelPath => new[] { new Vector3(MouthC.x, MouthFloor, MouthC.z + 10f), new Vector3(MouthC.x, MouthFloor, MouthC.z - 3f) };
        public const float TunnelDuctEnd = 5.55f, TunnelMouthS = 10f, TunnelStartS = 4.5f;
        public static Vector3 StartPos => new Vector3(MouthC.x, MouthFloor, MouthC.z + 10f - TunnelStartS);
        public static Vector3 VillageC => WestV42 ? V42VillageC : new Vector3(18.4f, 0f, 9.5f);   // V4.2 灰盒：村口往東南搬（河彎鼓到舊村子）
        public const float VillageR = 6.2f;
        /// <summary>長影族的遮棚屋（Blender 模型 LongShadowShelter）的位置和朝向（開口朝向聚落中間）。</summary>
        public static Vector3 ShelterC => VillageC + new Vector3(-1.2f, 0f, 2.4f);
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
        // 腳下的小路（顏色比較淺、被踩實的紅土）：山洞口 → 兩段坡道 → 河邊 → 渡口 → 對岸聚落。
        private static readonly Vector2[] Trail = { new Vector2(-22f, 9.6f), new Vector2(-23f, 8.2f), RampA0, RampA1, new Vector2(-16.5f, 2.2f), RampB0, RampB1, new Vector2(2f, -2.4f), new Vector2(6.4f, -3.4f), new Vector2(15.2f, -1.2f), new Vector2(VillageC.x - 4f, VillageC.z - 3f) };
        public static Vector3 Waystone => OnGround(Westward(new Vector3(-19,0,-12.4f)));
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
        // ── 顏色（設計文件第 3 節）──
        private static readonly Color Earth1 = Hex(0xA8503A), Earth2 = Hex(0x86412E), EarthLit = Hex(0xD9774A), Path1 = Hex(0xC9774A), Path2 = Hex(0xD68A58);
        private static readonly Color DryGrass = Hex(0xA8863F), Bed1 = Hex(0xC66B43), Bed2 = Hex(0xA84D30);
        private static readonly Color Strata1 = Hex(0x9A4A30), Strata2 = Hex(0xC2683E), Strata3 = Hex(0x7A3420), StrataPale = Hex(0xD9A07A);
        internal static Color Hex(int h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);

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
            // xs：01/02 高台的座標。V4.2 灰盒把整組往西搬 40 m，高台、大山、西崖都照舊算，只是錯開；正式版 xs＝x。
            float xs = x - WestShift.x;
            float r = R(xs, z);
            if (WestV42) r = Mathf.Lerp(r, Mathf.Min(r, 8f), Smooth(-6f, -2f, xs));   // 高台東邊空出來的地方是平地（不要長出中台）
            // 洞口前留一塊平平的高台（站得住、看得到下面的高原）
            float land = 1f - Smooth(5f, 7.5f, Vector2.Distance(new Vector2(x, z), new Vector2(MouthC.x + 1f, MouthC.z - 4.5f)));
            r = Mathf.Max(r, Mathf.Lerp(r, 21f, land));
            float shoulder = PetGame.PaintedPreview ? .58f : .35f;
            float h = Rise * Smooth(Mid - shoulder, Mid + shoulder, r) + Rise * Smooth(Mesa - shoulder, Mesa + shoulder, r);
            if (PetGame.VistaPreview && xs < -5 && z > -12)
            {
                float grain = Mathf.PerlinNoise(xs*.38f+22,z*.38f+41)-.5f;
                float high = Mathf.Min(-15.85f-xs,z-3.3f)+grain*.7f;
                float middle = Mathf.Min(-12.5f-xs,z+7.65f)+grain;
                float shelf = 4.85f*Smooth(-.85f,.85f,middle)+5.45f*Smooth(-.85f,.85f,high);
                h = Mathf.Lerp(h,shelf,Smooth(-5,-8,xs)*Smooth(-12,-9,z));
            }
            h += (Mathf.PerlinNoise(x * 0.18f + 30f, z * 0.18f + 30f) - 0.5f) * 0.3f;   // 平地上的小起伏
            // 壁畫謎題那一塊整平（顏料坑、水窪、小島都要平的）
            float pz = 1f - Smooth(PetMural.FlatR, PetMural.FlatR + 1.5f, Vector2.Distance(new Vector2(x, z), PetMural.ZoneC));
            h = Mathf.Lerp(h, 0f, pz);
            h = WestV42 ? V42Reshape(x, z, h) : Mathf.Max(h, MuralRidge(x, z));   // 壁畫谷西邊的山脊（V4.2 灰盒拆掉，改成岩片和草丘）
            // 乾河道
            float d = BedDistance(x, z);
            h -= 1.25f * (1f - Smooth(1.3f, 2.9f, d));
            // 邊界：北邊是裂谷高牆、西邊和南邊是比較矮的崖、東邊是高原的斷崖邊（往下掉到遠方的低地）
            float n = Mathf.PerlinNoise(x * 0.15f + 70f, z * 0.15f + 70f) * 2f;
            float northWall = 8.5f * Smooth(19.5f, 23.5f, z + n);
            h += WestV42 ? V42NorthWall(x, z, northWall) : northWall;
            h += 4.5f * Smooth(-26.5f, -29.5f, xs - n);
            float south = WestV42 ? V42SouthRim(x, z, n) : 2.5f * Smooth(-20.5f, -23.5f, z - n);
            if (PetGame.PaintedPreview)
            {
                // Cut the downstream channel through the rim, below StreamY.
                south *= Smooth(1.9f, 4.5f, d);
                float bed = Smooth(-6f, -9f, z) * (1f - Smooth(1.35f, 2.7f, d));
                h = Mathf.Lerp(h, -1.31f + .055f * Mathf.PerlinNoise(x, z), bed);
            }
            h += south;
            float rim = PetRiver.EastRim(z);
            // Erosion belongs outside the guard so the last walkable strip stays level.
            float guard = Smooth(-20.5f, -19f, z) * Smooth(4f, 3f, z);
            float erosion = n * .6f * Mathf.Lerp(1, Smooth(rim, rim + 1f, x), guard);
            h -= 12f * Smooth(rim + 0.3f, rim + 2.2f, x + erosion);
            // 大山（西北）：洞口那一排先是一面 7 m 多的岩壁，再往北一路長高到 30 m 左右，往東慢慢收掉、接到裂谷的高牆
            float u = MouthC.z - z, lat = 1f - Smooth(-6f, 6f, xs);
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
                // 使用者 2026-12-17：主路外往南下去的那條坡道拿掉，那裡變回斷崖，玩家要下去就直接跳。
                var opening = OpeningTrail;
                h=Ramp(h,new Vector2(x,z),opening[4],opening[5]);
                h=Ramp(h,new Vector2(x,z),opening[6],opening[7]);
            }
            else
            {
                h = Ramp(h, new Vector2(x, z), RampA0, RampA1);
                h = Ramp(h, new Vector2(x, z), RampB0, RampB1);
            }
            if (WestV42) h = V42EastRamps(h, new Vector2(x, z));   // 灰盒東岸：村口 → 中台 → 高台主村
            h = PetRiver.Carve(x, z, h);   // 逆流河、渡口與瀑潭共用地形
            if (!WestV42) return h;
            h = V42TerraceToTheRiver(x, z, h);
            // V4.3：暮星花窪和谷口乾河床最後才挖（主路整平、河岸補崖都會把低於 0 的地方墊回 0）
            if (WestV44) return Relief44(x, z, V43Reshape(x, z, h));
            return WestV43 ? V43Reshape(x, z, h) - V42DryWash(x, z) : h;
        }
        public static float Height(Vector3 p) => Height(p.x, p.z);
        public static Vector3 OnGround(Vector3 p, float lift = 0f) => new Vector3(p.x, Height(p.x, p.z) + lift, p.z);

        // 坡道不要是一條筆直、等寬的帶子（使用者 2026-12-17）：中線左右微彎、寬窄稍微變，兩端不動（接點和走法不變）。
        // Editor/CliffPathAnchors 用同樣的兩個函式把岩壁和路緣石貼在彎過的邊上。
        public static float RampWobble(Vector2 a, float t) => 0.55f * Mathf.Sin(t * 5.2f + a.x * 1.3f) * Mathf.Sin(Mathf.PI * t);
        public static float RampHalfWidth(Vector2 a, float t) => RampHalfW * (1f + 0.12f * Mathf.Sin(t * 7.3f + a.y));
        /// <summary>The ramps Height() uses in vista mode, top end first; the painted path and cliff dressing follow them.</summary>
        public static Vector2[] VistaRamps => new[] { OpeningTrail[4], OpeningTrail[5], OpeningTrail[6], OpeningTrail[7] };

        private static float Ramp(float h, Vector2 p, Vector2 a, Vector2 b)
        {
            SegDist(p, a, b, out float t);
            if (t <= 0f || t >= 1f) return h;
            var ab = b - a;
            var across = new Vector2(-ab.y, ab.x).normalized;
            float d = Mathf.Abs(Vector2.Dot(p - a, across) - RampWobble(a, t)), half = RampHalfWidth(a, t);
            // The first ramp runs beside the western rim. Fill the slot all the way to
            // the rising rock face, including the part hidden by the foreground ledge.
            bool mountain = WestV44 && a == V42Trail[4] && Vector2.Dot(p - a, across) < RampWobble(a, t);
            if (d > half + (mountain ? 5f : .8f)) return h;
            float ha = BaseHeight(a.x, a.y), hb = BaseHeight(b.x, b.y);
            float on = Mathf.Lerp(ha, hb, Mathf.SmoothStep(0f, 1f, t));
            if (mountain && d > half)
            {
                float shoulder = d - half;
                float bank = on + .32f * Smooth(.4f, 2.4f, shoulder) * Mathf.Sin(Mathf.PI * t);
                h = Mathf.Max(h, Mathf.Lerp(bank, h, Smooth(3.5f, 5f, shoulder)));
            }
            float k = 1f - Smooth(half, half + 0.8f, d);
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
        public static float TrailDist(Vector3 p) => PolyDist(new Vector2(p.x, p.z), ActiveTrail);
        private static bool Inside(Vector3 p, float pad, bool mural = false) => p.x > -WestReach + pad && p.x < EastReach - pad && p.z > -SouthReachAt(p.x) + pad && p.z < HalfD - 4f - pad && !(p.x < 6f + WestShift.x && p.z > MouthC.z + 0.4f - pad) && (mural || PetMural.Dist(p) > PetMural.ClearR + pad) && !PetRiver.NearTrench(p, pad);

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
            PetRiver.GuardEastRim(root, h);
            PetArt.Solid(root, "EdgeW", new Vector3(-WestReach - 0.5f, 2f, (HalfD - SouthReach) / 2f), new Vector3(1f, h, HalfD + SouthReach + 8f));
            float northW = -WestReach - 4f, northE = EastReach + 4f;
            PetArt.Solid(root, "EdgeN", new Vector3((northW + northE) * 0.5f, 7f, 50f), new Vector3(northE - northW, 30f, 1f));
            if (WestV42) V42SouthWall(root, h);
            else PetArt.Solid(root, "EdgeS", new Vector3(0f, 2f, -SouthReach + 1.5f), new Vector3(HalfW * 2f + 8f, h, 1f));

            if(PetGame.VistaPreview)
            {
                // Guard only the abrupt drop. The open end at the camp leads to the winding trail.
                PetArt.Solid(root,"OverlookLip",Westward(new Vector3(-16.55f,10.55f,7.5f)),new Vector3(.22f,3,7.85f));
                PetArt.Solid(root,"OverlookReturn",Westward(new Vector3(-19.15f,10.55f,3.91f)),new Vector3(5.4f,3,.22f));
            }
            var ground = BuildGround(root);
            BuildDistance(root);
            BuildMouth(root);
            // 大山腳下擋起來（山坡不陡、會被走上去）；洞口留一個缺口。走出洞口以後洞口會擋住（要回去按 E）
            float fy = MouthFloor;
            PetArt.Solid(root, "MountainFootW", new Vector3((-WestReach - 1f + MouthC.x - 1.2f) / 2f, fy + 2f, MouthC.z + 0.9f), new Vector3(MouthC.x - 1.2f + WestReach + 1f, 8f, 0.5f));
            float footEast = 3f + WestShift.x;   // 東端停在深溝的西岸前（灰盒：停在高台東緣，再過去是長崖）
            PetArt.Solid(root, "MountainFootE", new Vector3((MouthC.x + 1.2f + footEast) / 2f, 2f, MouthC.z + 0.9f), new Vector3(footEast - MouthC.x - 1.2f, 16f, 0.5f));
            var mb = PetArt.Solid(root, "MouthBlock", new Vector3(MouthC.x, fy + 1.2f, MouthC.z - 0.15f), new Vector3(2.6f, 2.4f, 0.3f));
            mb.GetComponent<Collider>().enabled = false;
            PetTunnel.Build(root, new[]
            {
                new PetTunnel.Seg { A = new Vector3(MouthC.x, fy, MouthC.z + 14f), B = new Vector3(MouthC.x, fy, MouthC.z + 10f - TunnelDuctEnd), W = 1.12f, H = 1.55f, CapA = true },
                new PetTunnel.Seg { A = new Vector3(MouthC.x, fy, MouthC.z + 10f - TunnelDuctEnd), B = new Vector3(MouthC.x, fy, MouthC.z - 0.8f), W = 2f, H = 2.25f },
            });

            PetMural.Build(root, propMat);   // 第一個顏色謎題：褪色的壁畫
            if (PetGame.VistaPreview) BuildCrevice(root);   // 02 斷崖小徑的小副本（PetRedEarth.Crevice.cs）
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            MuralEco(v, c, tr, root, rng);
            // Independent seed keeps the rest of the map stable.
            var grove = new System.Random(1826);
            var valleyTrees = PetGame.PaintedPreview
                ? new[] { (-1.65f,-5.1f,.54f), (17.8f,-12.6f,.56f), (3.05f,-19.35f,.62f) }
                : new[] { (-1.65f,-5.1f,.54f), (7.55f,-13.65f,.72f), (4.8f,-20.3f,.62f) };
            if (WestV42) valleyTrees[0] = (V42ValleyTree.x, V42ValleyTree.y, valleyTrees[0].Item3);
            foreach (var (x, z, scale) in valleyTrees)
                if (!(WestV43 && x == V42ValleyTree.x && z == V42ValleyTree.y))   // V4.3：這一點換成遠古樹的灰盒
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
            var plains = WestV42 ? V42Acacias : PetGame.VistaPreview ? new[] {
                (-26.7f,9.5f,.42f),(-26.1f,-6.8f,.74f),(-25.1f,-8.9f,.52f),
                (-15.6f,2.2f,.86f),   // (-18.7,1.1)、(-16.9,1.45) 拿掉：樹冠會從鏡頭那邊蓋住小副本的岩縫（PetRedEarth.Crevice.cs）
                (-8.8f,-6.8f,.57f),(-16.1f,-14.3f,.78f),(-17.6f,-16.6f,.5f),
                (3.45f,.65f,.7f),(-6f,7.4f,.64f),(25.9f,-11.4f,.96f),(21.4f,-10.2f,.5f),
                (21f,1f,.85f),(14.4f,15.4f,.69f),(19.6f,16.9f,.93f),(19.1f,-16.7f,.8f)
            } : new[] { (-9f, -6f, 1.0f), (3.6f, -0.1f, 1.15f), (-1f, 6f, 0.9f), (-12f, 3f, 1.05f), (25.9f, -11.4f, .96f), (21f, 1f, 0.85f), (-3f, -14f, 1.1f), (15f, 15f, 0.95f), (-17f, -3f, 0.9f), (-25f, 3.5f, 0.8f) };
            foreach (var (x,z,s) in plains)
            {
                var p = OnGround(new Vector3(x, 0f, z));
                if (Slope(p) > 0.5f || PetMural.Dist(p) < PetMural.ClearR) continue;   // 斷崖邊、壁畫區不種
                Acacia(v, c, tr, root, p, s, (float)rng.NextDouble() * 360f, rng);
                acacias.Add(p);
            }
            // ── 猴麵包樹（地標）──
            Baobab(v, c, tr, root, OnGround(WestV42 ? V42Baobab : new Vector3(-1.6f, 0f, PetGame.VistaPreview ? 4.65f : 2.8f)), PetGame.VistaPreview ? 1.34f : 1f, rng);   // 主路北邊（不在鏡頭那一側，不會擋住角色）
            Baobab(v, c, tr, root, OnGround(WestV42 ? V42SmallBaobab : new Vector3(-13f, 0f, -16.5f)), 0.8f, rng);
            // ── 白蟻丘 ──
            foreach (var (x, z, s) in new[] { (0f, -9.5f, 1.0f), (-7.5f, 2.5f, 0.75f), (4.4f, 2.4f, 1.25f), (-13f, -6f, 0.9f), (18.5f, -14f, 0.8f), (3.5f, -16f, 0.7f) })
                if ((!PetGame.VistaPreview || TrailDist(new Vector3(x,0,z))>2.4f) && Slope(OnGround(new Vector3(x, 0f, z))) < 0.5f && PetMural.Dist(new Vector3(x, 0f, z)) > PetMural.ClearR) Mound(v, c, tr, root, OnGround(new Vector3(x, 0f, z), -0.05f), s, rng);
            // ── 紅砂岩的大石頭堆（kopje）──
            foreach (var (x, z, s) in new[] { (-11f, -11f, 1.0f), (8.5f, -14f, 0.8f), (-2f, 9f, 1.2f), (13f, 8f, 0.7f), (-20f, -8f, 1.1f), (23.6f, -13.7f, 0.72f) })
                if ((!PetGame.VistaPreview || TrailDist(new Vector3(x,0,z))>2.4f) && Slope(OnGround(new Vector3(x, 0f, z))) < 0.5f && PetMural.Dist(new Vector3(x, 0f, z)) > PetMural.ClearR + 1f) Kopje(v, c, tr, root, OnGround(new Vector3(x, 0f, z), -0.15f), s, rng);
            // ── 斷崖腳下的碎石、乾灌木 ──
            for (int i = 0; i < 260; i++)
            {
                var p = new Vector3(-WestReach + (float)rng.NextDouble() * (EastReach + WestReach), 0f, -SouthReach + (float)rng.NextDouble() * (HalfD + SouthReach));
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
            if (WestV42) V42Build(root);
            if (WestV43) V43Build(root);
            Mesh(root, "RedEarthProps", v, c, tr);
            RockModels(root);
            SpringBearer.Spawn(root);
            if (!PetGame.PaintedPreview) BuildGrass(root, ground);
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
    }
}
