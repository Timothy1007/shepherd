using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 灰盒房間：36×24 m、中間一道有缺口的矮牆、四根柱子、幾堆箱子、東南角有斜坡的高台、東北角有柵門的小隔間。
    /// 會互動的東西（壓力板、柵門、物資箱、出口）在 PetWorld；石頭、桶子在 PetProp。
    /// </summary>
    public static class PetRoom
    {
        public const float Width = 36f, Depth = 24f, WallHeight = 2.4f, WallThick = 0.5f, SouthWallHeight = 0.9f;
        public static readonly Vector3 PlayerStart = new Vector3(0f, 0.05f, -5f);

        public static Transform Build(Transform parent)
        {
            var root = new GameObject("Room").transform;
            root.SetParent(parent, false);
            var floor = Mat("Floor", new Color(0.56f, 0.55f, 0.52f));
            var wall = Mat("Wall", new Color(0.38f, 0.37f, 0.4f));
            var pillar = Mat("Pillar", new Color(0.46f, 0.44f, 0.48f));
            var crate = Mat("Crate", new Color(0.55f, 0.4f, 0.26f));
            var stage = Mat("Stage", new Color(0.48f, 0.5f, 0.45f));

            float hw = Width / 2f, hd = Depth / 2f;
            Box(root, "Floor", new Vector3(0f, -0.25f, 0f), new Vector3(Width, 0.5f, Depth), floor);
            Box(root, "WallN", new Vector3(0f, WallHeight / 2f, hd + WallThick / 2f), new Vector3(Width + WallThick * 2f, WallHeight, WallThick), wall);
            // 南牆做矮（鏡頭從南邊看過來，高牆會擋住玩家）。
            Box(root, "WallS", new Vector3(0f, SouthWallHeight / 2f, -hd - WallThick / 2f), new Vector3(Width + WallThick * 2f, SouthWallHeight, WallThick), wall);
            Box(root, "WallE", new Vector3(hw + WallThick / 2f, WallHeight / 2f, 0f), new Vector3(WallThick, WallHeight, Depth), wall);
            Box(root, "WallW", new Vector3(-hw - WallThick / 2f, WallHeight / 2f, 0f), new Vector3(WallThick, WallHeight, Depth), wall);
            // 中間一道矮牆，留兩個缺口（試寵物繞路）。
            Box(root, "MidWall", new Vector3(-9f, 0.6f, 2f), new Vector3(10f, 1.2f, 0.5f), wall);
            Box(root, "MidWall", new Vector3(5.5f, 0.6f, 2f), new Vector3(9f, 1.2f, 0.5f), wall);
            // 四根柱子。
            foreach (var p in new[] { new Vector3(-8f, 0f, -5f), new Vector3(8f, 0f, -5f), new Vector3(-8f, 0f, 7f), new Vector3(8f, 0f, 7f) })
                Box(root, "Pillar", p + Vector3.up * 1.5f, new Vector3(1.1f, 3f, 1.1f), pillar);
            // 幾堆箱子。
            foreach (var c in new[] { new Vector3(-13f, 0f, -8f), new Vector3(-12.1f, 0f, -8.4f), new Vector3(-12.6f, 0.8f, -8.2f), new Vector3(-3f, 0f, 9f), new Vector3(3f, 0f, -3f) })
                Box(root, "Crate", c + Vector3.up * 0.4f, Vector3.one * 0.8f, crate);
            // 角落的高台＋斜坡。
            Box(root, "Stage", new Vector3(13.5f, 0.4f, -8.5f), new Vector3(7f, 0.8f, 5f), stage);
            Box(root, "Ramp", new Vector3(8.6f, 0.4f, -8.5f), new Vector3(3.2f, 0.12f, 3f), stage, new Vector3(0f, 0f, 14.5f));
            // 東北角的小隔間（柵門在 PetWorld 裡，門口 x 14.6～16.4）。
            Box(root, "AlcoveSide", new Vector3(13f, WallHeight / 2f, 10.25f), new Vector3(WallThick, WallHeight, 3.5f), wall);
            Box(root, "AlcoveFront", new Vector3(13.8f, WallHeight / 2f, 8.5f), new Vector3(1.6f, WallHeight, WallThick), wall);
            Box(root, "AlcoveFront", new Vector3(17.2f, WallHeight / 2f, 8.5f), new Vector3(1.6f, WallHeight, WallThick), wall);
            Physics.SyncTransforms();
            return root;
        }

        /// <summary>石頭的位置（丟出去之後掉在哪就在哪，可以再撿）。</summary>
        public static readonly Vector3[] RockSpots =
        {
            new Vector3(-2.5f, 0f, -6f), new Vector3(2.5f, 0f, -6.5f), new Vector3(-10f, 0f, -2f), new Vector3(6f, 0f, 5f),
            new Vector3(-12f, 0f, 7f), new Vector3(11f, 0f, -3f), new Vector3(-6f, 0f, 8f), new Vector3(12.5f, 0.8f, -9.5f),
        };
        /// <summary>桶子的位置（每波結束補回來）。</summary>
        public static readonly Vector3[] BarrelSpots =
        {
            new Vector3(-6f, 0f, -9f), new Vector3(5f, 0f, -1f), new Vector3(11f, 0f, 5f), new Vector3(-14f, 0f, 3f), new Vector3(0f, 0f, 4.5f),
        };
        /// <summary>怪物出生點（挑離玩家遠的）。</summary>
        public static readonly Vector3[] SpawnPoints =
        {
            new Vector3(-16f, 0.05f, -9.5f), new Vector3(-16f, 0.05f, 9f), new Vector3(16.5f, 0.05f, 4f), new Vector3(-16f, 0.05f, 0f),
            new Vector3(0f, 0.05f, 10f), new Vector3(5f, 0.05f, -10.5f), new Vector3(-6f, 0.05f, 6f), new Vector3(9f, 0.05f, 10.5f),
        };

        /// <summary>純外觀的形狀（拿掉碰撞）。</summary>
        public static GameObject Part(Transform parent, PrimitiveType type, Vector3 localPos, Vector3 localScale, Material m, Vector3? euler = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            go.transform.localScale = localScale;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        public static Color GetColor(Material m) => m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.HasProperty("_Color") ? m.color : Color.white;

        public static void SetColor(Material m, Color c)
        {
            if (m.HasProperty("_BaseColor")) { if (m.GetColor("_BaseColor") != c) m.SetColor("_BaseColor", c); }
            else if (m.HasProperty("_Color")) m.color = c;
        }

        public static Material Mat(string name, Color c)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(sh) { name = name };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            m.color = c;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
            return m;
        }

        public static GameObject Box(Transform parent, string name, Vector3 center, Vector3 size, Material m, Vector3? euler = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.rotation = Quaternion.Euler(euler ?? Vector3.zero);
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }
    }
}
