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
        public static readonly Vector3 CreviceCrack = new Vector3(-17.5f, 0f, 1.5f);
        /// <summary>石門前的平原（使用者 2026-12-18 選的 -16,-8；中層南面的岩層往外伸，門口站在岩層外面）。</summary>
        public static readonly Vector3 CreviceGate = new Vector3(-16f, 0f, -9.7f);
        /// <summary>石門的板子：貼著中層南面崖腳的岩層。</summary>
        public static readonly Vector3 CreviceGateSlab = new Vector3(-16f, 0f, -8.75f);

        /// <summary>
        /// 洞穴蓋在中層平台正下方 60 m：斜俯視鏡頭在玩家上方約 20 m，往下看，地面在鏡頭背後看不到，
        /// 所以不用另外開場景，進出只要畫面暗一下、把隊伍搬過去。
        /// </summary>
        public static readonly Vector3 CreviceOrigin = new Vector3(-17f, -60f, -2f);
        public static Vector3 InCrevice(float x, float z, float y = 0f) => CreviceOrigin + new Vector3(x, y, z);

        // 洞裡的位置（中心在 CreviceOrigin，北邊是岩縫，南邊是石門，跟地圖上的方向一致）。
        public const float CaveHalfWidth = 4.5f, CaveHalfLength = 6.5f;
        public static Vector3 CaveCrack => InCrevice(0f, 5.4f);       // 鑽進來落腳的地方（北牆的縫前面）
        public static Vector3 CaveGate => InCrevice(1.6f, -5.2f);     // 石門內側
        public static Vector3 CaveBolt => InCrevice(0.2f, -5.4f);     // 門閂：小球拉得動（在門旁邊、低處）
        public static Vector3 CaveChest => InCrevice(-3.1f, -5.1f);   // 寶箱放在高台上
        public const float ChestLedge = 1.5f;                         // 單顆、兩顆都搆不到，三顆疊起來才搆得到
        public static Vector3 CaveTorchWest => InCrevice(-3.2f, 2.6f);
        public static Vector3 CaveTorchEast => InCrevice(3.3f, -1.4f);

        private static void BuildCrevice(Transform root)
        {
            var crevice = new GameObject("Crevice").transform;
            crevice.SetParent(root, false);
            var rock = PetArt.NoiseMat("CaveRock", new Color(0.3f, 0.17f, 0.13f), new Color(0.45f, 0.26f, 0.19f), 5f);
            var floor = PetArt.NoiseMat("CaveFloor", new Color(0.36f, 0.22f, 0.16f), new Color(0.5f, 0.33f, 0.24f), 6f);
            var dark = PetArt.NoiseMat("CaveDark", new Color(0.02f, 0.015f, 0.015f), new Color(0.05f, 0.035f, 0.03f), 3f);
            var wood = PetArt.NoiseMat("CaveWood", new Color(0.36f, 0.24f, 0.14f), new Color(0.5f, 0.35f, 0.2f), 8f);
            var slab = PetArt.NoiseMat("GateSlab", new Color(0.42f, 0.24f, 0.17f), new Color(0.58f, 0.35f, 0.24f), 4f);

            // ── 地圖上：高台崖腳的窄縫（只是個黑縫，鑽進去靠 E）──
            var crackFoot = OnGround(CreviceCrack);
            PetRoom.Box(crevice, "CreviceCrackSlit", crackFoot + new Vector3(0f, 0.6f, 0.75f), new Vector3(0.5f, 1.2f, 0.6f), dark, new Vector3(0f, 0f, 4f));

            // ── 地圖上：中層南面崖腳的石門（關著時擋住，開了往旁邊滑進岩壁）──
            var gateFoot = OnGround(CreviceGateSlab);
            PetRoom.Box(crevice, "CreviceGateHole", gateFoot + new Vector3(0f, 1.2f, 0.35f), new Vector3(1.9f, 2.4f, 0.5f), dark);
            PetRoom.Box(crevice, "CreviceGateSlab", gateFoot + new Vector3(0f, 1.15f, 0f), new Vector3(1.8f, 2.3f, 0.35f), slab);

            // ── 洞裡 ──
            float w = CaveHalfWidth, l = CaveHalfLength;
            // 地面往外鋪很大一片黑：低的那兩面牆外面看出去只是黑的，不會看到空的天。
            PetRoom.Box(crevice, "CaveVoid", InCrevice(0f, 0f, -0.4f), new Vector3(60f, 0.6f, 60f), dark);
            PetRoom.Box(crevice, "CaveFloor", InCrevice(0f, 0f, -0.05f), new Vector3(w * 2f, 0.1f, l * 2f), floor);
            // 鏡頭從西南看：北牆、東牆高（背景），南牆、西牆矮（剖開，像工坊的模型箱），矮牆上面另外擋一道看不到的牆。
            PetRoom.Box(crevice, "CaveWallN", InCrevice(0f, l + 0.4f, 1.75f), new Vector3(w * 2f + 1.6f, 3.5f, 0.8f), rock);
            PetRoom.Box(crevice, "CaveWallE", InCrevice(w + 0.4f, 0f, 1.75f), new Vector3(0.8f, 3.5f, l * 2f + 1.6f), rock);
            PetRoom.Box(crevice, "CaveWallW", InCrevice(-w - 0.4f, 0f, 0.35f), new Vector3(0.8f, 0.7f, l * 2f + 1.6f), rock);
            PetRoom.Box(crevice, "CaveWallS", InCrevice(-1.55f, -l - 0.4f, 0.35f), new Vector3(w * 2f - 2.3f, 0.7f, 0.8f), rock);
            PetArt.Solid(crevice, "CaveFenceW", InCrevice(-w - 0.4f, 0f, 1.75f), new Vector3(0.8f, 3.5f, l * 2f + 1.6f));
            PetArt.Solid(crevice, "CaveFenceS", InCrevice(0f, -l - 0.4f, 1.75f), new Vector3(w * 2f + 1.6f, 3.5f, 0.8f));
            // 北牆上的縫（鑽進來的地方）
            PetRoom.Box(crevice, "CaveCrackSlit", InCrevice(0f, l - 0.02f, 0.5f), new Vector3(0.42f, 1f, 0.1f), dark, new Vector3(0f, 0f, 4f));
            // 中間一道矮岩脊：從西牆伸出來，路要繞過去（暗的時候要靠火把才看得清）
            PetRoom.Box(crevice, "CaveRib", InCrevice(-1.6f, 0.4f, 0.6f), new Vector3(5.8f, 1.2f, 1.1f), rock, new Vector3(0f, -8f, 0f));
            PetRoom.Box(crevice, "CaveBoulder", InCrevice(2.6f, 2.9f, 0.45f), new Vector3(1.4f, 0.9f, 1.2f), rock, new Vector3(0f, 25f, 0f));
            // 南牆的石門（內側）：門框高，門閂橫在門板上
            PetRoom.Box(crevice, "CaveGatePostW", InCrevice(0.45f, -l - 0.4f, 1.3f), new Vector3(0.5f, 2.6f, 0.9f), rock);
            PetRoom.Box(crevice, "CaveGatePostE", InCrevice(2.75f, -l - 0.4f, 1.3f), new Vector3(0.5f, 2.6f, 0.9f), rock);
            PetRoom.Box(crevice, "CaveGateSlab", InCrevice(1.6f, -l - 0.35f, 1.15f), new Vector3(1.8f, 2.3f, 0.35f), slab);
            PetRoom.Box(crevice, "CaveGateBolt", InCrevice(1.0f, -l - 0.1f, 0.55f), new Vector3(2.2f, 0.16f, 0.16f), wood);
            // 寶箱的高台（西南角）
            PetRoom.Box(crevice, "CaveChestLedge", InCrevice(-3.1f, -5.6f, ChestLedge / 2f), new Vector3(1.6f, ChestLedge, 1.4f), rock);
            var chest = PetRoom.Box(crevice, "CaveChest", InCrevice(-3.1f, -5.6f, ChestLedge + 0.2f), new Vector3(0.7f, 0.4f, 0.5f), wood);
            Object.DestroyImmediate(chest.GetComponent<Collider>());
            var lid = PetRoom.Box(crevice, "CaveChestLid", InCrevice(-3.1f, -5.6f, ChestLedge + 0.45f), new Vector3(0.74f, 0.1f, 0.54f), wood);
            Object.DestroyImmediate(lid.GetComponent<Collider>());
        }
    }
}
