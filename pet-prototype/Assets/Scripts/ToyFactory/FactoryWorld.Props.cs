using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    // 可以抓、裝、丟的東西，和跟著它們動的盒蓋。位置都在這裡，操作在 FactoryHands。
    public sealed partial class FactoryWorld
    {
        public const string ButtonId = "W1-01.button";
        public const float CrateSize = 0.8f;
        private const float LidLength = 3.4f, LidShut = 48f, LidTime = 0.9f;   // 立著 48 度：看得到遠處的燈，但走不出去
        public static readonly Vector3 ButtonAt = new Vector3(-0.7f, 0.14f, 1.3f);
        public static readonly Vector3 LatchAt = new Vector3(1.2f, 0.12f, 2.4f);
        public static readonly Vector3 AwningAt = new Vector3(-5.35f, 1.65f, 16f);
        public static readonly Vector3 LowRoof = new Vector3(-8.5f, 2.6f, 16f), HighRoof = new Vector3(-9f, 3.6f, 25f);

        public readonly List<FactoryItem> Items = new List<FactoryItem>();
        public readonly List<FactorySocket> Sockets = new List<FactorySocket>();
        public readonly List<FactoryBoard> Boards = new List<FactoryBoard>();
        public readonly List<IThrowTarget> ThrowTargets = new List<IThrowTarget>();
        public FactorySocket Latch { get; private set; }
        public FactoryItem Button { get; private set; }
        public bool LidOpen { get; private set; }

        private Transform lid;
        private float lidDrop;    // 0＝立著，1＝躺平

        public void OpenLid() => LidOpen = true;

        /// <summary>盒蓋往外倒下，變成走出去的橋。</summary>
        public void MoveLid(float dt)
        {
            if (!LidOpen || lidDrop >= 1f) return;
            lidDrop = Mathf.Min(1f, lidDrop + dt / LidTime);
            lid.localRotation = Quaternion.Euler(-LidShut * (1f - lidDrop * lidDrop), 0f, 0f);
            Physics.SyncTransforms();
        }

        private void BuildLid(Transform area)
        {
            lid = new GameObject("Lid hinge").transform;
            lid.SetParent(area, false);
            lid.localPosition = new Vector3(0f, 0.06f, 3.03f);
            lid.localRotation = Quaternion.Euler(-LidShut, 0f, 0f);
            Floor(Blocks.Slab(lid, "Lid", new Vector3(0f, 0f, LidLength * 0.5f), new Vector3(8.5f, 0.12f, LidLength), Quaternion.identity, BlockTone.Home));
            // 兩邊的盒耳：不能從盒蓋旁邊的三角形縫鑽出去
            foreach (int side in new[] { -1, 1 })
                Blocks.Box(area, "Box flap", new Vector3(side * 4.4f, 0f, 4.2f), new Vector3(0.2f, 2.7f, 2.4f), BlockTone.Home);

            Button = Small(area, Blocks.Drum(area, "Wooden button", ButtonAt, 0.18f, 0.1f, BlockTone.Movable), ButtonId, "木扣", new Vector3(0.36f, 0.1f, 0.36f));
            Blocks.Box(area, "Latch post", LatchAt, new Vector3(0.34f, 0.55f, 0.34f), BlockTone.Landmark);
            var point = new GameObject("Latch").transform;
            point.SetParent(area, false);
            point.localPosition = LatchAt + Vector3.up * 0.56f;
            Latch = new FactorySocket(ButtonId, "扣座", point);
            Latch.OnFilled += OpenLid;
            Sockets.Add(Latch);
            ThrowTargets.Add(Latch);
            Say(area, "扣座", LatchAt + Vector3.up * 1.15f, 0.3f);
        }

        private void BuildVillageProps(Transform area)
        {
            // 搬箱：長箱和方箱一起擋在往堆場的拱門口。搬開、推開或跳過去都可以
            Crate(area, "W1-02.long-crate", "長箱", new Vector3(17.5f, 0f, 19.4f), 2.4f, 90f);
            Crate(area, "W1-02.gate-crate", "箱子", new Vector3(17.5f, 0f, 21.25f), CrateSize, 0f);
            // 墊高：把箱子放到雨棚旁邊，箱子 → 雨棚 → 矮屋頂 → 木板 → 高屋頂
            Crate(area, "W1-02.roof-crate", "箱子", new Vector3(-4.2f, 0f, 12.4f), CrateSize, 15f);
            Say(area, "雨棚：墊個箱子上得去", AwningAt + new Vector3(0.4f, 1.1f, -1.6f), 0.35f);
            Blocks.Box(area, "Awning", AwningAt + Vector3.down * 0.12f, new Vector3(1.8f, 0.12f, 2.6f), BlockTone.Landmark);
            foreach (float z in new[] { -1.15f, 1.15f })
                Blocks.Box(area, "Awning post", new Vector3(AwningAt.x + 0.78f, 0f, AwningAt.z + z), new Vector3(0.12f, AwningAt.y - 0.12f, 0.12f), BlockTone.Rail);
            Blocks.Walkway(area, "Roof plank", LowRoof + new Vector3(-0.4f, 0f, 2.1f), HighRoof + new Vector3(-0.9f, 0f, -2.3f), 1.1f, BlockTone.Path);
            Toy(area, "W1-02.roof-toy", "屋頂的小皮球", HighRoof + new Vector3(1.6f, 0f, -1.8f), 0.16f);
            Blocks.Box(area, "Shipping note", HighRoof + new Vector3(0.4f, 0f, -0.6f), new Vector3(0.9f, 0.7f, 0.06f), BlockTone.Path);
            Say(area, "出貨單　編號：■■■", HighRoof + new Vector3(0.4f, 1.1f, -0.7f), 0.35f);

            // 丟東西：三個靶，一個比一個遠、比一個高
            for (int i = 0; i < 3; i++)
                Toy(area, $"W1-02.spool-{i + 1}", "空線軸", new Vector3(1.6f + i * 0.9f, 0.05f, 23.4f), 0.15f);
            Board(area, new Vector3(1.4f, 0f, 26.6f), 1.0f);
            Board(area, new Vector3(3.3f, 0f, 28f), 1.8f);
            Board(area, new Vector3(5.2f, 0f, 30f), 2.8f);
            Say(area, "丟丟看", new Vector3(3.3f, 3f, 28f), 0.45f);
        }

        private void Board(Transform area, Vector3 foot, float high)
        {
            Blocks.Box(area, "Board post", foot, new Vector3(0.12f, high, 0.12f), BlockTone.Rail);
            var face = Blocks.Slab(area, "Board", foot + Vector3.up * high, new Vector3(0.8f, 0.8f, 0.12f), Quaternion.identity, BlockTone.Enemy);
            var board = new FactoryBoard(face.GetComponent<Renderer>(), Blocks.Of(BlockTone.Treasure));
            Boards.Add(board);
            ThrowTargets.Add(board);
        }

        private void Crate(Transform area, string id, string title, Vector3 at, float wide, float yaw)
        {
            var size = new Vector3(wide, CrateSize, CrateSize);
            var made = Blocks.Box(area, title, at, size, BlockTone.Movable, yaw);
            Items.Add(FactoryItem.Attach(made, id, title, ItemWeight.Large, size));
        }

        private void Toy(Transform area, string id, string title, Vector3 at, float radius)
        {
            var made = Blocks.Box(area, title, at, Vector3.one * radius * 2f, BlockTone.Movable);
            Small(area, made, id, title, Vector3.one * radius * 2f);
        }

        private FactoryItem Small(Transform area, GameObject made, string id, string title, Vector3 size)
        {
            var item = FactoryItem.Attach(made, id, title, ItemWeight.Small, size);
            Items.Add(item);
            return item;
        }
    }
}
