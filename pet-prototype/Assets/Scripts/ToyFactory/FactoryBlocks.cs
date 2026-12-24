using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    /// <summary>灰盒用的色塊。顏色代表用途，不代表最後的美術。</summary>
    public enum BlockTone { Ground, Home, Path, House, Landmark, Scrap, Belt, Rail, Safe, Treasure, Dig, Movable, Enemy, Sealed, Wall }

    /// <summary>
    /// 蓋灰盒的小工具。碰撞放在色塊本身，GPT 之後可以把外觀換掉、留下碰撞。
    /// 表面有 1 公尺的格線，走起來才判斷得出大小和距離。
    /// </summary>
    public sealed class FactoryBlocks
    {
        private const int GridPixels = 128;
        private static readonly Color[] Tones =
        {
            new Color(0.62f, 0.62f, 0.60f), new Color(0.80f, 0.68f, 0.52f), new Color(0.86f, 0.82f, 0.72f),
            new Color(0.66f, 0.72f, 0.78f), new Color(0.90f, 0.56f, 0.50f), new Color(0.56f, 0.55f, 0.60f),
            new Color(0.34f, 0.37f, 0.44f), new Color(0.72f, 0.74f, 0.78f), new Color(0.45f, 0.78f, 0.52f),
            new Color(1.00f, 0.80f, 0.20f), new Color(0.50f, 0.33f, 0.20f), new Color(0.30f, 0.55f, 0.95f),
            new Color(0.88f, 0.22f, 0.22f), new Color(0.20f, 0.18f, 0.22f), new Color(0.70f, 0.72f, 0.74f),
        };

        private readonly Dictionary<BlockTone, Material> materials = new Dictionary<BlockTone, Material>();
        private readonly List<Object> owned = new List<Object>();
        private Texture2D grid;
        private Font font;

        /// <summary>大片地板：鏡頭被擋的時候不能變透明，不然會像踩在空中。</summary>
        public readonly HashSet<Collider> Floors = new HashSet<Collider>();

        public Material Of(BlockTone tone)
        {
            if (materials.TryGetValue(tone, out var made)) return made;
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Greybox " + tone, color = Tones[(int)tone] };
            material.SetTexture("_BaseMap", Grid());
            material.SetFloat("_Smoothness", 0.05f);
            materials[tone] = material;
            owned.Add(material);
            return material;
        }

        private Texture2D Grid()
        {
            if (grid != null) return grid;
            grid = new Texture2D(GridPixels, GridPixels, TextureFormat.RGBA32, true) { name = "Greybox grid", wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
            var pixels = new Color[GridPixels * GridPixels];
            for (int i = 0; i < pixels.Length; i++)
            {
                bool line = i % GridPixels < 2 || i / GridPixels < 2;
                pixels[i] = line ? new Color(0.78f, 0.78f, 0.78f) : Color.white;
            }
            grid.SetPixels(pixels);
            grid.Apply();
            owned.Add(grid);
            return grid;
        }

        /// <param name="center">底面中心。</param>
        public GameObject Box(Transform parent, string name, Vector3 center, Vector3 size, BlockTone tone, float yaw = 0f, bool solid = true)
        {
            return Slab(parent, name, center + Vector3.up * size.y * 0.5f, size, Quaternion.Euler(0f, yaw, 0f), tone, solid);
        }

        /// <param name="middle">正中心。</param>
        public GameObject Slab(Transform parent, string name, Vector3 middle, Vector3 size, Quaternion turn, BlockTone tone, bool solid = true)
        {
            var made = Shape(parent, name, BoxMesh(size), tone);
            made.transform.localPosition = middle;
            made.transform.localRotation = turn;
            if (solid) made.AddComponent<BoxCollider>().size = size;
            return made;
        }

        public GameObject Drum(Transform parent, string name, Vector3 bottom, float radius, float height, BlockTone tone, bool solid = true)
        {
            var mesh = DrumMesh(radius, height);
            var made = Shape(parent, name, mesh, tone);
            made.transform.localPosition = bottom;
            if (solid)
            {
                var hull = made.AddComponent<MeshCollider>();
                hull.convex = true;
                hull.sharedMesh = mesh;
            }
            return made;
        }

        /// <summary>兩點之間的走道；兩點都是走道表面的高度。</summary>
        public GameObject Walkway(Transform parent, string name, Vector3 from, Vector3 to, float width, BlockTone tone, bool rails = false)
        {
            // 0.32 m 時在斜坡上斜斜地走會慢慢爬過去掉下來；0.5 m 走不上去，但跳得過
            const float thick = 0.25f, railHeight = 0.5f, railWide = 0.14f;
            var along = to - from;
            var turn = Quaternion.LookRotation(along);
            var middle = (from + to) * 0.5f - turn * Vector3.up * thick * 0.5f;
            var deck = Slab(parent, name, middle, new Vector3(width, thick, along.magnitude), turn, tone);
            if (rails)
                foreach (int side in new[] { -1, 1 })
                    Slab(deck.transform, "Rail", new Vector3(side * (width - railWide) * 0.5f, (thick + railHeight) * 0.5f, 0f),
                        new Vector3(railWide, railHeight, along.magnitude), Quaternion.identity, BlockTone.Rail);
            return deck;
        }

        /// <summary>白字加深色影子：背景有淺有深，單一顏色一定有地方看不到。</summary>
        public TextMesh Label(Transform parent, string text, Vector3 at, float size, Color colour)
        {
            if (font == null) font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft JhengHei", "PingFang TC", "Noto Sans CJK TC" }, 48);
            var made = new GameObject("Label " + text);
            made.transform.SetParent(parent, false);
            made.transform.localPosition = at;
            var words = made.AddComponent<TextMesh>();
            words.text = text;
            words.font = font;
            words.fontSize = 48;
            words.characterSize = size * 0.1f;
            words.anchor = TextAnchor.MiddleCenter;
            words.alignment = TextAlignment.Center;
            words.color = colour;
            var look = made.GetComponent<MeshRenderer>();
            look.sharedMaterial = font.material;
            look.sortingOrder = 1;
            if (colour == Color.white)
            {
                var shadow = Label(made.transform, text, new Vector3(size * 0.05f, -size * 0.05f, 0.01f), size, new Color(0.08f, 0.08f, 0.12f, 1f));
                shadow.GetComponent<MeshRenderer>().sortingOrder = 0;
            }
            return words;
        }

        public void Release()
        {
            foreach (var item in owned)
                if (Application.isPlaying) Object.Destroy(item); else Object.DestroyImmediate(item);
            owned.Clear();
            materials.Clear();
        }

        private GameObject Shape(Transform parent, string name, Mesh mesh, BlockTone tone)
        {
            owned.Add(mesh);
            var made = new GameObject(name);
            made.transform.SetParent(parent, false);
            made.AddComponent<MeshFilter>().sharedMesh = mesh;
            made.AddComponent<MeshRenderer>().sharedMaterial = Of(tone);
            return made;
        }

        // 內建方塊放大時格線會跟著拉長，所以自己做：UV 直接等於公尺。
        private static Mesh BoxMesh(Vector3 size)
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int axis = 0; axis < 3; axis++)
                foreach (int side in new[] { -1, 1 })
                {
                    Vector3 normal = Vector3.zero, across = Vector3.zero, up = Vector3.zero;
                    normal[axis] = side;
                    across[axis == 0 ? 2 : 0] = 1f;
                    up[axis == 1 ? 2 : 1] = 1f;
                    float wide = Vector3.Dot(across, size), tall = Vector3.Dot(up, size);
                    int first = points.Count;
                    foreach (var corner in new[] { new Vector2(-1, -1), new Vector2(-1, 1), new Vector2(1, 1), new Vector2(1, -1) })
                    {
                        points.Add(normal * size[axis] * 0.5f + across * corner.x * wide * 0.5f + up * corner.y * tall * 0.5f);
                        normals.Add(normal);
                        uvs.Add(new Vector2((corner.x + 1f) * wide, (corner.y + 1f) * tall) * 0.5f);
                    }
                    bool outward = Vector3.Dot(Vector3.Cross(up, across), normal) > 0f;
                    triangles.AddRange(outward
                        ? new[] { first, first + 1, first + 2, first, first + 2, first + 3 }
                        : new[] { first, first + 2, first + 1, first, first + 3, first + 2 });
                }
            return Finish("Greybox box", points, normals, uvs, triangles);
        }

        private static Mesh DrumMesh(float radius, float height)
        {
            const int sides = 28;
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int i = 0; i <= sides; i++)
            {
                float angle = i * Mathf.PI * 2f / sides;
                var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                for (int level = 0; level < 2; level++)
                {
                    points.Add(outward * radius + Vector3.up * height * level);
                    normals.Add(outward);
                    uvs.Add(new Vector2(angle * radius, height * level));
                }
                if (i > 0)
                {
                    int now = i * 2;
                    triangles.AddRange(new[] { now - 2, now - 1, now + 1, now - 2, now + 1, now });
                }
            }
            for (int level = 0; level < 2; level++)
            {
                int hub = points.Count;
                var normal = level == 1 ? Vector3.up : Vector3.down;
                points.Add(Vector3.up * height * level);
                normals.Add(normal);
                uvs.Add(Vector2.zero);
                for (int i = 0; i <= sides; i++)
                {
                    float angle = i * Mathf.PI * 2f / sides;
                    points.Add(new Vector3(Mathf.Cos(angle) * radius, height * level, Mathf.Sin(angle) * radius));
                    normals.Add(normal);
                    uvs.Add(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
                    if (i == 0) continue;
                    triangles.AddRange(level == 1 ? new[] { hub, hub + i + 1, hub + i } : new[] { hub, hub + i, hub + i + 1 });
                }
            }
            return Finish("Greybox drum", points, normals, uvs, triangles);
        }

        private static Mesh Finish(string name, List<Vector3> points, List<Vector3> normals, List<Vector2> uvs, List<int> triangles)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
