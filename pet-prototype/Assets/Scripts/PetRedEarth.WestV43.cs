using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 西部 V4.3 灰盒（docs/design/WEST_V43_HANDOFF.md，GPT 2026-12-21 施工單）。2026-12-22 起正式場景使用。
    /// 疊在 V4.2 上面：WestV43 打開時 WestV42 也開著，路線、河道、聚落都沿用 V4.2，這裡只覆寫施工單列的幾件事：
    /// 折谷（先藏後露）、壁畫整組轉 −30°、解謎後的捷徑、暮星花窪、遠古樹（預留樹屋）、風蝕岩、谷口雙岩與殘畫。
    /// 灰盒物件都叫 West43_編號_名稱：根節點放碰撞，外觀放可換的 Visual 子物件（GPT 之後換模型）。
    /// </summary>
    public static partial class PetRedEarth
    {
        /// <summary>V4.3 折谷，疊在 V4.2 上。正式場景請用 UseLatestWest。</summary>
        public static bool WestV43 { get; set; }

        // ───────── 07 壁畫廣場：整組繞廣場中心轉 −30° ─────────
        // 施工單：谷裡鏡頭從 45° 轉到 15°，壁畫跟著轉，牆中心約 (−7.5, 20.7)，正面朝西南偏南。
        // 舊牆、背崖、圖案、顏料池、水窪、歌者、火堆都用 V42Mural 的相對位置算，轉一次就全部跟上；坡道維持舊世界座標。
        private const float V43MuralTurn = -30f;
        private static readonly Vector2 V43BackAxis = new Vector2(0.25881905f, 0.96592583f);   // yaw 15° 的正前方（壁畫背後）

        /// <summary>V4.3 時把 V4.2 壁畫谷的東西繞廣場中心轉 −30°；其他版本原樣。</summary>
        public static Vector3 V43Turn(Vector3 p)
        {
            if (!WestV43) return p;
            var center = new Vector3(V42ZoneC.x, 0f, V42ZoneC.y);
            return center + Quaternion.Euler(0f, V43MuralTurn, 0f) * (p - center);
        }

        /// <summary>沿壁畫正前方往裡量的距離（壁畫背後那面崖用）。</summary>
        private static float MuralBackAlong(float x, float z)
        {
            var rel = new Vector2(x, z) - V42ZoneC;
            return Vector2.Dot(rel, WestV43 ? V43BackAxis : CanyonAlong);
        }

        // ───────── 折谷外面那圈岩 ─────────
        // 施工單的折谷往西北繞到 (−25, 12)，有一大段在 V4.2 長崖外面的草坡上，西邊那面谷壁本來不存在（灰盒實測從草坡直接走得進谷）。
        // 所以谷底外面 4 m 一律是岩，崖面 0.5 m 內立起來。谷口南邊（z < 1）不圍，沙地照樣攤出去接草坡。
        private const float V43RimWidth = 4f, V43RimSouthEnd = 1f;

        private static float V43Rim(float x, float z)
        {
            if (z < V43RimSouthEnd - 0.5f || x < -40f || x > 8f || z > 28f) return 0f;
            float edge = V43FloorEdge(new Vector2(x, z));
            return (1f - Smooth(V43RimWidth - 0.5f, V43RimWidth, edge)) * Smooth(V43RimSouthEnd - 0.5f, V43RimSouthEnd, z);
        }

        // ───────── 05–06 折谷 ─────────
        // 施工單的折線：谷口 → 往北 → 往西北 → 往東北 → 往東南 → 廣場，約 30 m，轉角圓滑，淨寬 4–6 m。
        // 照施工單的點，第一段和第三段的中線只隔約 6 m，淨寬 4 m 以上的話中間的岩嘴會整個被吃掉（灰盒實測）。
        // 所以第一個彎往西挪：(−22, 6) → (−25, 6)、(−25, 12) → (−28, 12)、(−21, 16) → (−23, 17)，岩嘴中心 (−20.5, 10) 離四周中線都有 5.5 m 以上。
        // 半寬含壁腳 0.8 m 的落石坡（V42CanyonFloor 在 V4.3 收窄），所以這裡寫 2.9～3.4，平地淨寬約 4～5 m。
        private static readonly Vector3[] V43Spine =
        {
            new Vector3(-24.5f, 1.5f, 4.4f), new Vector3(-25f, 6f, 3.2f), new Vector3(-28f, 12f, 2.9f),
            new Vector3(-23f, 17f, 3.4f), new Vector3(-15f, 14.5f, 2.9f), new Vector3(-11f, 16.2f, 3.3f), new Vector3(-8.3f, 17.7f, 3.8f)
        };
        private static Vector3[] ActiveSpine => WestV43 ? V43Spine : CanyonSpine;

        // 折彎外側的 2 m 側袋：放殘畫和可選的藏物（西北彎外側、北彎外側）。
        private static readonly Vector3[] V43Pockets = { new Vector3(-30.1f, 12.6f, 2f), new Vector3(-23.2f, 19.4f, 2f) };

        // 08 解謎後的紫色捷徑：坡底 → 穿過長崖 → 接主路 (4, −3.6)。只到西岸，未解前兩端用岩塊封住。
        private static readonly Vector2[] V43Shortcut = { new Vector2(-5.26f, 11.83f), new Vector2(-3f, 7f), new Vector2(-2f, 1f), new Vector2(4f, -3.6f) };
        private const float V43ShortcutHalfWidth = 3f;   // 含落石坡，平地約 2.8 m 寬
        /// <summary>捷徑兩端封路岩塊的中心（北口在坡底那段、南口在剛穿出長崖的地方）。岩塊寬 = 捷徑寬 + 0.6 m。</summary>
        public static Vector2[] V43ShortcutRockSpots => new[] { Vector2.Lerp(V43Shortcut[0], V43Shortcut[1], 0.45f), Vector2.Lerp(V43Shortcut[1], V43Shortcut[2], 0.7f) };
        public const float V43ShortcutRockWidth = V43ShortcutHalfWidth * 2f + 0.6f;

        /// <summary>側袋和捷徑的谷底邊緣距離（負的＝在谷底）。不是 V4.3 就回傳很大的數。</summary>
        private static float V43ExtraFloorEdge(Vector2 p)
        {
            if (!WestV43) return float.MaxValue;
            float best = float.MaxValue;
            foreach (var pocket in V43Pockets) best = Mathf.Min(best, Vector2.Distance(p, new Vector2(pocket.x, pocket.y)) - pocket.z);
            for (int i = 0; i + 1 < V43Shortcut.Length; i++)
                best = Mathf.Min(best, SegmentDistance(p, V43Shortcut[i], V43Shortcut[i + 1]) - V43ShortcutHalfWidth);
            return best;
        }

        private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float k = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * k);
        }

        /// <summary>谷底（谷、廣場、側袋、捷徑）的邊緣距離，不加起伏（算鏡頭那側用）。</summary>
        private static float V43FloorEdge(Vector2 p) =>
            Mathf.Min(Mathf.Min(CanyonSpineEdge(p, out _), Vector2.Distance(p, V42ZoneC) - PlazaRadiusAt(p)), V43ExtraFloorEdge(p));

        // ───────── 鏡頭那側的岩壁：一階一階往下 ─────────
        // 折谷有兩段往西北、往東南走，靠鏡頭（西南）那側的崖會擋住谷底的角色。施工單：近側擋人就削低岩肩。
        // 鏡頭在角色西南 15 m、高 13 m，視線每往西南 1 m 升 0.87 m。所以從谷底往西南 d 公尺內，岩壁最高只能 0.85·d。
        // 做法：貼著谷底留一道 1.6 m 的矮牆（爬不上去、從谷底看得出是谷），往外每 1.2 m 一階升回崖頂（台階，不是斜坡）。
        // 1.6 m：落石坡只有 10%（0.16 m），剩下 1.4 m 是直的；1.2 m 一階也比走得上去的 0.6 m 高一倍。不能從丘陵切進廣場。
        private const float CameraSideSlope = 0.85f, CameraSideParapet = 1.6f, CameraSideStep = 1.2f, CameraSideReach = 8f;
        private static readonly Vector2 TowardsNorthEast = new Vector2(0.70710678f, 0.70710678f);

        private static float V43CameraSideCap(float x, float z)
        {
            if (x < -36f || x > 8f || z < -6f || z > 26f) return float.MaxValue;
            var p = new Vector2(x, z);
            if (V43FloorEdge(p) < -0.6f) return float.MaxValue;   // 谷底照原本的剖面（邊上 0.6 m 是岩壁起伏的範圍，一起壓）
            for (float d = 0.5f; d <= CameraSideReach; d += 0.5f)
                if (V43FloorEdge(p + TowardsNorthEast * d) < -0.3f)
                    return CameraSideParapet + Mathf.Max(0f, Mathf.Floor((d * CameraSideSlope - CameraSideParapet) / CameraSideStep)) * CameraSideStep;
            return float.MaxValue;
        }

        // ───────── 地形：暮星花窪 ─────────
        // 09 暮星花窪：橢圓 8 × 5 m，下沉 0.35 m，邊緣漸平。
        public static readonly Vector2 V43FlowerHollow = new Vector2(-21f, -12f);
        private const float V43HollowDepth = 0.35f, V43HollowHalfX = 4f, V43HollowHalfZ = 2.5f;

        private static float V43Reshape(float x, float z, float h)
        {
            float e = Mathf.Sqrt(Sq((x - V43FlowerHollow.x) / V43HollowHalfX) + Sq((z - V43FlowerHollow.y) / V43HollowHalfZ));
            return h - V43HollowDepth * (1f - Smooth(0.55f, 1.05f, e));
        }

        private static float Sq(float v) => v * v;

        // ───────── 灰盒物件 ─────────
        // 05 谷口雙岩（灰盒物件）：西邊 7 m、東邊 10 m，站在谷口兩側，從引火台那邊看是夾著谷口的一對岩柱。
        // 施工單試排在 (−28, 5)、(−19, 9)，但那兩點都在折谷某一段的西南邊：角色走在谷裡時岩柱正好擋在鏡頭和角色中間（擋 6～7 m）。
        // 使用者 2026-12-11 不要物件淡出消失，所以用擺放避開：逐點算過谷底每個位置往鏡頭的視線，這兩個位置都還有 0.5 m 以上的空隙。
        // 東岩原本 10 m；2026-12-22 壁畫谷改成不轉鏡頭以後，它會遮住廣場西南邊兩成的地面，壓到 4.5 m。
        public static readonly Vector4[] V43MouthRocks = { new Vector4(-36f, 2f, 2f, 7f), new Vector4(-19.5f, 3.6f, 2f, 4.5f) };
        /// <summary>從引火台旁邊 (−33, −3.5) 看谷口的位置（殘畫要朝向這裡）。</summary>
        public static readonly Vector2 V43MouthViewpoint = new Vector2(-33f, -3.5f);

        public static readonly Vector3 V43AncientTree = new Vector3(-12f, 0f, -14f);
        /// <summary>根洞：沿 X 貫通，中心 (−12, −16)，淨寬 2.4、淨高 2.6 m。</summary>
        public const float V43TunnelZ = -16f, V43TunnelWidth = 2.4f, V43TunnelHeight = 2.6f, V43ArchHeight = 3.6f;
        public static readonly Vector2[] V43WindRocks = { new Vector2(-4f, -21f), new Vector2(-1f, -23f) };
        private static readonly float[] V43WindRockHeights = { 4.5f, 3f };
        private const float V43WindRockRadius = 1.3f;

        private static readonly List<GameObject> v43ShortcutRocks = new List<GameObject>();

        private static Material V43Mat(Color c) =>
            new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = c };

        /// <summary>灰盒根物件：放在地面中心，+Z 朝北，縮放 1。</summary>
        private static Transform V43Root(Transform parent, string name, Vector3 ground, float yaw = 0f)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.SetPositionAndRotation(ground, Quaternion.Euler(0f, yaw, 0f));
            new GameObject("Visual").transform.SetParent(t, false);
            return t;
        }

        /// <summary>碰撞放在根節點（盒子），外觀放 Visual 底下（沒有碰撞）。</summary>
        private static void V43Block(Transform root, string name, Vector3 local, Vector3 size, Material m, bool collide, PrimitiveType look = PrimitiveType.Cube, float yaw = 0f)
        {
            if (collide)
            {
                var c = new GameObject("Collision_" + name).AddComponent<BoxCollider>();
                c.transform.SetParent(root, false);
                c.transform.localPosition = local;
                c.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                c.size = size;
            }
            var v = GameObject.CreatePrimitive(look);
            v.name = name;
            var col = v.GetComponent<Collider>();
            if (Application.isPlaying) Object.Destroy(col); else Object.DestroyImmediate(col);
            v.transform.SetParent(root.Find("Visual"), false);
            v.transform.localPosition = local;
            v.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            v.transform.localScale = size;
            v.GetComponent<Renderer>().sharedMaterial = m;
        }

        private static void V43Build(Transform root)
        {
            v43ShortcutRocks.Clear();
            var rock = V43Mat(new Color(0.62f, 0.38f, 0.27f));
            var bark = V43Mat(new Color(0.5f, 0.36f, 0.26f));
            var leaf = V43Mat(new Color(0.45f, 0.58f, 0.3f));
            var paint = V43Mat(new Color(0.93f, 0.86f, 0.7f));
            var bloom = V43Mat(new Color(0.62f, 0.48f, 0.82f));
            var hide = V43Mat(new Color(0.72f, 0.56f, 0.38f));
            var mark = V43Mat(new Color(0.85f, 0.85f, 0.4f));

            // 05 谷口雙岩：碰撞是一根圓柱，外觀是疊起來的岩塊（Visual 底下，GPT 換風蝕岩模型）。
            for (int i = 0; i < V43MouthRocks.Length; i++)
            {
                var r4 = V43MouthRocks[i];
                var face = new Vector3(V43MouthViewpoint.x - r4.x, 0f, V43MouthViewpoint.y - r4.y);
                var pillar = V43Root(root, i == 0 ? "West43_05_谷口西岩" : "West43_05_谷口東岩", OnGround(new Vector3(r4.x, 0f, r4.y)), Quaternion.LookRotation(face).eulerAngles.y);
                var cap = new GameObject("Collision_岩柱").AddComponent<CapsuleCollider>();
                cap.transform.SetParent(pillar, false);
                cap.radius = r4.z; cap.height = r4.w; cap.center = new Vector3(0f, r4.w * 0.5f, 0f);
                V43Block(pillar, "岩身", new Vector3(0f, r4.w * 0.42f, 0f), new Vector3(r4.z * 2f, r4.w * 0.84f, r4.z * 1.8f), rock, false);
                V43Block(pillar, "岩頂", new Vector3(0.2f, r4.w * 0.9f, -0.2f), new Vector3(r4.z * 1.6f, r4.w * 0.2f, r4.z * 1.4f), rock, false, PrimitiveType.Cube, 18f);
                // 局部羚羊殘畫：貼在朝引火台那一面（看得到一角，看不到三色池）
                if (i == 0) V43Block(pillar, "羚羊殘畫（灰盒）", new Vector3(0f, 2.4f, r4.z * 0.9f + 0.08f), new Vector3(2.4f, 1.3f, 0.12f), paint, false);
            }

            // 08 捷徑兩端的岩塊：解完壁畫才移開（OpenV43Shortcut）。
            // 南口那塊放在捷徑剛穿出長崖的地方（兩邊都還是岩壁）；放到外面的轉角，轉角西邊會漏出一條縫接草坡（灰盒實測）。
            var spots = V43ShortcutRockSpots;
            foreach (var (a, b, at, name) in new[] { (V43Shortcut[0], V43Shortcut[1], spots[0], "West43_08_捷徑北口岩塊"), (V43Shortcut[1], V43Shortcut[2], spots[1], "West43_08_捷徑南口岩塊") })
            {
                var dir = b - a;
                var t = V43Root(root, name, OnGround(new Vector3(at.x, 0f, at.y)), Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg);
                V43Block(t, "岩塊", new Vector3(0f, 1.9f, 0f), new Vector3(V43ShortcutRockWidth, 3.8f, 1.6f), rock, true);
                v43ShortcutRocks.Add(t.gameObject);
            }

            // 09 暮星花窪：先用紫色色塊代替花；旁邊三隻羚羊剪影（靜態、沒有碰撞）。
            var hollow = V43Root(root, "West43_09_暮星花窪", OnGround(new Vector3(V43FlowerHollow.x, 0f, V43FlowerHollow.y)));
            V43Block(hollow, "花（色塊）", new Vector3(0f, 0.04f, 0f), new Vector3(V43HollowHalfX * 2f - 1f, 0.03f, V43HollowHalfZ * 2f - 0.8f), bloom, false, PrimitiveType.Cylinder);
            foreach (var (dx, dz, yaw) in new[] { (5.5f, 2.6f, 70f), (6.6f, 1.4f, 100f), (4.8f, 0.9f, 40f) })
            {
                var g = OnGround(new Vector3(V43FlowerHollow.x + dx, 0f, V43FlowerHollow.y + dz));
                var animal = V43Root(root, "West43_09_羚羊剪影", g, yaw);
                V43Block(animal, "身體", new Vector3(0f, 0.75f, 0f), new Vector3(0.35f, 0.5f, 1.1f), hide, false);
                V43Block(animal, "頭", new Vector3(0f, 1.15f, 0.55f), new Vector3(0.22f, 0.4f, 0.3f), hide, false);
            }

            // 10 遠古樹：高 13 m、冠幅 15 × 11 m、基部 7 m。根洞沿 X 貫通（三球疊著也過得去）。左右分根碰撞，樹冠沒有碰撞。
            var tree = V43Root(root, "West43_10_遠古樹", OnGround(V43AncientTree));
            float tunnel = V43TunnelZ - V43AncientTree.z;   // −2：根洞在樹中心南邊 2 m
            float tunnelN = tunnel + V43TunnelWidth * 0.5f, tunnelS = tunnel - V43TunnelWidth * 0.5f;
            V43Block(tree, "北側根團", new Vector3(0f, 1.5f, (tunnelN + 3.5f) * 0.5f), new Vector3(7f, 3f, 3.5f - tunnelN), bark, true);
            // 鏡頭在西南：洞裡的角色要從南邊看得到。南側根只到 1.6 m（爬不上去，視線從洞裡出來時已經 2.4 m 高），
            // 洞頂南半邊抬到 3.6 m（拱形開口朝鏡頭），洞北緣的角色也看得到；北半邊維持施工單的淨高 2.6 m。
            V43Block(tree, "南側根", new Vector3(0f, 0.8f, (tunnelS - 4.6f) * 0.5f), new Vector3(5.6f, 1.6f, tunnelS + 4.6f), bark, true);
            float archZ = tunnel + 0.4f;   // 洞頂從這裡往南抬高
            V43Block(tree, "樹幹（根洞上方北半）", new Vector3(0f, (V43TunnelHeight + 9.4f) * 0.5f, (archZ + 2.4f) * 0.5f), new Vector3(5.2f, 9.4f - V43TunnelHeight, 2.4f - archZ), bark, true);
            V43Block(tree, "樹幹（根洞上方南半，拱高）", new Vector3(0f, (V43ArchHeight + 9.4f) * 0.5f, (tunnelS + archZ) * 0.5f), new Vector3(5.2f, 9.4f - V43ArchHeight, archZ - tunnelS), bark, true);
            V43Block(tree, "樹冠（沒有碰撞）", new Vector3(0f, 11.3f, 0f), new Vector3(15f, 3.4f, 11f), leaf, false, PrimitiveType.Sphere);
            // 預留樹屋：西面 3 × 3 m 平台離地 4.5 m，上方 3 m 淨空；西側地上留 2 × 2 m 梯腳。
            // 施工單寫相對 (−2.5, 4.5, 0)，但那樣平台南緣會壓到根洞上方 0.7 m，所以往北挪 0.8 m（不跨根洞）。
            V43Block(tree, "樹屋平台（預留，先不開放）", new Vector3(-2.5f, 4.5f, 0.8f), new Vector3(3f, 0.25f, 3f), mark, true);
            V43Block(tree, "梯腳（預留）", new Vector3(-5f, 0.03f, 0.8f), new Vector3(2f, 0.04f, 2f), mark, false);

            // 11 風蝕岩：獸群棲地。下細上寬的蘑菇岩，碰撞是一根圓柱（半徑 1.3 m）。
            for (int i = 0; i < V43WindRocks.Length; i++)
            {
                float hgt = V43WindRockHeights[i];
                var w = V43Root(root, $"West43_11_風蝕岩{(char)('A' + i)}", OnGround(new Vector3(V43WindRocks[i].x, 0f, V43WindRocks[i].y)));
                var cap = new GameObject("Collision_岩柱").AddComponent<CapsuleCollider>();
                cap.transform.SetParent(w, false);
                cap.radius = V43WindRockRadius; cap.height = hgt; cap.center = new Vector3(0f, hgt * 0.5f, 0f);
                V43Block(w, "岩柱", new Vector3(0f, hgt * 0.35f, 0f), new Vector3(1.8f, hgt * 0.35f, 1.8f), rock, false, PrimitiveType.Cylinder);
                V43Block(w, "岩帽", new Vector3(0f, hgt * 0.8f, 0f), new Vector3(3.2f, hgt * 0.4f, 2.6f), rock, false, PrimitiveType.Sphere);
            }
        }

        /// <summary>壁畫解完：捷徑兩端的岩塊移開。</summary>
        public static void OpenV43Shortcut()
        {
            foreach (var g in v43ShortcutRocks) if (g) g.SetActive(false);
        }
    }
}
