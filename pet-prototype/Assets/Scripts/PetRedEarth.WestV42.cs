using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 西部 V4.2（docs/design/WEST_V42_HANDOFF.md）：2026-12-22 起正式場景使用（連同 V4.3、V4.4，見 UseLatestWest）。
    /// 第二輪（使用者 2026-12-21：第一輪只是左右對調，要真的擴大重建）：照六層構圖的比例，
    /// 河、渡口、造筏灘、村子剛好落在現在的位置，所以把工坊洞口、兩段坡道、守火窟整組往西搬 40 m，
    /// 中間空出來的地方重做成「麵包樹草坡 → 面向鏡頭的長崖和壁畫谷 → 沿崖腳到渡口」，南邊是一整片河灣草地。
    /// </summary>
    public static partial class PetRedEarth
    {
        /// <summary>
        /// 正式場景用的西部：V4.2 的佈局、V4.3 的折谷和 V4.4 的地貌疊在一起。由場景元件 PaintedWorld 開關。
        /// 預設關著，是為了讓測試能一層一層比對；離開場景要關回來（地形快取看這三個旗標）。
        /// </summary>
        public static void UseLatestWest(bool on) { WestV42 = on; WestV43 = on; WestV44 = on; }

        /// <summary>V4.2 佈局。正式場景請用 UseLatestWest，不要單獨打開。</summary>
        public static bool WestV42 { get; set; }

        // ───────── 往西搬的那一組（01 洞口、02 斷崖小徑、守火窟、出洞過場）─────────
        // 40 m：坡道 B 底到壁畫谷口有 30 m 的草坡，到壁畫前約 43 m；再多鏡頭的西邊會露出地圖外。
        public const float V42WestShift = 40f;
        /// <summary>01/02 那一組要加上的位移（正式版是 0）。洞口、坡道、守火窟、火堆、寶箱都用它。</summary>
        public static Vector3 WestShift => WestV42 ? new Vector3(-V42WestShift, 0f, 0f) : Vector3.zero;
        /// <summary>地圖西邊可以走到的距離（看不見的牆、鏡頭靠邊、地面網格、撒東西都用這個）。</summary>
        public static float WestReach => HalfW + (WestV42 ? V42WestShift : 0f);
        /// <summary>舊的 01/02 座標搬到灰盒的位置。</summary>
        public static Vector3 Westward(Vector3 p) => p + WestShift;
        public static Vector3 Westward(float x, float z) => new Vector3(x, 0f, z) + WestShift;

        // ───────── 南界 ─────────
        // 南邊的低崖斜著走：西邊靠洞口那頭比較北，河灣那頭推到 z −26.5（河道大約到 z −31 結束，再往南會從河尾繞到東岸）。
        // 鏡頭從西南看，南界是畫面最前面，只能是低岩和草坡（構圖第 6 層「前景低岩與草坡」）。
        private static readonly Vector2[] V42SouthLine =
        {
            new Vector2(-80f, -14f), new Vector2(-56f, -15f), new Vector2(-44f, -17.5f), new Vector2(-30f, -21f),
            new Vector2(-14f, -25.5f), new Vector2(0f, -26.5f), new Vector2(40f, -26.5f)
        };
        /// <summary>南邊崖腳的 z（崖腳往南 3 m 是崖頂，再 2 m 是看不見的牆）。正式版是一直線。</summary>
        public static float SouthLimit(float x)
        {
            if (!WestV42) return -HalfD + 3.5f;
            for (int i = 0; i + 1 < V42SouthLine.Length; i++)
                if (x <= V42SouthLine[i + 1].x)
                    return Mathf.Lerp(V42SouthLine[i].y, V42SouthLine[i + 1].y, Mathf.InverseLerp(V42SouthLine[i].x, V42SouthLine[i + 1].x, x));
            return V42SouthLine[V42SouthLine.Length - 1].y;
        }
        /// <summary>地圖南邊最遠可以走到哪（撒東西的範圍、地面網格用）。</summary>
        public static float SouthReach => WestV42 ? 26.5f + 2f : HalfD;
        /// <summary>某個 x 的南邊可以走到哪（正數，跟 SouthReach 同義）：崖腳往南 3.5 m。</summary>
        public static float SouthReachAt(float x) => WestV42 ? -SouthLimit(x) + 3.5f : HalfD;
        public static Vector2[] V42SouthEdge => V42SouthLine;
        private static float V42SouthRim(float x, float z, float n) { float foot = SouthLimit(x); return 2.5f * Smooth(foot, foot - 3f, z - n); }

        // ───────── 長崖（壁畫那道）─────────
        // 構圖的長崖在畫面中間橫著走：從洞口那排大山往東南一路接到渡口北邊的河岸，崖面朝西南（正對鏡頭，不會擋到崖腳的人）。
        // 崖頂 6.5 m；主路在崖腳西南 4～5 m 走。第三輪中段往西南推了 5～7 m，崖才夠厚、挖得下一條 13 m 的谷口走廊。
        private static readonly Vector2[] V42CliffLine =
        {
            new Vector2(-49f, 13f), new Vector2(-38f, 15f), new Vector2(-30f, 13f), new Vector2(-22f, 7.5f),
            new Vector2(-14f, 3f), new Vector2(-6f, 1f), new Vector2(3f, 0.5f), new Vector2(7f, -1.5f)
        };
        private const float V42CliffTop = 6.5f;
        public static Vector2[] V42Cliff => V42CliffLine;

        // ───────── 壁畫谷（第三輪：穿進長崖的深谷）─────────
        // 使用者 2026-12-21：谷要像一條真的谷。谷口走廊 → 壁畫廣場（平地解謎）→ 解完才開的斜坡 → 壁畫上方的望台，望下去是河的峽谷。
        // 整條谷筆直朝東北（畫面上方）：鏡頭從西南沿著谷看進去，兩側岩壁只在角色左右，不會擋在鏡頭和角色之間。
        // 座標都從壁畫廣場中心（ZoneC）量：along 往東北為正，across 往東南（畫面右邊）為正。
        public static readonly Vector2 V42ZoneC = new Vector2(-8.3f, 17.7f);
        public static Vector3 V42WallC => V43Turn(new Vector3(V42ZoneC.x + 2.2f, 0f, V42ZoneC.y + 2.2f));
        private static readonly Vector2 CanyonAlong = new Vector2(0.70710678f, 0.70710678f), CanyonAcross = new Vector2(0.70710678f, -0.70710678f);
        // 第四輪（使用者 2026-12-21：谷太方正、入口兩道牆太刻意）：照真的峽谷做。
        // - 谷是水沖出來的：出口攤成一片沙地（沖積扇），寬 11 m，跟草坡自然接；岩壁在谷口只有 2～3 m，往裡面才慢慢升到 6.5 m。
        // - 谷裡一寬一窄（pinch and swell），中線左右擺 1～2 m，轉兩個小彎，從主路只看得到前一段和裡面的火光。
        // - 大方向還是朝東北（鏡頭看進去的方向），擺動不大，岩壁不會擋在鏡頭和角色之間。
        // 中線和半寬（world x, z, 半寬 m）：谷口沙地 → 收窄 → 小彎 → 再收窄 → 壁畫廣場。
        private static readonly Vector3[] CanyonSpine =
        {
            new Vector3(-24.5f, 1.5f, 6.5f), new Vector3(-21f, 5.5f, 5.2f), new Vector3(-17.8f, 8.2f, 3.9f),
            new Vector3(-16.2f, 11.2f, 3.1f), new Vector3(-13.9f, 12.9f, 4.1f), new Vector3(-11.6f, 15.3f, 3.3f), new Vector3(-9f, 17.2f, 4f)
        };
        private const float PlazaRadius = 7f;            // 壁畫推近和整平範圍是 6.5 m，三個顏料坑、水窪、火堆、歌者都在裡面
        private const float WallBack = 3.7f;             // 壁畫在 along 3.1，背後 0.6 m 就是崖
        private const float MouthLowWall = 0.4f;         // 谷口的岩壁只有崖頂的 40%（約 2.6 m），往裡 12 m 才到全高
        private const float CanyonRampAcross = 6.3f, CanyonRampHalfWidth = 1.5f, CanyonRampFrom = -2f, CanyonRampTo = 9.5f;   // 斜坡沿右側岩壁往東北爬 11.5 m（約 30°）；再長坡頂就掉進河道
        private const float OverlookAlong = 10.5f, OverlookRadius = 4.5f;   // 坡頂往前 1 m，離河道邊還有 2～3 m 的崖頂

        public static Vector2 V42Canyon(float along, float across) => V42ZoneC + CanyonAlong * along + CanyonAcross * across;
        /// <summary>斜坡底（廣場東南角，解謎前擋著）、斜坡頂和望台。</summary>
        public static Vector2 V42RampBottom => V42Canyon(CanyonRampFrom, CanyonRampAcross);
        public static Vector2 V42RampTop => V42Canyon(CanyonRampTo, CanyonRampAcross);
        public static Vector2 V42Overlook => V42Canyon(OverlookAlong, CanyonRampAcross);
        /// <summary>谷的中線（測試用）：谷口沙地到壁畫廣場。</summary>
        public static Vector2[] V42CanyonSpine => System.Array.ConvertAll(ActiveSpine, s => new Vector2(s.x, s.y));
        /// <summary>中線上某點的谷底半寬（測試用）。</summary>
        public static float V42CanyonHalfWidth(int index) => ActiveSpine[index].z;

        private static void CanyonCoords(float x, float z, out float along, out float across)
        {
            var rel = new Vector2(x, z) - V42ZoneC;
            along = Vector2.Dot(rel, CanyonAlong);
            across = Vector2.Dot(rel, CanyonAcross);
        }

        /// <summary>到谷中線的距離減掉那裡的半寬（負的＝在谷底），t 是沿中線走了多遠（0＝谷口沙地）。</summary>
        private static float CanyonSpineEdge(Vector2 p, out float t)
        {
            float best = float.MaxValue, walked = 0f; t = 0f;
            var spine = ActiveSpine;
            for (int i = 0; i + 1 < spine.Length; i++)
            {
                Vector2 a = new Vector2(spine[i].x, spine[i].y), b = new Vector2(spine[i + 1].x, spine[i + 1].y);
                var ab = b - a; float len = ab.magnitude;
                float k = Mathf.Clamp01(Vector2.Dot(p - a, ab) / (len * len));
                float edge = Vector2.Distance(p, a + ab * k) - Mathf.Lerp(spine[i].z, spine[i + 1].z, Mathf.SmoothStep(0f, 1f, k));
                if (edge < best) { best = edge; t = walked + k * len; }
                walked += len;
            }
            return best;
        }

        /// <summary>壁畫廣場的邊：不是圓的，往幾個方向鼓出去（水在彎道裡淘出來的凹室），最少也有 6.6 m。</summary>
        private static float PlazaRadiusAt(Vector2 p)
        {
            var rel = p - V42ZoneC;
            float angle = Mathf.Atan2(rel.y, rel.x);
            return Mathf.Max(7.4f, PlazaRadius + 0.8f + 1.3f * Mathf.Sin(2f * angle + 0.7f) + 0.8f * Mathf.Sin(3f * angle + 2.1f));   // 壁腳 1.6 m 是落石坡，平地還有 6 m 以上
        }

        /// <summary>
        /// 1＝谷底平地（谷口沙地、谷裡和壁畫廣場），0＝岩壁頂。中間不是一刀切：
        /// 壁腳 1.6 m 是落石堆成的緩坡（崖高的 18%），接著陡壁，中段有一層 1 m 左右寬、高低不一的岩棚，再上去才是崖頂。
        /// 落石坡走得上去但岩棚上不去（差 2 m 以上）。壁畫背後那面要貼著牆，維持直的。
        /// </summary>
        private static float V42CanyonFloor(float x, float z)
        {
            var p = new Vector2(x, z);
            // 岩壁邊緣兩層起伏：大的讓崖面一凹一凸，小的讓邊不整齊
            // V4.3 的折谷轉得緊，起伏和落石坡都收小，折彎中間的岩嘴才留得住
            // 陡壁也收到 0.3 m 內立起來：鏡頭那側被壓成 1.6 m 的矮牆時，0.6 m 寬的陡壁下半段會變成走得上去的斜面
            float rough = WestV43 ? 0.5f : 1f, talus = WestV43 ? 0.8f : 1.6f, talusPart = WestV43 ? 0.1f : 0.18f, steep = WestV43 ? 0.3f : 0.6f;
            float wobble = ((Mathf.PerlinNoise(x * 0.22f + 61f, z * 0.22f + 7f) - 0.5f) * 1.4f + (Mathf.PerlinNoise(x * 0.8f + 3f, z * 0.8f + 40f) - 0.5f) * 0.5f) * rough;
            float edge = Mathf.Min(Mathf.Min(CanyonSpineEdge(p, out _), Vector2.Distance(p, V42ZoneC) - PlazaRadiusAt(p)), V43ExtraFloorEdge(p)) + wobble;
            float ledge = 1.6f + (Mathf.PerlinNoise(x * 0.4f + 21f, z * 0.4f + 55f) - 0.5f) * 1.6f;
            float wall = talusPart * Smooth(-talus, 0f, edge) + (0.55f - talusPart) * Smooth(0f, steep, edge) + 0.45f * Smooth(ledge, ledge + 0.7f, edge);
            float along = MuralBackAlong(x, z);
            float back = Smooth(WallBack - 0.4f, WallBack + 0.5f, along) * (1f - Smooth(PlazaRadius + 2f, PlazaRadius + 4f, Vector2.Distance(p, V42ZoneC)));
            return 1f - Mathf.Max(wall, back);
        }
        // 谷口流出來的乾河床：從谷口沙地往西南淺淺地彎到主路，深 0.3 m、寬 2.5 m。
        // 從主路看是一條往崖那邊去的淺溝，順著走就進谷，不用在谷口立牆或擺牌子（美術之後可以鋪沙和碎石）。
        private static readonly Vector2[] DryWash = { new Vector2(-21f, 5.5f), new Vector2(-24.5f, 1.5f), new Vector2(-25f, -1.2f), new Vector2(-24f, -3.4f) };
        private const float DryWashDepth = 0.3f, DryWashHalfWidth = 1.25f;

        private static float V42DryWash(float x, float z)
        {
            var p = new Vector2(x, z);
            float d = float.MaxValue;
            for (int i = 0; i + 1 < DryWash.Length; i++)
            {
                var ab = DryWash[i + 1] - DryWash[i];
                float k = Mathf.Clamp01(Vector2.Dot(p - DryWash[i], ab) / ab.sqrMagnitude);
                d = Mathf.Min(d, Vector2.Distance(p, DryWash[i] + ab * k));
            }
            if (d > DryWashHalfWidth + 1f) return 0f;
            return DryWashDepth * (1f - Smooth(DryWashHalfWidth - 0.6f, DryWashHalfWidth + 1f, d + (Mathf.PerlinNoise(x * 0.6f, z * 0.6f + 9f) - 0.5f) * 0.6f));
        }
        /// <summary>谷口那段的岩壁比較矮：離谷口沙地越近越矮，往裡面 12 m 才到全高（從草坡看是一道慢慢變深的溝，不是一扇門）。</summary>
        private static float CanyonMouthLowering(float x, float z)
        {
            var mouth = new Vector2(ActiveSpine[1].x, ActiveSpine[1].y);
            float d = Vector2.Distance(new Vector2(x, z), mouth) + (Mathf.PerlinNoise(x * 0.3f + 90f, z * 0.3f) - 0.5f) * 3f;
            return Mathf.Lerp(MouthLowWall, 1f, Smooth(2f, 12f, d));
        }
        /// <summary>斜坡那條帶子（1＝坡面上）。</summary>
        private static float V42RampStrip(float x, float z, out float along)
        {
            CanyonCoords(x, z, out along, out float across);
            return (1f - Smooth(CanyonRampHalfWidth, CanyonRampHalfWidth + 0.6f, Mathf.Abs(across - CanyonRampAcross)))
                * Smooth(CanyonRampFrom - 1.2f, CanyonRampFrom - 0.2f, along) * (1f - Smooth(CanyonRampTo + 1f, CanyonRampTo + 2f, along));
        }

        /// <summary>北邊高牆讓開的地方：谷底、斜坡、望台（不然望台會被墊到 15 m）。</summary>
        private static float V42WallCut(float x, float z)
        {
            float overlook = 1f - Smooth(OverlookRadius - 1.5f, OverlookRadius, Vector2.Distance(new Vector2(x, z), V42Overlook));
            return Mathf.Max(Mathf.Max(V42CanyonFloor(x, z), V42RampStrip(x, z, out _)), overlook);
        }

        // 壁畫的東西都照原版跟牆的相對位置擺（三色坑、水窪、火堆、歌者的火把），整組在壁畫廣場裡；斜坡在它們東南邊 1 m 外。
        private static Vector3 V42Mural(float dx, float dz) => V43Turn(new Vector3(V42ZoneC.x + 2.2f + dx, 0f, V42ZoneC.y + 2.2f + dz));
        public static Vector3 V42PitRed => V42Mural(-3.98f, 0.28f);
        public static Vector3 V42PitYellow => V42Mural(-2.99f, -3.55f);
        public static Vector3 V42PitBlue => V42Mural(0f, -4.68f);
        public static Vector3 V42Puddle => V42Mural(1.63f, -3.91f);
        public static Vector3 V42Hearth => V42Mural(-2.28f, -1.42f);
        public static Vector3 V42SingerTorch => V42Mural(-5.4f, 1.4f);
        // ───────── 麵包樹草坡 ─────────
        // 下坡道後的第一段：平地、草、樹蔭，沒有謎題。麵包樹在主路東北 8 m（鏡頭從西南看，它在角色背後，不會擋到角色），
        // 樹冠頂約 11 m；繞過它之後，右上方的壁畫谷才整個露出來。
        // 樹的東北邊到長崖之間還有約 6 m 的空地，鏡頭最近時走在那裡會被樹冠擋一下，見交接文件卡點。
        public static readonly Vector2 V42BaobabHill = new Vector2(-37f, 8f);
        private const float V42HillTop = 1.4f, V42HillRadius = 7f;
        public static Vector3 V42Baobab => new Vector3(-37f, 0f, 8.3f);
        // 烽火石堆：主路南邊、草坡中間。點亮以後，從壁畫谷或河灣回頭都看得到往洞口的方向。
        public static readonly Vector2 V42Beacon = new Vector2(-28f, -7.5f);
        // 舊「壁畫谷入口」的金合歡 (−1.65, −5.1) 在新主路西南 2 m，會蓋住往渡口那段；搬到河灣草地當疏林。
        public static readonly Vector2 V42ValleyTree = new Vector2(-12f, -14f);

        // 第二棵小麵包樹：放到西南角守火窟石門東邊的低處，當樹蔭棲地的地標；北邊沒有路，鏡頭不會被它擋。
        public static Vector3 V42SmallBaobab => new Vector3(-46f, 0f, -13.5f);

        // 金合歡（平頂樹，約 3～5 m 高）：高台上的照原版往西搬；草坡和河灣是新的疏林。
        // 鏡頭在角色西南 15 m、離地 13 m，5 m 的樹只有在路的西南 6 m 內才會擋到角色，所以都離主路西南邊 6 m 以上。
        private static readonly (float, float, float)[] V42Acacias =
        {
            (-66.7f,9.5f,.42f), (-66.1f,-6.8f,.74f), (-65.1f,-8.9f,.52f), (-55.6f,2.2f,.86f), (-56.1f,-14.3f,.78f), (-57.6f,-16.6f,.5f),
            (-44f,-9f,.8f), (-41f,-12.5f,.6f), (-30f,11f,.7f), (-19f,-12f,.75f), (-6f,-17f,.6f), (-33f,-16f,.65f), (-2f,-11f,.55f),
            (25.9f,-11.4f,.96f), (21.4f,-10.2f,.5f), (21f,1f,.85f), (14.4f,15.4f,.69f), (19.6f,16.9f,.93f), (19.1f,-16.7f,.8f)
        };

        /// <summary>南邊看不見的牆：沿斜的南界一段一段擺（崖腳往南 2 m，在崖坡中間）。</summary>
        private static void V42SouthWall(Transform root, float height)
        {
            for (int i = 0; i + 1 < V42SouthLine.Length; i++)
            {
                var a = new Vector3(V42SouthLine[i].x, 2f, V42SouthLine[i].y - 2f);
                var b = new Vector3(V42SouthLine[i + 1].x, 2f, V42SouthLine[i + 1].y - 2f);
                PetArt.Solid(root, "EdgeS", (a + b) * 0.5f, new Vector3(1f, height, (b - a).magnitude + 0.6f), Quaternion.LookRotation(b - a).eulerAngles.y);
            }
        }

        // ───────── 路 ─────────
        // 前 9 點是原版的洞口 → 觀景台 → 兩段坡道（整組往西 40 m），接著：
        // 坡道 B 底 → 草坡（麵包樹南邊繞過去）→ 壁畫谷口前 → 沿長崖腳往東南 → 渡口 → 造筏灘 → 村口 → 兩段坡道上高台主村。
        // 寫成數字：partial class 跨檔的靜態欄位初始化順序不保證，引用 VistaTrail 可能拿到 null。
        private static readonly Vector2[] V42Trail =
        {
            new Vector2(-62,10.2f), new Vector2(-62,8.55f), new Vector2(-57.55f,6.25f),
            new Vector2(-61.7f,5.1f), new Vector2(-64.5f,4.5f), new Vector2(-61,-6),
            new Vector2(-56,-5), new Vector2(-48,2.5f), new Vector2(-47.7f,1.5f),
            new Vector2(-41f,-2.5f), new Vector2(-33f,-3.5f), new Vector2(-26f,-2.5f), new Vector2(-21f,-3f),
            new Vector2(-13f,-1.8f), new Vector2(-6f,-2.8f), new Vector2(-0.5f,-3.6f), new Vector2(4.0f,-3.6f),
            new Vector2(6.4f,-3.4f), new Vector2(15.2f,-1.2f), new Vector2(21f,1.5f), new Vector2(26f,6f),
            new Vector2(29f,9.5f), new Vector2(35f,15.5f), new Vector2(41f,15f), new Vector2(33f,27f), new Vector2(34f,28.5f)
        };
        /// <summary>主路上經過壁畫谷口的那一點（V42Trail 的索引）。</summary>
        public const int V42TrailValleyIndex = 12;
        public static Vector2[] V42Path => V42Trail;
        // 河灣迴路（自由探索，不畫成路）：草坡 → 往東南穿過河灣草地 → 沿西岸往北 → 渡口。只給測試和說明用。
        public static readonly Vector2[] V42MeadowLoop =
        {
            new Vector2(-33f,-3.5f), new Vector2(-30f,-9f), new Vector2(-22f,-16f), new Vector2(-8f,-21f),
            new Vector2(4f,-18f), new Vector2(7.2f,-9f), new Vector2(7.3f,-6.6f)
        };
        // 樹的西北側繞回谷口前（構圖的支線：沿草坡西側也能繞回壁畫前）。
        public static readonly Vector2[] V42TreeLoop =
        {
            new Vector2(-44f,1f), new Vector2(-45f,8f), new Vector2(-38.5f,10.5f), new Vector2(-32f,10f), new Vector2(-26f,-2.5f)
        };

        private static Vector2[] ActiveTrail => !PetGame.VistaPreview ? Trail : WestV42 ? V42Trail : VistaTrail;
        /// <summary>出洞那一段用的路線點（觀景台、兩段坡道）：灰盒整組往西。</summary>
        private static Vector2[] OpeningTrail => WestV42 ? V42Trail : VistaTrail;

        // ───────── 東岸（04 長影村，第三輪照構圖擴建）─────────
        // 河彎往東鼓出來的地方剛好是舊村子，所以村口往東南搬到造筏灘東邊 10 m（構圖：村口在高於水面的草階）；
        // 聚落沿台地往上：z 12 以北是 4 m 的中台（牧場），z 22 以北再高 8.5 m 是高台，主村和大燈在最高層。
        // 兩段坡道都朝東北／西北爬，鏡頭從西南看得到坡頂；東邊界推到 x 46。
        public static readonly Vector3 V42VillageC = new Vector3(25f, 0f, 3f);
        public static readonly Vector3 V42MainVillage = new Vector3(34f, 0f, 28.5f);
        private const float V42MidTerrace = 4f;
        private static readonly Vector2 EastRampA0 = new Vector2(29f, 9.5f), EastRampA1 = new Vector2(35f, 15.5f);
        private static readonly Vector2 EastRampB0 = new Vector2(41f, 15f), EastRampB1 = new Vector2(33f, 27f);
        /// <summary>鏡頭往北最遠看到哪（高台主村在 z 28）。</summary>
        public const float V42NorthReach = 38f;
        /// <summary>地圖東邊可以走到的距離。</summary>
        public static float EastReach => WestV42 ? PetRiver.V42EastRim : EastEdge;

        /// <summary>東岸的中台（只在河東岸、z 12 以北）。高台是 BaseHeight 原本的北牆疊上去的。</summary>
        private static float V42EastTerrace(float x, float z)
        {
            if (z < 10f || x < 18f) return 0f;
            float east = Smooth(0f, 2f, -PetRiver.Lc(new Vector3(x, 0f, z)).z);
            float step = z - 12f - (Mathf.PerlinNoise(x * 0.2f + 17f, 5f) - 0.5f) * 1.6f;
            return V42MidTerrace * Smooth(-0.7f, 0.7f, step) * Smooth(19.5f, 21.5f, x) * east;
        }

        private static float V42EastRamps(float h, Vector2 p)
        {
            h = Ramp(h, p, EastRampA0, EastRampA1);
            return Ramp(h, p, EastRampB0, EastRampB1);
        }

        /// <summary>灰盒的中段地形：麵包樹草丘、長崖台地、壁畫谷、斜坡、東岸中台。接在 BaseHeight 的平地起伏和壁畫整平之後、河道和邊界之前。</summary>
        private static float V42Reshape(float x, float z, float h)
        {
            var p = new Vector2(x, z);
            float hill = 1f - Smooth(V42HillRadius * 0.3f, V42HillRadius, Vector2.Distance(p, V42BaobabHill));
            h = Mathf.Max(h, V42HillTop * hill);
            h = Mathf.Max(h, V42EastTerrace(x, z));
            // 長崖：折線東北邊是台地。崖面 2 m 內從 0 升到 6.5 m（坡度 > 70°，走不上去），崖頂有一點起伏。
            h = Mathf.Max(h, V42Upland(x, z));
            return WestV43 ? h : h - V42DryWash(x, z);   // V4.3 在 Height 最後才挖
        }

        /// <summary>長崖台地加上斜坡（斜坡從廣場地面爬到崖頂，坡頂的高度跟那裡的崖頂一樣，接得平）。</summary>
        private static float V42Upland(float x, float z)
        {
            float h = V42Terrace(x, z);
            float strip = V42RampStrip(x, z, out float along);
            if (strip <= 0f) return h;
            float rise = V42TerraceTop(x, z) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(CanyonRampFrom, CanyonRampTo, along));
            return Mathf.Max(h, rise * strip);
        }

        private static float V42TerraceTop(float x, float z) => V42CliffTop + (Mathf.PerlinNoise(x * 0.09f + 3f, z * 0.09f + 81f) - 0.5f) * 1.6f;

        /// <summary>長崖台地的高度（谷底、斜坡上和河東岸是 0）。</summary>
        private static float V42Terrace(float x, float z)
        {
            float side = V42CliffSide(new Vector2(x, z)) + (Mathf.PerlinNoise(x * 0.3f + 13f, z * 0.3f + 29f) - 0.5f) * 1.4f;
            if (side < -1f && !WestV43) return 0f;
            // 只在河的西岸：長崖東端接到渡口北邊的河岸，折線往東延伸過河的那一側是村子
            float westBank = Smooth(0f, 2f, PetRiver.Lc(new Vector3(x, 0f, z)).z);
            // 這個函式蓋一次高原會被問幾十萬次，沒有岩的地方要提早離開，不然換場的黑畫面會長到十幾秒。
            if (westBank <= 0f) return 0f;
            float mass = 0f;
            if (WestV43)
            {
                mass = Mathf.Max(Smooth(0f, 0.5f, side), V43Rim(x, z));
                if (mass <= 0f) return 0f;
            }
            // 斜坡頂以後（along > CanyonRampTo）坡面已經跟崖頂一樣高，不用再挖開台地，望台才是整片的崖頂
            float ramp = V42RampStrip(x, z, out float along);
            float open = Mathf.Max(V42CanyonFloor(x, z), ramp * (1f - Smooth(CanyonRampTo - 1f, CanyonRampTo, along)));
            if (!WestV43) return V42TerraceTop(x, z) * CanyonMouthLowering(x, z) * Smooth(0f, 2f, side) * (1f - open) * westBank;
            // V4.3：折谷有一段繞到長崖外面，谷四周另外圍一圈岩（V43Rim）；崖面一律 0.5 m 內立起來。
            // 先挖完谷再壓鏡頭那側，壓低的地方才是直上直下的矮牆，不會變成走得上去的緩坡。
            float full = V42TerraceTop(x, z) * mass * (1f - open) * westBank;
            return full <= CameraSideParapet ? full : Mathf.Min(full, V43CameraSideCap(x, z));   // 壓低也不會低於矮牆，比矮牆低的不用算
        }

        /// <summary>
        /// 河道挖完以後再把長崖補回去，一直接到河道邊。PetRiver.Carve 會把河道兩側 5 m 整平成河岸，
        /// 不補的話長崖靠河那段被削掉，變成一條沿西岸往北走到瀑布的平地走廊（構圖裡那裡是崖頂台地和望台，下面是峽谷）。
        /// 渡口在長崖東端的南邊，不受影響。
        /// </summary>
        private static float V42TerraceToTheRiver(float x, float z, float h)
        {
            float terrace = Mathf.Max(V42Upland(x, z), V42EastGorgeWall(x, z));   // 斜坡頂、望台和對岸的峽谷壁都在河邊 5 m 內，一起補回去
            if (terrace <= h) return h;
            var local = PetRiver.Lc(new Vector3(x, 0f, z));
            float edge = Mathf.Abs(local.z - PetRiver.Bend(local.x)) - PetRiver.Width(local.x);
            float rise = Smooth(0.2f, 1.4f, edge);
            return rise <= 0f ? h : Mathf.Max(h, terrace * rise);   // 河道裡面（edge < 0.2）一點都不動
        }

        // 望台對面的東岸：一道 9 m 的峽谷壁（比望台高 2.5 m），之後就算有自由滑翔也飛不過去，只能回渡口造筏從河上走。
        private const float GorgeWallTop = 9f, GorgeWallDepth = 6f, GorgeWallFrom = 13f, GorgeWallTo = 30f;

        /// <summary>河彎那段東岸的峽谷壁（河道座標 x 13～30，河岸往東 6 m）。</summary>
        private static float V42EastGorgeWall(float x, float z)
        {
            var local = PetRiver.Lc(new Vector3(x, 0f, z));
            float beyond = -(local.z - PetRiver.Bend(local.x)) - PetRiver.Width(local.x);
            if (beyond < 0f) return 0f;
            return GorgeWallTop * (1f - Smooth(GorgeWallDepth - 1f, GorgeWallDepth + 1f, beyond))
                * Smooth(GorgeWallFrom - 2f, GorgeWallFrom, local.x) * (1f - Smooth(GorgeWallTo, GorgeWallTo + 2f, local.x));
        }
        /// <summary>到長崖折線的距離，東北邊（台地那側）是正的。</summary>
        private static float V42CliffSide(Vector2 p)
        {
            float best = float.MaxValue, sign = -1f;
            var cliff = V42CliffLine;
            for (int i = 0; i + 1 < cliff.Length; i++)
            {
                var a = cliff[i]; var b = cliff[i + 1];
                float d = SegDist(p, a, b, out float t);
                if (d >= best) continue;
                best = d;
                var ab = b - a;
                // 折線從西北往東南走，左手邊（東北）是台地
                sign = (ab.x * (p.y - a.y) - ab.y * (p.x - a.x)) > 0f ? 1f : -1f;
                // 端點外：西端接大山、東端接河，都當成台地那側的延伸
                if (t <= 0f && i == 0) sign = p.y > a.y ? 1f : sign;
            }
            return best * sign;
        }

        /// <summary>北邊裂谷高牆在灰盒裡讓開壁畫谷、斜坡和望台。</summary>
        private static float V42NorthWall(float x, float z, float wall) => wall * (1f - V42WallCut(x, z));

        // ───────── 灰盒物件：斜坡前的褪色石階、高台主村、東北的邊界 ─────────
        private static GameObject v42RampGate;
        private static Material v42Grey;

        /// <summary>灰盒專用的場景物件（Build 最後呼叫）。外觀都是灰盒，美術之後由 GPT 換。</summary>
        private static void V42Build(Transform root)
        {
            if (!v42Grey) v42Grey = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.55f, 0.55f, 0.57f) };
            // 失序＝灰色：解完壁畫前，斜坡底有一道褪了色的石階擋著（PetGame.WestV42 解完就打開）。
            var gate = V42Canyon(CanyonRampFrom - 0.6f, CanyonRampAcross);
            v42RampGate = PetRoom.Box(root, "褪色石階（解完壁畫才打開）", new Vector3(gate.x, Height(gate.x, gate.y) + 1.4f, gate.y),
                new Vector3(CanyonRampHalfWidth * 2f + 1.2f, 2.8f, 0.8f), v42Grey, new Vector3(0f, 45f, 0f));   // 斜坡維持 V4.2 的方向（V4.3 壁畫轉了，坡沒轉）
            // 高台主村：大燈在 PetGame.Fire；這裡先放幾間灰盒房子，看得出是最高層的聚落。
            var house = new Material(v42Grey) { color = new Color(0.78f, 0.62f, 0.46f) };
            foreach (var (dx, dz, w, d, hgt) in new[] { (-4f, 2f, 3f, 2.6f, 2.4f), (3.5f, 3f, 2.6f, 3f, 2.2f), (-1f, 6f, 4f, 3f, 2.8f), (5f, -2.5f, 2.4f, 2.4f, 2f) })
            {
                var c = new Vector3(V42MainVillage.x + dx, 0f, V42MainVillage.z + dz);
                PetRoom.Box(root, "主村房子（灰盒）", new Vector3(c.x, Height(c.x, c.z) + hgt * 0.5f, c.z), new Vector3(w, hgt, d), house, new Vector3(0f, 20f, 0f));
            }
            // GuardEastRim 只擋到 z 28；高台往北還有，東邊斷崖要一路擋到北牆。
            PetArt.Solid(root, "EdgeE_North", new Vector3(PetRiver.V42EastRim + 0.8f, 14f, 39f), new Vector3(1f, 24f, 24f));
        }

        /// <summary>壁畫解完：石階恢復顏色，斜坡打開。</summary>
        public static void OpenV42RampGate()
        {
            if (v42RampGate) v42RampGate.SetActive(false);
        }
    }
}
