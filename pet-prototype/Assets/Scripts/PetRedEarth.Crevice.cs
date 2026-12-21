using UnityEngine;

namespace PetProto
{
    // 02 斷崖小徑的小副本（使用者 2026-12-18；負責：Claude，見 AGENTS.md 2.1）。
    // 高台南面崖腳有一道窄縫，只有最小的那顆鑽得進去；裡面是中層平台底下的小洞穴，
    // 從裡面拉開門閂，中層平台南面崖腳 (-16,-8) 的石門就開了，出去呼喚另外兩顆跳下崖來會合，三顆一起再進去開寶箱。
    // 灰盒：碰撞和互動放在固定的物件上，外觀之後由 GPT 換成模型（見 AGENTS.md 2.1 美術分工）。
    public static partial class PetRedEarth
    {
        /// <summary>高台南面崖腳的窄縫，玩家站在這裡按 E（中層平台上，約 4.8 m 高）。
        /// x 比 -19 更西會被西緣的岩壁擋住鏡頭；崖面是往外凸的岩壁模型，縫實際的位置執行時再貼上去（PetGame.FitCrackToCliff）。</summary>
        public static Vector3 CreviceCrack => Westward(-17.5f, 1.5f);   // 洞口那組在 V4.2 灰盒整組往西（PetRedEarth.WestV42.cs）
        /// <summary>石門前的平原（使用者 2026-12-18 選的 -16,-8；中層南面的岩層往外伸，門口站在岩層外面）。</summary>
        public static Vector3 CreviceGate => Westward(-16f, -9.7f);
        /// <summary>石門的板子：貼著中層南面崖腳的岩層。</summary>
        public static Vector3 CreviceGateSlab => Westward(-16f, -8.75f);

        /// <summary>
        /// 洞穴蓋在中層平台正下方 60 m：斜俯視鏡頭在玩家上方約 20 m，往下看，地面在鏡頭背後看不到，
        /// 所以不用另外開場景，進出只要畫面暗一下、把隊伍搬過去。
        /// </summary>
        public static readonly Vector3 CreviceOrigin = new Vector3(-17f, -60f, -2f);
        public static Vector3 InCrevice(float x, float z, float y = 0f) => CreviceOrigin + new Vector3(x, y, z);

        // 洞裡的位置：火種倉（tools/blender/fire_cellar/build.py，數字要跟那邊一致）。
        // 鏡頭從西南看只看得到朝西、朝南的面，所以石門、門閂、壁畫、寶箱架都在北牆和東牆。
        public static Vector3 CaveCrack => InCrevice(0.1f, 9.2f);      // 鑽進來落腳的地方（北邊窄通道的盡頭）
        public static Vector3 CaveGate => InCrevice(4.4f, -2.0f);      // 東牆石門內側
        public static Vector3 CaveBolt => InCrevice(4.5f, -1.5f);      // 門閂橫在石門內側，小球拉得動
        public static Vector3 CaveChest => InCrevice(3.3f, 3.8f);      // 寶箱架前面（站在這裡搆）
        public static Vector3 CaveChestSpot => InCrevice(3.8f, 4.9f, ChestLedge);   // 寶箱擺在岩架頂上
        public const float ChestLedge = 1.5f;                          // 單顆、兩顆都搆不到，三顆疊起來才搆得到
        public static Vector3 CaveHearth => InCrevice(0f, -0.4f);      // 中央的大火塘（點亮後整間的顏色回來）
        public static Vector3 CaveEmber => InCrevice(-1.7f, 4.9f);     // 火種罐：最後一點還燒著的火，可以吸
        public const float DoorSlide = 2.1f, BoltSlide = 1.3f;         // 石門、門閂往北滑進岩壁的距離
        // 機關（PetGame.CellarPuzzle）：數字跟 fire_cellar/build.py 的 OIL_CUP、JUNCTION、PLATE、WEIGHT… 一致
        public static Vector3 CaveOilCup => InCrevice(-3.2f, 3.7f);
        public static Vector3 CaveJunction => InCrevice(-1.6f, -1.8f, 0.03f);
        public static Vector3 CavePlate => InCrevice(-3.45f, -4.45f);
        public static Vector3 CaveSandJar => InCrevice(2.0f, 5.2f);
        public static Vector3 CaveWeightSpot => InCrevice(4.75f, -4.3f);
        public const float CaveWeightY = 1.55f;
        public static Vector3 CavePulleyHigh => InCrevice(5.25f, -4.6f, 2.9f);
        public static Vector3 CavePulleyLow => InCrevice(5.25f, -4.6f, 1.05f);
        public static Vector3 CaveBoltSouthEnd => InCrevice(5.3f, -3.3f, 1.05f);
        // 第一段主線：油碗 → 沿西側往南 → 分岔口；岔出去一條到水罐、一條沿南邊到撐配重的木棍
        public static Vector3[] FuseTrunkPath => new[]
        {
            InCrevice(-2.98f, 3.6f, 0.06f), InCrevice(-3.0f, 2.0f, 0.03f), InCrevice(-2.6f, 0.4f, 0.03f), InCrevice(-2.0f, -0.9f, 0.03f), CaveJunction,
        };
        public static Vector3[] FuseWaterPath => new[] { CaveJunction, InCrevice(-2.4f, -2.05f, 0.03f), InCrevice(-2.95f, -2.2f, 0.03f) };
        public static Vector3[] FuseDoorPath => new[]
        {
            CaveJunction, InCrevice(-0.9f, -3.0f, 0.03f), InCrevice(0.8f, -4.0f, 0.03f), InCrevice(2.6f, -4.5f, 0.03f),
            InCrevice(3.9f, -4.7f, 0.03f), InCrevice(4.62f, -4.32f, 0.03f),
        };
        // 第二段：東牆的高油碗（兩顆以上疊起來才點得到）→ 吊起來的那截（重壓板壓著才放下來）→ 火塘 → 柱燈 → 寶箱罩子的繩子
        public static Vector3 CaveHighCup => InCrevice(5.05f, 2.4f);
        public const float CaveHighCupY = 1.1f;
        public static Vector3 CaveHeavyPlate => InCrevice(2.9f, -0.6f);
        public const float LiftRaise = 0.75f;     // 吊起來時那截引線離地多高：看得出斷開
        public static Vector3[] FuseHighPath => new[]
        {
            InCrevice(5.0f, 2.4f, 1.12f), InCrevice(5.2f, 2.3f, 0.6f), InCrevice(5.0f, 2.2f, 0.03f), InCrevice(4.2f, 1.9f, 0.03f), InCrevice(3.4f, 1.65f, 0.03f),
        };
        public static Vector3[] FuseLiftPath => new[] { InCrevice(3.4f, 1.65f, 0.06f), InCrevice(2.2f, 1.15f, 0.06f) };
        public static Vector3[] FuseHearthPath => new[] { InCrevice(2.2f, 1.15f, 0.03f), InCrevice(1.3f, 0.65f, 0.03f), InCrevice(0.75f, 0.05f, 0.08f) };
        public static Vector3[] FuseRingPath => new[]
        {
            InCrevice(0.05f, 0.55f, 0.08f), InCrevice(-0.35f, 1.6f, 0.03f), InCrevice(-0.35f, 2.3f, 0.03f), InCrevice(0.4f, 3.4f, 0.03f),
            InCrevice(1.4f, 4.05f, 0.03f), InCrevice(2.1f, 3.95f, 0.03f), InCrevice(2.7f, 3.75f, 0.05f),
        };
        public static readonly Vector2[] CaveLamps = { new Vector2(-0.35f, 2.4f), new Vector2(1.45f, 4.15f) };
        public const float CaveLampY = 0.9f;
        public static Vector3 CaveCoverPeg => InCrevice(2.7f, 3.75f, 0.28f);
        public static Vector3 CaveCoverKnot => InCrevice(3.4f, 4.5f, 1.58f);
        public static Vector3 CaveDoorway => InCrevice(6.0f, -2.0f);   // 門開了走到門口就直接出去（門外沒有東西，不能讓人走進黑暗裡）
        private static void BuildCrevice(Transform root)
        {
            var crevice = new GameObject("Crevice").transform;
            crevice.SetParent(root, false);
            var dark = PetArt.NoiseMat("CaveDark", new Color(0.02f, 0.015f, 0.015f), new Color(0.05f, 0.035f, 0.03f), 3f);
            var slab = PetArt.NoiseMat("GateSlab", new Color(0.42f, 0.24f, 0.17f), new Color(0.58f, 0.35f, 0.24f), 4f);

            // ── 地圖上：高台崖腳的窄縫（只是個黑縫，鑽進去靠 E）──
            var crackFoot = OnGround(CreviceCrack);
            PetRoom.Box(crevice, "CreviceCrackSlit", crackFoot + new Vector3(0f, 0.6f, 0.75f), new Vector3(0.5f, 1.2f, 0.6f), dark, new Vector3(0f, 0f, 4f));

            // ── 地圖上：中層南面崖腳的石門（關著時擋住，開了往旁邊滑進岩壁）──
            var gateFoot = OnGround(CreviceGateSlab);
            PetRoom.Box(crevice, "CreviceGateHole", gateFoot + new Vector3(0f, 1.2f, 0.35f), new Vector3(1.9f, 2.4f, 0.5f), dark);
            PetRoom.Box(crevice, "CreviceGateSlab", gateFoot + new Vector3(0f, 1.15f, 0f), new Vector3(1.8f, 2.3f, 0.35f), slab);

            // ── 洞裡：火種倉 ──
            // 地面往外鋪很大一片黑：低的那兩面牆外面看出去只是黑的，不會看到空的天。
            PetRoom.Box(crevice, "CaveVoid", InCrevice(0f, 0f, -0.4f), new Vector3(60f, 0.6f, 60f), dark);
            // 平的地面碰撞（看得到的地面是模型，有一點起伏）
            var ground = PetRoom.Box(crevice, "CaveFloor", InCrevice(0f, 1.5f, -0.05f), new Vector3(14f, 0.1f, 19f), dark);
            ground.GetComponent<Renderer>().enabled = false;
            var cellar = PetCozy.Spawn("FireCellar", crevice, CreviceOrigin, 1f);
            if (cellar == null) { Debug.LogWarning("FireCellar.fbx 載不到，火種倉只剩地面"); return; }
            foreach (var mf in cellar.GetComponentsInChildren<MeshFilter>())
            {
                // 牆、寶箱架、壓板石窩的岩塊、乾水溝兩邊擋人的看不見的牆：照模型的形狀碰撞
                if (mf.name == "Walls" || mf.name == "Ledge" || mf.name == "Blockers" || mf.name == "Rocks")
                    mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                if (mf.name == "Blockers") mf.GetComponent<Renderer>().enabled = false;
            }
            // 石門的碰撞放在固定形狀的盒子上，跟著模型的門一起滑開
            var gate = PetRoom.Box(crevice, "CaveGateSlab", InCrevice(5.72f, -2.0f, 1.2f), new Vector3(0.45f, 2.4f, 2.0f), dark);
            gate.GetComponent<Renderer>().enabled = false;
            // 門外一道看不見的牆：門開了也走不到外面的黑暗裡，走進門口就轉場回地圖（PetGame.StepCreviceSide）
            PetArt.Solid(crevice, "CaveDoorBack", InCrevice(6.75f, -2.0f, 1.5f), new Vector3(0.5f, 3f, 3.2f));
            // 寶箱本身是 PetChest（燼石匣），火塘和火種罐的火是 PetFire.CellarFire，都在 PetGame.SetupCrevice 放上來
        }
    }
}
