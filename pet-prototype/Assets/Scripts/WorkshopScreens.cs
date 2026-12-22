using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PetProto
{
    /// <summary>
    /// 第三人稱的鏡頭距離固定，所以會退到牆外、櫃子後面。擋在鏡頭和球之間的那一片（一面牆、一座架子）整片收起來，
    /// 離開就放回去；影子留著，光線不會跟著變。只動顯示，不動碰撞。
    /// 工坊的牆和家具是幾個大網格，第一次打開第三人稱時才照位置切成一片一片。
    /// </summary>
    public sealed class WorkshopScreens
    {
        private const float ShowDelay = 0.25f;          // 放回去等一下，站在交界時不會閃
        private const float FurnitureDelay = 0.15f;     // 走過去一下子的家具不理它
        private const float LensRoom = 0.12f;
        private const float RoofUnderside = 2.62f, CeilingUnderside = 1.95f;

        private sealed class Piece
        {
            public Bounds Box;
            public bool Overhead, Furniture, Hidden;
            public float Change;
            public readonly List<Renderer> Parts = new List<Renderer>();
            public readonly List<ShadowCastingMode> Shadows = new List<ShadowCastingMode>();
        }

        private static readonly string[] FurnitureColliders =
        {
            "RackCol", "GoodsShelfCol", "LowRackCol", "TableCol", "ChairCol", "DeskCol", "JarCol", "VatCol", "WoodpileCol", "GlazeCol", "WheelCol", "WheelSeatCol",
            "StoolCol", "PackCrateCol", "BenchCol", "CupboardCol", "CartCol", "SaggarCol", "SackCol", "ShelfCol0", "ShelfCol1", "PumpkinCol", "HayCol",
        };

        private readonly List<Piece> pieces = new List<Piece>();
        private readonly List<Renderer> tunnel = new List<Renderer>();
        private bool tunnelHidden;
        private readonly Piece kilnBack;

        public WorkshopScreens(Transform root)
        {
            var walls = new List<Piece>
            {
                Wall(-7f, 5f, 4.5f, 5.3f, 3.3f), Wall(-7f, 5f, -5.7f, -4.9f, 3.3f), Wall(-7f, -6.2f, -5f, 4.6f, 3.3f),
                Wall(4.2f, 5f, -5f, -0.05f, 3.3f), Wall(4.2f, 5f, 1.25f, 4.6f, 3.3f), Wall(-3.25f, -2.55f, 1.85f, 2.55f, 3f),
            };
            var kiln = new List<Piece>
            {
                Wall(0.1f, 3.4f, 3.7f, 4.6f, 3.4f, 1.19f), Wall(0.1f, 0.52f, 1.45f, 4.6f, 1.35f),
                Wall(2.98f, 3.4f, 1.45f, 4.6f, 1.35f), Wall(0.5f, 3f, 1.39f, 1.85f, 1.22f),
            };
            kilnBack = kiln[0];
            float cx = PetRuins.CellarO.x;
            var cellar = new List<Piece>
            {
                Wall(cx - 4.9f, cx + 4.9f, 1.78f, 2.15f, 2.2f), Wall(cx - 4.9f, cx + 4.9f, -2.15f, -1.78f, 2.2f),
                Wall(cx - 4.9f, cx - 4.48f, -1.8f, 1.8f, 2.2f), Wall(cx + 4.48f, cx + 4.9f, -1.8f, 1.8f, 2.2f),
            };
            var partition = Wall(cx + 2.4f, cx + 2.9f, -1.8f, 1.8f, 1.5f);
            var roof = new Piece { Overhead = true, Box = Box(-8f, 6f, -6f, 6f, RoofUnderside, 4f) };
            var ceiling = new Piece { Overhead = true, Box = Box(cx - 6f, cx + 6f, -3f, 3f, CeilingUnderside, 3f) };
            var furniture = new List<Piece>();
            foreach (var collider in root.GetComponentsInChildren<Collider>(true))
                if (System.Array.IndexOf(FurnitureColliders, collider.name) >= 0)
                    furniture.Add(new Piece { Furniture = true, Box = collider.bounds });

            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var renderer = filter.GetComponent<Renderer>();
                switch (filter.name)
                {
                    case "RuinWalls": case "WallsUpper": Split(filter, walls, 0f); break;
                    case "Kiln": Split(filter, kiln, 0f); break;
                    case "KilnMantle":
                        var mantle = new Piece { Box = renderer.bounds };
                        Add(mantle, renderer);
                        pieces.Add(mantle);
                        break;
                    case "CellarWalls": Split(filter, cellar, 0.1f); break;
                    case "CellarShell": Split(filter, Before(ceiling, cellar), 0.1f); break;
                    case "CellarPartition": Split(filter, new List<Piece> { partition }, 0f); break;
                    case "RuinRoof": case "RuinRoofShadow": case "HallRafters": case "HangingThings": Add(roof, renderer); break;
                    case "RuinProps": case "RoomToGrow": case "CellarProps": Split(filter, furniture, 0.14f); break;
                    case "Tunnel": case "TunnelCut": tunnel.Add(renderer); break;
                    default:
                        if (filter.transform.parent != root && filter.transform.parent.name != "CellarClay") break;
                        if (filter.name == "GroundVisual" || filter.name == "Grass" || renderer.bounds.size.magnitude > 1.2f) break;
                        foreach (var piece in furniture)   // 架上的陶坯、轆轤上的土
                            if (Holds(piece.Box, renderer.bounds.center, 0.14f)) { Add(piece, renderer); break; }
                        break;
                }
            }
            pieces.AddRange(walls); pieces.AddRange(kiln); pieces.AddRange(cellar); pieces.AddRange(furniture);
            pieces.Add(partition); pieces.Add(roof); pieces.Add(ceiling);
        }

        public void Refresh(Vector3 lens, Vector3 ball, float dt, bool atOnce)
        {
            var toBall = ball - lens;
            float distance = toBall.magnitude;
            var ray = new Ray(lens, toBall / distance);
            foreach (var piece in pieces)
            {
                bool blocks;
                if (piece.Overhead) blocks = lens.y > piece.Box.min.y - LensRoom && Holds(piece.Box, new Vector3(lens.x, piece.Box.center.y, lens.z), 1f);
                else blocks = Holds(piece.Box, lens, LensRoom) || (!Holds(piece.Box, ball, 0f) && piece.Box.IntersectRay(ray, out float at) && at < distance);
                // 視線中心從煙囪下方穿過時，靠鏡的磚仍可能蓋住上半幅。
                if (piece == kilnBack && lens.z > piece.Box.min.z && ball.z < piece.Box.min.z &&
                    lens.x > piece.Box.min.x && lens.x < piece.Box.max.x) blocks = true;
                if (blocks == piece.Hidden) { piece.Change = 0f; continue; }
                piece.Change += dt;
                float wait = !blocks ? ShowDelay : piece.Furniture ? FurnitureDelay : 0f;
                if (atOnce || piece.Change >= wait) Show(piece, !blocks);
            }
            // 站在門口往屋裡看：鏡頭在山洞裡，洞口的岩石會擋住整個畫面
            bool inRock = lens.x > 4.7f && lens.x < 20f && ball.x < 5.2f;
            if (inRock != tunnelHidden) { tunnelHidden = inRock; foreach (var part in tunnel) part.enabled = !inRock; }
        }

        /// <summary>全部放回去（關掉第三人稱、滾出山洞）。</summary>
        public void ShowAll()
        {
            foreach (var piece in pieces) if (piece.Hidden) Show(piece, true);
            foreach (var part in tunnel) if (part != null) part.enabled = true;
            tunnelHidden = false;
        }

        private static void Show(Piece piece, bool on)
        {
            piece.Hidden = !on;
            piece.Change = 0f;
            for (int i = 0; i < piece.Parts.Count; i++)
            {
                var part = piece.Parts[i];
                if (part == null) continue;
                if (piece.Shadows[i] == ShadowCastingMode.Off) part.enabled = on;
                else part.shadowCastingMode = on ? piece.Shadows[i] : ShadowCastingMode.ShadowsOnly;
            }
        }

        private static void Add(Piece piece, Renderer part)
        {
            piece.Parts.Add(part);
            piece.Shadows.Add(part.shadowCastingMode);
        }

        private static List<Piece> Before(Piece first, List<Piece> rest) { var all = new List<Piece> { first }; all.AddRange(rest); return all; }
        private static Piece Wall(float x0, float x1, float z0, float z1, float top, float bottom = -0.2f) => new Piece { Box = Box(x0, x1, z0, z1, bottom, top) };
        private static Bounds Box(float x0, float x1, float z0, float z1, float y0, float y1) { var b = new Bounds(); b.SetMinMax(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1)); return b; }
        private static bool Holds(Bounds box, Vector3 at, float margin) { box.Expand(margin * 2f); return box.Contains(at); }

        /// <summary>把一個大網格照位置切開；不屬於任何一片的三角形留在原來的物件上。</summary>
        private static void Split(MeshFilter source, List<Piece> into, float margin)
        {
            var mesh = source.sharedMesh;
            var vertices = mesh.vertices; var normals = mesh.normals; var colors = mesh.colors; var triangles = mesh.triangles;
            var shares = new List<int>[into.Count + 1];
            for (int i = 0; i < shares.Length; i++) shares[i] = new List<int>();
            var place = source.transform.position;
            for (int t = 0; t < triangles.Length; t += 3)
            {
                var center = place + (vertices[triangles[t]] + vertices[triangles[t + 1]] + vertices[triangles[t + 2]]) / 3f;
                int owner = into.Count;
                for (int i = 0; i < into.Count; i++) if (Holds(into[i].Box, center, margin)) { owner = i; break; }
                shares[owner].Add(triangles[t]); shares[owner].Add(triangles[t + 1]); shares[owner].Add(triangles[t + 2]);
            }
            var renderer = source.GetComponent<Renderer>();
            for (int i = 0; i < shares.Length; i++)
            {
                var part = Take(mesh.name, vertices, normals, colors, shares[i]);
                if (i == into.Count) { source.sharedMesh = part; break; }
                if (shares[i].Count == 0) continue;
                var go = new GameObject(source.name + "Part");
                go.transform.SetParent(source.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = part;
                var copy = go.AddComponent<MeshRenderer>();
                copy.sharedMaterial = renderer.sharedMaterial;
                copy.shadowCastingMode = renderer.shadowCastingMode;
                Add(into[i], copy);
            }
        }

        private static Mesh Take(string name, Vector3[] vertices, Vector3[] normals, Color[] colors, List<int> triangles)
        {
            var map = new Dictionary<int, int>();
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>(triangles.Count);
            foreach (int i in triangles)
            {
                if (!map.TryGetValue(i, out int k)) { map[i] = k = v.Count; v.Add(vertices[i]); n.Add(normals[i]); c.Add(colors[i]); }
                t.Add(k);
            }
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetColors(c); mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
