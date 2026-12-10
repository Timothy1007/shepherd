using UnityEngine;

namespace PetProto
{
    /// <summary>壓力板：寵物（或玩家）站上去就算踩著。</summary>
    public sealed class PetPlate
    {
        public const float Radius = 1.0f;
        public Vector3 Center;
        public bool Pressed { get; private set; }
        public bool PressedByPet { get; private set; }
        public Transform Visual;
        public Material Mat, CableMat;

        public void Step(PetGame g)
        {
            PressedByPet = g.Pet.Mode != PetMode.Downed && PetPhys.FlatDist(g.Pet.transform.position, Center) < Radius;
            bool byPlayer = !g.Player.Dead && PetPhys.FlatDist(g.Player.transform.position, Center) < Radius;
            Pressed = PressedByPet || byPlayer;
            PetRoom.SetColor(Mat, Pressed ? new Color(0.35f, 0.9f, 0.4f) : new Color(0.95f, 0.75f, 0.2f));
            PetRoom.SetColor(CableMat, Pressed ? new Color(0.4f, 1f, 0.5f) : new Color(0.25f, 0.25f, 0.27f));
            Visual.position = Center + Vector3.up * (Pressed ? 0.015f : 0.05f);
        }
    }

    /// <summary>柵門：壓力板被踩著才打開；你在門裡面（或門口）時不會關（不會被關在裡面）。</summary>
    public sealed class PetGate
    {
        public Transform T;
        public Collider Col;
        public Vector3 ClosedPos;
        public Bounds Inside, Doorway;
        public float Open01 { get; private set; }
        public bool IsOpen => Open01 > 0.6f;

        public void Step(float dt, PetGame g, PetPlate plate)
        {
            var pp = g.Player.transform.position + Vector3.up;
            bool want = plate.Pressed || Inside.Contains(pp) || (Open01 > 0.05f && Doorway.Contains(pp));
            float prev = Open01;
            Open01 = Mathf.MoveTowards(Open01, want ? 1f : 0f, dt * 2.5f);
            if (Mathf.Approximately(prev, Open01)) return;
            T.position = ClosedPos + Vector3.down * 2.45f * Open01;
            bool solid = Open01 < 0.6f;
            if (Col.enabled != solid) Col.enabled = solid;
            Physics.SyncTransforms();
        }
    }

    /// <summary>物資箱：站在旁邊按住 E 約 1.5 秒打開；被打會中斷。</summary>
    public sealed class PetCrate
    {
        public const float OpenTime = 1.5f, Reach = 1.8f;
        public Vector3 Pos;
        public bool Big;
        public float Progress;
        public bool Opened { get; private set; }
        public Transform Lid;
        /// <summary>有美術素材時：關著／打開的箱子模型（打開就換模型）。</summary>
        public GameObject ClosedModel, OpenModel;

        public void Open()
        {
            Opened = true;
            Progress = OpenTime;
            if (ClosedModel != null) { ClosedModel.SetActive(false); if (OpenModel != null) OpenModel.SetActive(true); }
            if (Lid != null)
            {
                Lid.localPosition += new Vector3(0f, 0.25f, -0.3f);
                Lid.localRotation = Quaternion.Euler(-70f, 0f, 0f);
            }
        }
    }

    /// <summary>會互動的東西的位置（小房間、大地圖各一份）。柵門一律朝南（-z），後面是 4.7×3.4 的小隔間。</summary>
    public struct PetWorldLayout
    {
        public Vector3 Plate, Gate, Exit;
        public (Vector3 pos, bool big)[] Crates;
        /// <summary>true＝小房間（北牆上的出口門）；false＝大地圖（撤離點由 PetMap 蓋）。</summary>
        public bool ArenaExitDoor;
        /// <summary>true＝這張地圖沒有機關（小區域樣品）：壓力板、柵門建好但藏起來。</summary>
        public bool Hidden;

        public static PetWorldLayout Arena => new PetWorldLayout
        {
            Plate = new Vector3(4.5f, 0f, 9.5f),
            Gate = new Vector3(15.5f, 0f, 8.5f),
            Exit = new Vector3(0f, 0f, 11.3f),
            Crates = new[] { (new Vector3(15f, 0.8f, -9.8f), false), (new Vector3(15.5f, 0f, 10.9f), true) },
            ArenaExitDoor = true,
        };
    }

    /// <summary>會互動的東西：壓力板＋柵門（後面有大物資箱）、小物資箱、出口／撤離點。</summary>
    public sealed class PetWorld
    {
        public Vector3 PlatePos, GatePos, ExitPos;
        public PetPlate Plate;
        public PetGate Gate;
        public PetCrate[] Crates;
        public Material ExitMat;

        public static PetWorld Build(Transform root, PetWorldLayout L)
        {
            var w = new PetWorld { PlatePos = L.Plate, GatePos = L.Gate, ExitPos = L.Exit };
            // 壓力板＋連到柵門的電線（踩著時會亮）。
            var plateMat = PetRoom.Mat("Plate", new Color(0.95f, 0.75f, 0.2f));
            var rim = PetRoom.Mat("PlateRim", new Color(0.2f, 0.2f, 0.22f));
            var cable = PetRoom.Mat("Cable", new Color(0.25f, 0.25f, 0.27f));
            var rimGo = PetRoom.Part(root, PrimitiveType.Cylinder, L.Plate + Vector3.up * 0.01f, new Vector3(2.3f, 0.01f, 2.3f), rim);
            var plate = PetRoom.Part(root, PrimitiveType.Cylinder, L.Plate + Vector3.up * 0.05f, new Vector3(2f, 0.03f, 2f), plateMat).transform;
            var b = L.Gate + new Vector3(0f, 0.02f, -0.3f);
            var a = L.Plate + Vector3.up * 0.02f + PetPhys.Flat(b - L.Plate).normalized * 1.1f;
            var mid = (a + b) / 2f; var dir = b - a;
            var cableGo = PetRoom.Part(root, PrimitiveType.Cube, mid, new Vector3(0.12f, 0.02f, dir.magnitude), cable, Quaternion.LookRotation(dir).eulerAngles);
            w.Plate = new PetPlate { Center = L.Plate, Visual = plate, Mat = plateMat, CableMat = cable };

            // 柵門（往地下降下去打開）。
            var gateMat = PetRoom.Mat("Gate", new Color(0.3f, 0.36f, 0.45f));
            var stripe = PetRoom.Mat("GateStripe", new Color(0.95f, 0.8f, 0.2f));
            var gate = PetRoom.Box(root, "Gate", L.Gate + Vector3.up * 1.2f, new Vector3(1.8f, 2.4f, 0.3f), gateMat);
            PetRoom.Part(gate.transform, PrimitiveType.Cube, new Vector3(0f, 0.3f, -0.55f), new Vector3(1.01f, 0.08f, 0.2f), stripe);
            PetRoom.Part(gate.transform, PrimitiveType.Cube, new Vector3(0f, -0.1f, -0.55f), new Vector3(1.01f, 0.08f, 0.2f), stripe);
            w.Gate = new PetGate
            {
                T = gate.transform,
                Col = gate.GetComponent<Collider>(),
                ClosedPos = gate.transform.position,
                Inside = new Bounds(L.Gate + new Vector3(0.1f, 1f, 1.85f), new Vector3(4.7f, 3f, 3.4f)),
                Doorway = new Bounds(L.Gate + new Vector3(0f, 1f, 0f), new Vector3(1.8f, 3f, 1.6f)),
            };

            if (L.Hidden)
            {
                rimGo.SetActive(false); plate.gameObject.SetActive(false); cableGo.SetActive(false); gate.SetActive(false);
            }

            w.Crates = new PetCrate[L.Crates.Length];
            for (int i = 0; i < L.Crates.Length; i++) w.Crates[i] = MakeCrate(root, L.Crates[i].pos, L.Crates[i].big);

            w.ExitMat = PetRoom.Mat("Exit", new Color(0.2f, 0.2f, 0.23f));
            // 小房間的出口門（清完三波才亮）。
            if (L.ArenaExitDoor) PetRoom.Part(root, PrimitiveType.Cube, new Vector3(0f, 1.15f, 11.97f), new Vector3(2.2f, 2.3f, 0.06f), w.ExitMat);
            return w;
        }

        /// <summary>柵門後面的小隔間（左右＋後面三面牆、前面兩段牆夾著柵門）。</summary>
        public static void BuildAlcove(Transform root, Vector3 gate, Material wall)
        {
            float h = PetRoom.WallHeight, t = PetRoom.WallThick;
            PetRoom.Box(root, "AlcoveSide", gate + new Vector3(-2.5f, h / 2f, 1.75f), new Vector3(t, h, 3.5f), wall);
            PetRoom.Box(root, "AlcoveSide", gate + new Vector3(2.75f, h / 2f, 1.75f), new Vector3(t, h, 3.5f), wall);
            PetRoom.Box(root, "AlcoveBack", gate + new Vector3(0.1f, h / 2f, 3.75f), new Vector3(5.7f, h, t), wall);
            PetRoom.Box(root, "AlcoveFront", gate + new Vector3(-1.7f, h / 2f, 0f), new Vector3(1.6f, h, t), wall);
            PetRoom.Box(root, "AlcoveFront", gate + new Vector3(1.85f, h / 2f, 0f), new Vector3(1.9f, h, t), wall);
        }
        private static PetCrate MakeCrate(Transform root, Vector3 pos, bool big)
        {
            var size = big ? new Vector3(1.2f, 0.85f, 0.85f) : new Vector3(0.95f, 0.7f, 0.65f);
            var wood = PetRoom.Mat(big ? "CrateBig" : "CrateSmall", big ? new Color(0.45f, 0.3f, 0.2f) : new Color(0.62f, 0.45f, 0.28f));
            var trim = PetRoom.Mat("CrateTrim", big ? new Color(1f, 0.8f, 0.25f) : new Color(0.35f, 0.75f, 0.9f));
            var closed = PetArt.Spawn(big ? "Env/crate_A_big" : "Env/crate_B_small", root, pos, big ? 5.4f : 5.6f, 0f);
            if (closed != null)
            {
                PetArt.Solid(root, big ? "CrateBig" : "CrateSmall", pos + Vector3.up * (size.y / 2f), size);
                var open = PetArt.Spawn("Env/crate_open", root, pos, big ? 4.6f : 3.6f, 0f);
                open.gameObject.SetActive(false);
                // 物資箱上方的小光點（看得出能開）。
                var glow = PetRoom.Part(closed, PrimitiveType.Sphere, Vector3.up * (big ? 0.32f : 0.24f), Vector3.one * 0.04f, PetArt.Glow(big ? "CrateGlowBig" : "CrateGlow", big ? new Color(1f, 0.8f, 0.25f) : new Color(0.35f, 0.75f, 0.9f), 2.5f));
                glow.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return new PetCrate { Pos = pos, Big = big, ClosedModel = closed.gameObject, OpenModel = open.gameObject };
            }
            var box = PetRoom.Box(root, big ? "CrateBig" : "CrateSmall", pos + Vector3.up * (size.y / 2f), size, wood);
            var lid = new GameObject("Lid").transform;
            lid.SetParent(root, false);
            lid.position = pos + Vector3.up * (size.y + 0.08f);
            PetRoom.Part(lid, PrimitiveType.Cube, Vector3.zero, new Vector3(size.x + 0.06f, 0.16f, size.z + 0.06f), trim);
            return new PetCrate { Pos = pos, Big = big, Lid = lid };
        }
    }
}
