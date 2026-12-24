using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PetProto.ToyFactory
{
    /// <summary>
    /// 第一座箱庭的灰盒（docs/design/TOY_FACTORY_GREYBOX.md）。單位公尺，+Z 是從家門口看出去的方向。
    /// 家在南邊，聚落在北邊，東邊低一層是零件堆場；輸送帶從堆場爬高，跨過聚落的主路，寶物在盡頭。
    /// </summary>
    public sealed partial class FactoryWorld
    {
        // 高度：聚落 0、堆場低 4.5、輸送帶高 5。從家裡走到門口，平視就看得到輸送帶盡頭的寶物。
        public const float YardLevel = -4.5f, LineLevel = 5f;
        public const float CliffX = 22f;          // 聚落和堆場的交界
        private const float FallLevel = -9f, DeepFallLevel = -20f;   // 掉到這麼低＝跑出地圖了；08 工廠深處本來就在 −14

        public static readonly Vector3 Start = new Vector3(-2f, 0.12f, 0f);
        public static readonly Vector3 Plaza = new Vector3(2f, 0f, 19f);
        public static readonly Vector3 LineFoot = new Vector3(50f, YardLevel, 36f);
        public static readonly Vector3 LineTop = new Vector3(24f, LineLevel, 36f);
        public static readonly Vector3 Corner = new Vector3(21f, LineLevel, 14f);
        public static readonly Vector3 GapFrom = new Vector3(12.4f, LineLevel, 17.2f);
        public static readonly Vector3 GapTo = new Vector3(11f, LineLevel, 17.72f);   // 空 1.5 m：平地跳得過（最遠約 2.2 m）
        public static readonly Vector3 TreasureAt = new Vector3(0f, LineLevel, 21.5f);
        // 燈掛在平台南邊外側：從家門、廣場、輸送帶轉角都看得到，站在平台邊緣拿
        public static readonly Vector3 LampAt = new Vector3(0f, 5.55f, 18.95f), LampReach = new Vector3(0f, LineLevel, 20.2f);
        public static readonly Vector3 SideTreasureAt = new Vector3(54.2f, -1.2f, 8.8f);
        public static readonly Vector3 HomeSpot = new Vector3(2.6f, 0.12f, -2.6f);

        public readonly Transform Root;
        public readonly FactoryBlocks Blocks = new FactoryBlocks();
        public readonly List<TextMesh> Labels = new List<TextMesh>();
        public Transform Treasure { get; private set; }
        public Transform SideTreasure { get; private set; }
        public TextMesh LampLabel { get; private set; }

        public FactoryWorld(Transform parent)
        {
            Root = new GameObject("ToyFactory").transform;
            Root.SetParent(parent, false);
            BuildHall(Group("Hall"));
            BuildHome(Group("Home"));
            BuildVillage(Group("Village"));
            BuildYard(Group("Yard"));
            BuildLine(Group("Line"));
        }

        /// <summary>玩具盒裡面。</summary>
        public static bool InHome(Vector3 at) => at.x > -4.5f && at.x < 4.5f && at.z > -5f && at.z < 3f && at.y < 4f;

        /// <summary>各區高低不同，墜落線要分區看。</summary>
        public static float FallLevelAt(Vector3 at) => at.x > CliffX && at.z < -6f ? DeepFallLevel : FallLevel;

        private Transform Group(string name)
        {
            var made = new GameObject(name).transform;
            made.SetParent(Root, false);
            return made;
        }

        private void Floor(GameObject made) => Blocks.Floors.Add(made.GetComponent<Collider>());

        private void Say(Transform area, string text, Vector3 at, float size = 0.55f) =>
            Labels.Add(Blocks.Label(area, text, at, size * 1.5f, Color.white));

        private void BuildHall(Transform area)
        {
            Floor(Blocks.Slab(area, "Village ground", new Vector3(4f, -2.75f, 17f), new Vector3(36f, 5.5f, 50f), Quaternion.identity, BlockTone.Ground));
            Floor(Blocks.Slab(area, "Yard ground", new Vector3(41f, YardLevel - 0.5f, 23f), new Vector3(38f, 1f, 38f), Quaternion.identity, BlockTone.Ground));
            const float low = -5.5f, tall = 19f;
            Blocks.Box(area, "Wall west", new Vector3(-14.5f, low, 17f), new Vector3(1f, tall, 52f), BlockTone.Wall);
            Blocks.Box(area, "Wall north", new Vector3(23f, low, 42.5f), new Vector3(76f, tall, 1f), BlockTone.Wall);
            Blocks.Box(area, "Wall east", new Vector3(60.5f, low, 23f), new Vector3(1f, tall, 40f), BlockTone.Wall);
            Blocks.Box(area, "Wall south", new Vector3(4f, low, -8.5f), new Vector3(38f, tall, 1f), BlockTone.Wall);
            Blocks.Box(area, "Wall yard south", new Vector3(41.25f, low, 3.5f), new Vector3(38.5f, tall, 1f), BlockTone.Wall);
            Blocks.Box(area, "Wall corner", new Vector3(22.5f, low, -2.75f), new Vector3(1f, tall, 11.5f), BlockTone.Wall);
            // 高牆的影子會蓋掉半個場景，灰盒先讓路面看得清楚
            foreach (var look in area.GetComponentsInChildren<MeshRenderer>())
                if (look.name.StartsWith("Wall")) look.shadowCastingMode = ShadowCastingMode.Off;
        }

        private void BuildHome(Transform area)
        {
            // 倒在地上的玩具盒：開口朝北，盒蓋往外倒下來就是出口
            const float high = 4.4f;
            Floor(Blocks.Box(area, "Box floor", new Vector3(0f, 0f, -1f), new Vector3(9f, 0.12f, 8f), BlockTone.Home));
            Blocks.Box(area, "Box back", new Vector3(0f, 0f, -4.9f), new Vector3(9f, high, 0.2f), BlockTone.Home);
            Blocks.Box(area, "Box left", new Vector3(-4.4f, 0f, -1f), new Vector3(0.2f, high, 8f), BlockTone.Home);
            Blocks.Box(area, "Box right", new Vector3(4.4f, 0f, -1f), new Vector3(0.2f, high, 8f), BlockTone.Home);
            Blocks.Box(area, "Box top", new Vector3(0f, high, -1f), new Vector3(9f, 0.2f, 8f), BlockTone.Home);
            BuildLid(area);
            Blocks.Box(area, "Bed", new Vector3(-3.2f, 0.12f, -3.4f), new Vector3(1.6f, 0.4f, 2.4f), BlockTone.House);
            Blocks.Drum(area, "Treasure stand", HomeSpot, 0.55f, 0.45f, BlockTone.Path);
            Say(area, "放燈的空位", HomeSpot + Vector3.up * 2f, 0.4f);
        }

        private void BuildVillage(Transform area)
        {
            Floor(Blocks.Box(area, "Path home", new Vector3(-1.4f, 0f, 10f), new Vector3(3.4f, 0.04f, 14f), BlockTone.Path));
            Floor(Blocks.Drum(area, "Plaza", Plaza, 5.2f, 0.05f, BlockTone.Path));
            Floor(Blocks.Box(area, "Main road", new Vector3(14f, 0f, 20f), new Vector3(16f, 0.04f, 3.6f), BlockTone.Path));

            // 地標：大線軸
            var spool = new Vector3(10f, 0f, 29f);
            Blocks.Drum(area, "Spool base", spool, 3.2f, 0.7f, BlockTone.House);
            Blocks.Drum(area, "Spool thread", spool + Vector3.up * 0.7f, 2.4f, 6f, BlockTone.Landmark);
            Blocks.Drum(area, "Spool cap", spool + Vector3.up * 6.7f, 3.2f, 0.7f, BlockTone.House);
            Say(area, "線軸廣場", new Vector3(8.5f, 4.2f, 25.6f), 0.8f);

            // 積木房子：窗洞和招牌留給美術
            // 這兩棟是平屋頂，可以上去探索
            Blocks.Box(area, "Block house", new Vector3(LowRoof.x, 0f, LowRoof.z), new Vector3(4.5f, LowRoof.y, 4.5f), BlockTone.House);
            Blocks.Box(area, "Block house", new Vector3(HighRoof.x, 0f, HighRoof.z), new Vector3(5f, HighRoof.y, 5f), BlockTone.House);
            Blocks.Box(area, "Upper block", HighRoof + new Vector3(0f, 0f, 1.3f), new Vector3(3f, 1.8f, 1.9f), BlockTone.Landmark);
            House(area, new Vector3(-2f, 0f, 30f), new Vector3(4f, 2.8f, 4f), 1.8f);
            House(area, new Vector3(13.5f, 0f, 8.5f), new Vector3(5f, 3f, 4.5f), 1.6f);
            // 離輸送帶 3 m：頂層跟輸送帶一樣高，再近就能跳過整個堆場（最遠跳約 2.5 m）
            House(area, new Vector3(15.2f, 0f, 27.5f), new Vector3(4f, 3.4f, 5f), 0f);
            Blocks.Drum(area, "Round house", new Vector3(8.5f, 0f, 11f), 1.8f, 2.6f, BlockTone.House);

            // 往堆場的積木拱門
            foreach (float z in new[] { 17.4f, 22.6f })
                Blocks.Box(area, "Gate post", new Vector3(17.5f, 0f, z), new Vector3(1.1f, 3f, 1.1f), BlockTone.Landmark);
            Blocks.Box(area, "Gate beam", new Vector3(17.5f, 3f, 20f), new Vector3(1.1f, 0.8f, 6.4f), BlockTone.Landmark);
            Say(area, "→ 零件堆場", new Vector3(16.85f, 3.4f, 20f), 0.55f);

            BuildVillageProps(area);

            // 崖邊矮欄：看得到下面的堆場，也可以直接跳下去
            foreach (var part in new[] { new Vector2(8.5f, 19f), new Vector2(30.5f, 17f) })
                Blocks.Box(area, "Cliff rail", new Vector3(CliffX - 0.2f, 0f, part.x), new Vector3(0.25f, 0.45f, part.y), BlockTone.Rail);
        }

        private void House(Transform area, Vector3 at, Vector3 size, float roof)
        {
            Blocks.Box(area, "Block house", at, size, BlockTone.House);
            if (roof > 0f)
                Blocks.Slab(area, "Roof", at + Vector3.up * size.y, new Vector3(size.x * 0.72f, size.x * 0.72f, size.z + 0.4f), Quaternion.Euler(0f, 0f, 45f), BlockTone.Landmark);
            else
                Blocks.Box(area, "Upper block", at + Vector3.up * size.y, new Vector3(size.x * 0.6f, 1.8f, size.z * 0.6f), BlockTone.Landmark, 18f);
        }

        private void BuildYard(Transform area)
        {
            // 主路：一條斜坡直達底部，再往北到輸送帶
            Floor(Blocks.Walkway(area, "Ramp down", new Vector3(CliffX - 0.1f, 0.02f, 20f), new Vector3(36f, YardLevel, 20f), 4f, BlockTone.Path));
            Floor(Blocks.Box(area, "Yard road", new Vector3(43.5f, YardLevel, 20f), new Vector3(17f, 0.04f, 3.4f), BlockTone.Path));
            Floor(Blocks.Box(area, "Yard road north", new Vector3(52f, YardLevel, 29f), new Vector3(3.4f, 0.04f, 17f), BlockTone.Path));
            Say(area, "零件堆場", new Vector3(43f, YardLevel + 3f, 23.5f), 0.8f);

            // 支路：鈕扣堆 → 傾倒的抽屜 → 斷軌 → 小寶物。每一階 0.6 m，跳一下就上得去
            Blocks.Drum(area, "Buttons 1", new Vector3(38.5f, YardLevel, 15f), 1.4f, 0.6f, BlockTone.Scrap);
            Blocks.Drum(area, "Buttons 2", new Vector3(40f, YardLevel, 12.9f), 1.3f, 1.2f, BlockTone.Scrap);
            Blocks.Drum(area, "Buttons 3", new Vector3(41.8f, YardLevel, 11.2f), 1.2f, 1.8f, BlockTone.Scrap);
            Blocks.Box(area, "Fallen drawers", new Vector3(45.4f, YardLevel, 10f), new Vector3(4.6f, 2.4f, 4.4f), BlockTone.House);
            Drawer(area, new Vector3(45.4f, YardLevel, 13.4f), 0f);
            Blocks.Walkway(area, "Broken rail", new Vector3(47.6f, YardLevel + 2.4f, 9.6f), new Vector3(51f, YardLevel + 2.9f, 9.2f), 1.1f, BlockTone.Belt);
            Blocks.Drum(area, "Button tower", new Vector3(54.2f, YardLevel, 8.8f), 1.8f, 3.3f, BlockTone.Scrap);
            SideTreasure = Prize(area, "Side treasure", SideTreasureAt, 0.38f);
            Say(area, "支路小寶物", SideTreasureAt + Vector3.up * 1.7f, 0.4f);

            // 堆場裡的雜物，讓路線有轉彎，也擋一點視線
            Drawer(area, new Vector3(40f, YardLevel, 27.5f), 25f);
            Blocks.Drum(area, "Loose buttons", new Vector3(46.8f, YardLevel, 31f), 1.7f, 0.5f, BlockTone.Scrap);
            Blocks.Drum(area, "Loose buttons", new Vector3(47.3f, YardLevel + 0.5f, 31.2f), 1.2f, 0.5f, BlockTone.Scrap);
            Blocks.Slab(area, "Leaning rail", new Vector3(56.8f, YardLevel + 1.6f, 26f), new Vector3(0.6f, 0.25f, 6f), Quaternion.Euler(-32f, 0f, 0f), BlockTone.Belt);
            Blocks.Drum(area, "Big button", new Vector3(30f, YardLevel, 30f), 2.6f, 0.8f, BlockTone.Scrap);

            // 之後要放互動的位置，現在只有色塊
            Blocks.Drum(area, "Dig spot", new Vector3(34.5f, YardLevel, 26f), 1f, 0.06f, BlockTone.Dig);
            Say(area, "挖掘點", new Vector3(34.5f, YardLevel + 1.2f, 26f), 0.4f);
            Blocks.Drum(area, "Enemy mark", new Vector3(47f, YardLevel, 25.5f), 0.45f, 1.1f, BlockTone.Enemy, false);
            Say(area, "敵人（還不會動）", new Vector3(47f, YardLevel + 1.7f, 25.5f), 0.4f);
            Crate(area, "W1-05.crate", "箱子", new Vector3(49f, YardLevel, 16.4f), CrateSize, 30f);
            Blocks.Box(area, "Sealed gate", new Vector3(59.8f, YardLevel, 20f), new Vector3(0.6f, 4.6f, 5f), BlockTone.Sealed);
            Say(area, "封閉出口", new Vector3(59.2f, YardLevel + 5.2f, 20f), 0.55f);
        }

        // 倒出來的抽屜：一邊開口，走得進去也走得出來
        private void Drawer(Transform area, Vector3 at, float yaw)
        {
            const float wide = 3.6f, deep = 2.4f, high = 1.3f, board = 0.16f;
            var made = new GameObject("Open drawer").transform;
            made.SetParent(area, false);
            made.localPosition = at;
            made.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Blocks.Box(made, "Side", new Vector3(-wide * 0.5f, 0f, 0f), new Vector3(board, high, deep), BlockTone.House);
            Blocks.Box(made, "Side", new Vector3(wide * 0.5f, 0f, 0f), new Vector3(board, high, deep), BlockTone.House);
            Blocks.Box(made, "Back", new Vector3(0f, 0f, -deep * 0.5f), new Vector3(wide, high, board), BlockTone.House);
        }

        private void BuildLine(Transform area)
        {
            const float wide = 2.4f;
            Blocks.Walkway(area, "Belt up", LineFoot, LineTop, wide, BlockTone.Belt, true);
            Blocks.Box(area, "Turn north", new Vector3(22f, LineLevel - 0.25f, 36f), new Vector3(4.2f, 0.25f, 3.6f), BlockTone.Belt);
            Blocks.Walkway(area, "Belt over road", new Vector3(21f, LineLevel, 34.4f), new Vector3(21f, LineLevel, 15.4f), wide, BlockTone.Belt, true);
            Blocks.Box(area, "Turn south", new Vector3(21f, LineLevel - 0.25f, 14f), new Vector3(3.6f, 0.25f, 3.2f), BlockTone.Belt);

            // 往寶物的最後一段：中間斷了 1.5 m
            var step = (GapFrom - Corner).normalized;
            var nearRail = Vector3.Lerp(Corner, GapFrom, 0.55f);   // 斷口前後不裝欄杆，跳和爬回來才不會被絆住
            Blocks.Walkway(area, "Belt west 1", Corner + step * 1.4f, nearRail, wide, BlockTone.Belt, true);
            Blocks.Walkway(area, "Belt west 2", nearRail, GapFrom, wide, BlockTone.Belt);
            Blocks.Walkway(area, "Belt west 3", GapTo, TreasureAt - step * -1.2f, wide, BlockTone.Belt);
            Blocks.Box(area, "Treasure stand", TreasureAt + Vector3.down * 0.25f, new Vector3(4.4f, 0.25f, 4f), BlockTone.Belt);
            Blocks.Box(area, "Lamp post", new Vector3(0f, LineLevel, 19.8f), new Vector3(0.12f, 1.5f, 0.12f), BlockTone.Rail);
            Blocks.Slab(area, "Lamp arm", new Vector3(0f, LineLevel + 1.45f, 19.35f), new Vector3(0.1f, 0.1f, 1f), Quaternion.identity, BlockTone.Rail, false);
            const float lampSize = 0.5f;
            Treasure = Prize(area, "Night lamp", LampAt - Vector3.up * (lampSize + 0.25f), lampSize);
            Say(area, "小夜燈", LampAt + Vector3.up * 1.3f, 0.9f);
            LampLabel = Labels[Labels.Count - 1];

            // 斷口下面的布：掉下來就在這裡，兩步可以爬回斷口前面
            var side = Vector3.Cross(Vector3.up, step).normalized;
            var middle = (GapFrom + GapTo) * 0.5f;
            float yaw = Quaternion.LookRotation(step).eulerAngles.y;
            const float net = LineLevel - 1.7f;
            Blocks.Slab(area, "Safety cloth", new Vector3(middle.x, net - 0.1f, middle.z), new Vector3(6.6f, 0.2f, 6f), Quaternion.Euler(0f, yaw, 0f), BlockTone.Safe);
            for (int i = 0; i < 2; i++)
            {
                float rise = 0.6f * (i + 1);
                var at = middle - step * (1.0f + i * 1.15f) + side * 2.0f;
                at.y = net;
                Blocks.Box(area, "Climb back", at, new Vector3(1.4f, rise, 1.15f), BlockTone.Safe, yaw);
            }

            // 盡頭往西跳下去：軟墊接住，直接回到聚落。從軟墊跳不回去，所以是單向捷徑
            Blocks.Box(area, "Soft landing", new Vector3(-4.2f, 0f, 21.5f), new Vector3(3.6f, 0.9f, 4f), BlockTone.Safe);
            Say(area, "跳下來回聚落", new Vector3(-3.1f, LineLevel + 0.9f, 21.5f), 0.4f);

            foreach (var foot in new[] { new Vector2(44f, YardLevel), new Vector2(37f, YardLevel), new Vector2(30f, YardLevel) })
                Post(area, foot.x, 36f, foot.y, Mathf.Lerp(YardLevel, LineLevel, (LineFoot.x - foot.x) / (LineFoot.x - LineTop.x)) - 0.3f);
            Post(area, 20.8f, 36f, 0f, LineLevel - 0.25f);
            Post(area, 20.4f, 25f, 0f, LineLevel - 0.25f);
            Post(area, 20.8f, 14f, 0f, LineLevel - 0.25f);
            Post(area, 1.2f, 22.8f, 0f, LineLevel - 0.25f);
            Say(area, "輸送帶 ↑", LineFoot + new Vector3(0.6f, 2.4f, 0f), 0.7f);
        }

        private void Post(Transform area, float x, float z, float from, float to) =>
            Blocks.Box(area, "Post", new Vector3(x, from, z), new Vector3(0.45f, to - from, 0.45f), BlockTone.Rail);

        private Transform Prize(Transform area, string name, Vector3 at, float size)
        {
            var made = Blocks.Slab(area, name, at + Vector3.up * (size + 0.25f), Vector3.one * size, Quaternion.Euler(45f, 0f, 45f), BlockTone.Treasure, false);
            return made.transform;
        }
    }
}
