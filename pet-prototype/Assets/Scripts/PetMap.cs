using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 半開放大地圖（使用者 2026-12-09：地圖大一點、有生態；怪有聚落和地盤，不會一直追你；也有野生的怪）。
    /// 96×72 m，分區：
    ///   南：營地（出發點，安全）。      西：森林（樹、野生草食獸）。
    ///   西北：衝撞怪聚落（小屋、3 隻）。  東南：遠程怪巢穴（高台、3 隻）。
    ///   中：遺跡（壓力板＋柵門＋大物資箱）。北：守衛聚落（2 衝撞＋1 遠程），擋在撤離點前面，可以繞路。
    /// 一趟：收集材料（物資箱、打怪），到北邊撤離點站 3 秒＝撤離成功。
    /// 外觀：KayKit 模型（樹、小屋、岩壁、山）＋程式畫的地面（草地、泥土地盤、沙路）＋草叢。模型沒有碰撞，碰撞是另外放的隱形箱子。
    /// </summary>
    public static class PetMap
    {
        public const float Width = 96f, Depth = 72f;

        public sealed class CampDef
        {
            public string Name;
            public Vector3 Center;
            public float Radius;
            public (EnemyKind kind, Vector3 pos)[] Members;
        }

        public sealed class Layout
        {
            public Vector3 PlayerStart;
            public PetWorldLayout World;
            public readonly List<CampDef> Camps = new List<CampDef>();
            public readonly List<Vector3> Grazers = new List<Vector3>();
            public readonly List<Vector3> Rocks = new List<Vector3>();
            public readonly List<Vector3> Barrels = new List<Vector3>();
            /// <summary>地圖上的地名（畫面上靠近時顯示）。</summary>
            public readonly List<(string name, Vector3 pos)> Labels = new List<(string, Vector3)>();
        }

        public static readonly Vector3 Extraction = new Vector3(0f, 0f, 31f);
        public const float ExtractRadius = 2.5f;

        private static readonly Vector3 ChargerCamp = new Vector3(-28f, 0f, 21f), SpitterNest = new Vector3(32f, 0f, -14f), GuardCamp = new Vector3(9f, 0f, 24f);
        private static readonly Vector3 StartPos = new Vector3(0f, 0f, -29f), ForestCrate = new Vector3(-38f, 0f, -18f);
        /// <summary>沙路（一段一段的折線）。</summary>
        private static readonly Vector3[][] Paths =
        {
            new[] { new Vector3(0f, 0f, -29f), new Vector3(0f, 0f, -14f), new Vector3(-3f, 0f, -1f), new Vector3(1f, 0f, 12f), new Vector3(0f, 0f, 31f) },
            new[] { new Vector3(-3f, 0f, -1f), new Vector3(-14f, 0f, 10f), new Vector3(-22f, 0f, 16f) },
            new[] { new Vector3(0f, 0f, -14f), new Vector3(14f, 0f, -12f), new Vector3(23f, 0f, -14f) },
            new[] { new Vector3(-6f, 0f, -24f), new Vector3(-20f, 0f, -20f), new Vector3(-34f, 0f, -18f) },
        };

        private static bool art;
        /// <summary>高的東西（樹、小屋、帳篷）：擋在鏡頭和角色中間時會變透明（只留影子）。</summary>
        public static readonly List<Renderer> Occluders = new List<Renderer>();
        private static Material stoneMat;

        public static Layout Build(Transform parent)
        {
            var root = new GameObject("Map").transform;
            root.SetParent(parent, false);
            var L = new Layout { PlayerStart = new Vector3(0f, 0.05f, -29f) };
            art = PetArt.Available;
            Occluders.Clear();
            var rng = new System.Random(7);

            stoneMat = PetArt.NoiseMat("Stone", new Color(0.48f, 0.47f, 0.5f), new Color(0.66f, 0.64f, 0.62f), 5f);
            var wallMat = PetArt.NoiseMat("Cliff", new Color(0.42f, 0.4f, 0.42f), new Color(0.58f, 0.56f, 0.55f), 4f);
            var plat = PetArt.NoiseMat("Platform", new Color(0.45f, 0.42f, 0.4f), new Color(0.6f, 0.55f, 0.48f), 6f);

            float hw = Width / 2f, hd = Depth / 2f, h = PetRoom.WallHeight, t = PetRoom.WallThick;
            BuildGround(root);
            PetArt.Solid(root, "EdgeN", new Vector3(0f, h / 2f, hd + t / 2f), new Vector3(Width + 2f * t, h, t));
            PetArt.Solid(root, "EdgeS", new Vector3(0f, PetRoom.SouthWallHeight / 2f, -hd - t / 2f), new Vector3(Width + 2f * t, PetRoom.SouthWallHeight, t));
            PetArt.Solid(root, "EdgeE", new Vector3(hw + t / 2f, h / 2f, 0f), new Vector3(t, h, Depth));
            PetArt.Solid(root, "EdgeW", new Vector3(-hw - t / 2f, h / 2f, 0f), new Vector3(t, h, Depth));
            BuildBorder(root, rng, wallMat);

            // ── 營地（南，出發點）──
            AddOccluder(Model(root, "Env/tent", new Vector3(-3.5f, 0f, -31.5f), 5.5f, 20f, new Vector3(2.6f, 2f, 2.6f)));
            Model(root, "Env/building_well_red", new Vector3(4f, 0f, -32f), 3f, -30f, new Vector3(1.8f, 2f, 1.8f));
            Model(root, "Env/wheelbarrow", new Vector3(5.5f, 0f, -28.5f), 4f, 60f);
            Model(root, "Env/crate_A_big", new Vector3(-6f, 0f, -29f), 4.2f, 10f, new Vector3(0.9f, 0.9f, 0.9f));
            Model(root, "Env/crate_A_small", new Vector3(-6.2f, 0.88f, -29.1f), 4f, 35f);
            Model(root, "Env/sack", new Vector3(-5f, 0f, -30.5f), 5f, 0f);
            Model(root, "Env/flag_blue", new Vector3(2.5f, 0f, -25f), 6f, 90f);
            Model(root, "Env/flag_blue", new Vector3(-2.5f, 0f, -25f), 6f, 90f);
            L.Labels.Add(("營地", new Vector3(0f, 0f, -26f)));

            // ── 幾道岩壁（石牆），把地圖切出路線 ──
            Ridge(root, new Vector3(-41f, 0f, 6f), 14f, false, wallMat);
            Ridge(root, new Vector3(-16f, 0f, 8f), 9f, false, wallMat);
            Ridge(root, new Vector3(18f, 0f, -2f), 12f, true, wallMat);
            Ridge(root, new Vector3(26f, 0f, 16f), 12f, false, wallMat);
            Ridge(root, new Vector3(-10f, 0f, -18f), 10f, true, wallMat);

            // ── 森林（西）：樹＋野生草食獸 ──
            var trees = new List<Vector3>();
            for (int tries = 0; tries < 500 && trees.Count < 38; tries++)
            {
                var p = new Vector3(-46f + (float)rng.NextDouble() * 34f, 0f, -33f + (float)rng.NextDouble() * 36f);
                if (PetPhys.FlatDist(p, L.PlayerStart) < 9f) continue;
                if (p.x > -14f && p.z < -12f) continue;          // 營地西邊留路
                if (PetPhys.FlatDist(p, ForestCrate) < 3f) continue;   // 森林裡的物資箱
                if (OnPath(p, 2.2f)) continue;
                bool tooClose = false;
                foreach (var q in trees) if (PetPhys.FlatDist(q, p) < 3.2f) { tooClose = true; break; }
                if (tooClose) continue;
                trees.Add(p);
                Tree(root, p, 0.85f + (float)rng.NextDouble() * 0.35f, (float)rng.NextDouble() * 360f, rng.NextDouble() < 0.5);
            }
            // 草原上零星幾棵樹。
            foreach (var p in new[] { new Vector3(14f, 0f, -30f), new Vector3(24f, 0f, -28f), new Vector3(40f, 0f, 2f), new Vector3(36f, 0f, 24f), new Vector3(-6f, 0f, 28f), new Vector3(-40f, 0f, 30f), new Vector3(42f, 0f, -30f), new Vector3(-18f, 0f, 32f) })
                Tree(root, p, 1f, (float)rng.NextDouble() * 360f, rng.NextDouble() < 0.5);
            L.Grazers.AddRange(new[] { new Vector3(-30f, 0.05f, -20f), new Vector3(-36f, 0.05f, -8f), new Vector3(-24f, 0.05f, -10f), new Vector3(-40f, 0.05f, -27f) });
            L.Labels.Add(("森林", new Vector3(-30f, 0f, -14f)));
            L.Grazers.AddRange(new[] { new Vector3(8f, 0.05f, -18f), new Vector3(16f, 0.05f, -26f) });

            // ── 衝撞怪聚落（西北）──
            var cc = ChargerCamp;
            Hut(root, cc + new Vector3(-4f, 0f, 4f), "red", 160f);
            Hut(root, cc + new Vector3(4.5f, 0f, 4.5f), "red", 200f);
            Hut(root, cc + new Vector3(-5f, 0f, -4f), "red", 100f);
            Model(root, "Env/resource_lumber", cc + new Vector3(6f, 0f, -2f), 4f, 30f);
            Model(root, "Env/weaponrack", cc + new Vector3(1.5f, 0f, 6.5f), 5f, 180f);
            foreach (var a in new[] { 200f, 250f, 300f }) Model(root, "Env/flag_red", cc + Quaternion.Euler(0f, a, 0f) * Vector3.forward * 9.5f, 6f, a);
            L.Camps.Add(new CampDef
            {
                Name = "衝撞怪聚落", Center = cc, Radius = 10f,
                Members = new[] { (EnemyKind.Charger, cc + new Vector3(1f, 0.05f, -1f)), (EnemyKind.Charger, cc + new Vector3(3f, 0.05f, 1.5f)), (EnemyKind.Charger, cc + new Vector3(-1.5f, 0.05f, 1.5f)) },
            });

            // ── 遠程怪巢穴（東南，高台上）──
            var sc = SpitterNest;
            PetRoom.Box(root, "Nest", sc + new Vector3(0f, 0.4f, 0f), new Vector3(12f, 0.8f, 10f), plat);
            PetRoom.Box(root, "NestRamp", sc + new Vector3(-7.6f, 0.4f, 0f), new Vector3(3.4f, 0.12f, 3f), plat, new Vector3(0f, 0f, 14f));
            PetRoom.Box(root, "NestRamp", sc + new Vector3(0f, 0.4f, 6.6f), new Vector3(3f, 0.12f, 3.4f), plat, new Vector3(-14f, 0f, 0f));
            foreach (var o in new[] { new Vector3(-6.2f, 0f, -4.5f), new Vector3(6.3f, 0f, 3f), new Vector3(5f, 0f, -5.3f), new Vector3(-6.4f, 0f, 4.2f), new Vector3(2f, 0f, -5.4f) })
                Model(root, "Env/rock_single_E", sc + o, 5f, (float)rng.NextDouble() * 360f);
            Model(root, "Env/flag_blue", sc + new Vector3(-4.5f, 0.8f, 3.8f), 6f, 0f);
            Model(root, "Env/building_destroyed", sc + new Vector3(3.5f, 0.8f, 2.5f), 2.2f, 30f, new Vector3(3f, 2f, 2.6f));
            L.Camps.Add(new CampDef
            {
                Name = "遠程怪巢穴", Center = sc, Radius = 11f,
                Members = new[] { (EnemyKind.Spitter, sc + new Vector3(-2f, 0.9f, 2f)), (EnemyKind.Spitter, sc + new Vector3(2.5f, 0.9f, -2f)), (EnemyKind.Spitter, sc + new Vector3(-1f, 0.9f, -1.5f)) },
            });

            // ── 遺跡（中）：斷牆、柱子、柵門小隔間 ──
            foreach (var p in new[] { new Vector3(-8f, 0f, -4f), new Vector3(-2f, 0f, -8f), new Vector3(10f, 0f, -6f), new Vector3(-10f, 0f, 8f) })
            {
                PetRoom.Box(root, "Pillar", p + Vector3.up * 1.4f, new Vector3(1.1f, 2.8f, 1.1f), stoneMat);
                PetRoom.Box(root, "PillarCap", p + Vector3.up * 2.9f, new Vector3(1.4f, 0.25f, 1.4f), stoneMat);
                Model(root, "Env/rock_single_A", p + new Vector3(0.9f, 0f, -0.6f), 3f, (float)rng.NextDouble() * 360f);
            }
            RuinWall(root, new Vector3(-4f, 0f, 3f), 6f, false);
            RuinWall(root, new Vector3(3f, 0f, -3f), 5f, true);
            Model(root, "Env/building_destroyed", new Vector3(-12f, 0f, -9f), 2.6f, 15f, new Vector3(3.6f, 2.2f, 3f));
            var gate = new Vector3(8f, 0f, 6f);
            PetWorld.BuildAlcove(root, gate, stoneMat);
            L.World = new PetWorldLayout
            {
                Plate = new Vector3(-3f, 0f, -1f),
                Gate = gate,
                Exit = Extraction,
                Crates = new[]
                {
                    (gate + new Vector3(0.1f, 0f, 2.4f), true),          // 柵門後
                    (ChargerCamp + new Vector3(0.5f, 0f, 3.5f), false),   // 衝撞怪聚落正中間（高風險）
                    (SpitterNest + new Vector3(4f, 0.8f, -3f), false),    // 遠程怪高台上
                    (ForestCrate, false),                                 // 森林深處
                },
                ArenaExitDoor = false,
            };
            L.Labels.Add(("遺跡", new Vector3(0f, 0f, 4f)));

            // ── 守衛聚落（北，擋在撤離點前面）──
            var gc = GuardCamp;
            Hut(root, gc + new Vector3(3f, 0f, 3f), "blue", 220f);
            Model(root, "Env/weaponrack", gc + new Vector3(-3.5f, 0f, 3.5f), 5f, 140f);
            Model(root, "Env/flag_red", gc + new Vector3(-6f, 0f, -5f), 6f, 0f);
            Model(root, "Env/flag_red", gc + new Vector3(5f, 0f, -6f), 6f, 0f);
            Model(root, "Env/pallet", gc + new Vector3(-1f, 0f, -5.5f), 4f, 20f);
            L.Camps.Add(new CampDef
            {
                Name = "守衛聚落", Center = gc, Radius = 9f,
                Members = new[] { (EnemyKind.Charger, gc + new Vector3(-2f, 0.05f, -1f)), (EnemyKind.Charger, gc + new Vector3(1f, 0.05f, -3f)), (EnemyKind.Spitter, gc + new Vector3(-1f, 0.05f, 2.5f)) },
            });

            // ── 撤離點（北）──
            var exitMat = PetArt.Glow("Extract", new Color(0.25f, 0.85f, 0.45f), 0.55f);
            PetRoom.Part(root, PrimitiveType.Cylinder, new Vector3(Extraction.x, 0.012f, Extraction.z), new Vector3(ExtractRadius * 2f, 0.01f, ExtractRadius * 2f), exitMat);
            PetRoom.Part(root, PrimitiveType.Cylinder, Extraction + Vector3.up * 3f, new Vector3(0.3f, 3f, 0.3f), exitMat);
            PetRoom.Part(root, PrimitiveType.Sphere, Extraction + Vector3.up * 6.2f, Vector3.one * 0.8f, exitMat);
            L.Labels.Add(("撤離點", Extraction + Vector3.up * 1f));

            // ── 石頭、桶子（聚落旁邊多放桶子：引怪、炸一群）──
            L.Rocks.AddRange(new[]
            {
                new Vector3(-2f, 0f, -24f), new Vector3(3f, 0f, -22f), new Vector3(-6f, 0f, -14f), new Vector3(6f, 0f, -12f),
                new Vector3(-16f, 0f, 14f), new Vector3(-20f, 0f, 26f), new Vector3(-34f, 0f, 12f), new Vector3(22f, 0f, -8f),
                new Vector3(24f, 0f, -20f), new Vector3(-1f, 0f, 10f), new Vector3(4f, 0f, 16f), new Vector3(-6f, 0f, 22f),
                new Vector3(14f, 0f, 8f), new Vector3(-26f, 0f, -4f), new Vector3(30f, 0f, 4f), new Vector3(-12f, 0f, 30f),
            });
            L.Barrels.AddRange(new[]
            {
                new Vector3(-19f, 0f, 17f), new Vector3(-21f, 0f, 27f), new Vector3(23f, 0f, -11f), new Vector3(24f, 0f, -17f),
                new Vector3(1f, 0f, 19f), new Vector3(16f, 0f, 20f), new Vector3(4f, 0f, 0f), new Vector3(-14f, 0f, -2f),
            });

            // ── 小裝飾：碎石、樹樁、草叢 ──
            string[] pebbles = { "Env/rock_single_A", "Env/rock_single_B", "Env/rock_single_D" };
            for (int i = 0; i < 70; i++)
            {
                var p = new Vector3(-hw + 2f + (float)rng.NextDouble() * (Width - 4f), 0f, -hd + 2f + (float)rng.NextDouble() * (Depth - 4f));
                if (PetPhys.FlatDist(p, L.PlayerStart) < 4f) continue;
                Model(root, pebbles[i % 3], p, 2f + (float)rng.NextDouble() * 1.5f, (float)rng.NextDouble() * 360f, null, false);
            }

            BuildGrass(root, rng);

            Physics.SyncTransforms();
            return L;
        }

        // ───────── 地面：草地、泥土地盤、沙路（畫成一張貼圖）─────────
        private const int PxPerM = 8;

        /// <summary>0＝草、1＝泥土（聚落地盤）、2＝沙（營地、路）、3＝森林（深草）。</summary>
        private static float Dirt(Vector3 p)
        {
            float n = Mathf.PerlinNoise(p.x * 0.25f + 50f, p.z * 0.25f + 50f) * 1.6f;
            float best = 0f;
            foreach (var (c, r) in new[] { (ChargerCamp, 10f), (SpitterNest, 11f), (GuardCamp, 9f) })
                best = Mathf.Max(best, Mathf.Clamp01((r + n - PetPhys.FlatDist(p, c)) / 1.2f));
            return best;
        }

        private static float Sand(Vector3 p)
        {
            float n = Mathf.PerlinNoise(p.x * 0.3f + 9f, p.z * 0.3f + 9f) * 0.9f;
            float best = Mathf.Clamp01((5.5f + n - PetPhys.FlatDist(p, StartPos)) / 1f);
            best = Mathf.Max(best, Mathf.Clamp01((7f + n - PetPhys.FlatDist(p, new Vector3(0f, 0f, 2f))) / 2f) * 0.55f);   // 遺跡廣場（淡淡的）
            best = Mathf.Max(best, Mathf.Clamp01((1.3f + n * 0.6f - PathDist(p)) / 0.6f));
            return best;
        }

        private static float PathDist(Vector3 p)
        {
            float best = 999f;
            foreach (var path in Paths)
                for (int i = 0; i + 1 < path.Length; i++)
                {
                    var a = path[i]; var b = path[i + 1];
                    var ab = PetPhys.Flat(b - a); var ap = PetPhys.Flat(p - a);
                    float tt = Mathf.Clamp01(Vector3.Dot(ap, ab) / ab.sqrMagnitude);
                    best = Mathf.Min(best, (ap - ab * tt).magnitude);
                }
            return best;
        }

        private static bool OnPath(Vector3 p, float margin) => PathDist(p) < margin;

        private static void BuildGround(Transform root)
        {
            int w = (int)Width * PxPerM, hgt = (int)Depth * PxPerM;
            var tex = new Texture2D(w, hgt, TextureFormat.RGB24, true) { name = "GroundTex", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            var px = new Color[w * hgt];
            var g1 = new Color(0.42f, 0.6f, 0.3f); var g2 = new Color(0.56f, 0.7f, 0.36f);
            var f1 = new Color(0.3f, 0.47f, 0.25f); var f2 = new Color(0.4f, 0.55f, 0.28f);
            var d1 = new Color(0.47f, 0.36f, 0.26f); var d2 = new Color(0.58f, 0.46f, 0.33f);
            var s1 = new Color(0.78f, 0.7f, 0.52f); var s2 = new Color(0.86f, 0.79f, 0.6f);
            for (int y = 0; y < hgt; y++)
                for (int x = 0; x < w; x++)
                {
                    var p = new Vector3(-Width / 2f + (x + 0.5f) / PxPerM, 0f, -Depth / 2f + (y + 0.5f) / PxPerM);
                    float big = Mathf.PerlinNoise(p.x * 0.06f + 3f, p.z * 0.06f + 3f);
                    float fine = Mathf.PerlinNoise(p.x * 0.9f, p.z * 0.9f);
                    float k = Mathf.Clamp01(big * 0.7f + fine * 0.35f);
                    var c = Color.Lerp(g1, g2, k);
                    float forest = Mathf.Clamp01((-12f - p.x) / 4f) * Mathf.Clamp01((4f - p.z) / 4f);
                    c = Color.Lerp(c, Color.Lerp(f1, f2, k), forest);
                    c = Color.Lerp(c, Color.Lerp(d1, d2, fine), Dirt(p));
                    c = Color.Lerp(c, Color.Lerp(s1, s2, fine), Sand(p));
                    px[y * w + x] = c;
                }
            tex.SetPixels(px);
            tex.Apply(true);
            var mat = PetRoom.Mat("Ground", Color.white);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            mat.mainTexture = tex;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0f);

            var mesh = new Mesh { name = "GroundMesh" };
            float hw = Width / 2f, hd = Depth / 2f;
            mesh.vertices = new[] { new Vector3(-hw, 0f, -hd), new Vector3(hw, 0f, -hd), new Vector3(-hw, 0f, hd), new Vector3(hw, 0f, hd) };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            mesh.RecalculateBounds();
            var gm = new GameObject("GroundVisual");
            gm.transform.SetParent(root, false);
            gm.AddComponent<MeshFilter>().sharedMesh = mesh;
            gm.AddComponent<MeshRenderer>().sharedMaterial = mat;
            PetArt.Solid(root, "Ground", new Vector3(0f, -0.25f, 0f), new Vector3(Width, 0.5f, Depth));
            // 地圖外面的草地（看不到邊）。
            var outer = PetRoom.Part(root, PrimitiveType.Cube, new Vector3(0f, -0.06f, 0f), new Vector3(260f, 0.1f, 220f), PetRoom.Mat("OuterGround", new Color(0.4f, 0.56f, 0.3f)));
            outer.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>草叢：上千根小草葉合成一個網格（不擋路、不投影）。</summary>
        private static void BuildGrass(Transform root, System.Random rng)
        {
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>(); var normals = new List<Vector3>();
            int tufts = 0;
            for (int tries = 0; tries < 9000 && tufts < 2600; tries++)
            {
                var p = new Vector3(-Width / 2f + 1f + (float)rng.NextDouble() * (Width - 2f), 0f, -Depth / 2f + 1f + (float)rng.NextDouble() * (Depth - 2f));
                if (Dirt(p) > 0.2f || Sand(p) > 0.2f) continue;
                if (PetPhys.FlatDist(p, SpitterNest) < 8f) continue;
                float clump = Mathf.PerlinNoise(p.x * 0.15f + 70f, p.z * 0.15f + 70f);
                if (clump < 0.42f) continue;
                tufts++;
                int blades = 3 + rng.Next(3);
                for (int b = 0; b < blades; b++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                    var side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.07f;
                    var off = new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * 0.35f;
                    float hgt = 0.25f + (float)rng.NextDouble() * 0.3f;
                    var lean = new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * 0.18f;
                    int i0 = verts.Count;
                    verts.Add(p + off - side); verts.Add(p + off + side); verts.Add(p + off + lean + Vector3.up * hgt);
                    uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(1f, 0f)); uvs.Add(new Vector2(0.5f, 1f));
                    normals.Add(Vector3.up); normals.Add(Vector3.up); normals.Add(Vector3.up);
                    tris.Add(i0); tris.Add(i0 + 2); tris.Add(i0 + 1);
                }
            }
            var mesh = new Mesh { name = "Grass" };
            mesh.indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetNormals(normals); mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            var go = new GameObject("Grass");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = PetArt.GrassMat(new Color(0.3f, 0.47f, 0.22f), new Color(0.66f, 0.82f, 0.4f));
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ───────── 邊界：北、東、西是山，南邊（鏡頭這側）是矮丘 ─────────
        private static void BuildBorder(Transform root, System.Random rng, Material fallback)
        {
            float hw = Width / 2f, hd = Depth / 2f;
            if (!art)
            {
                PetRoom.Box(root, "EdgeNv", new Vector3(0f, 1.2f, hd + 0.25f), new Vector3(Width, 2.4f, 0.5f), fallback);
                PetRoom.Box(root, "EdgeEv", new Vector3(hw + 0.25f, 1.2f, 0f), new Vector3(0.5f, 2.4f, Depth), fallback);
                PetRoom.Box(root, "EdgeWv", new Vector3(-hw - 0.25f, 1.2f, 0f), new Vector3(0.5f, 2.4f, Depth), fallback);
                return;
            }
            string[] mts = { "Env/mountain_A_grass", "Env/mountain_B_grass" };
            string[] clusters = { "Env/trees_A_large", "Env/trees_B_large", "Env/trees_A_medium", "Env/trees_B_medium" };
            int i = 0;
            for (float x = -hw - 4f; x <= hw + 4f; x += 7.5f, i++)
            {
                Model(root, mts[i % 2], new Vector3(x + (float)rng.NextDouble() * 2f, -2.2f, hd + 5.5f + (float)rng.NextDouble() * 2f), 6f + (float)rng.NextDouble() * 2f, (float)rng.NextDouble() * 360f);
                Model(root, clusters[i % 4], new Vector3(x + 3.5f, 0f, hd + 2.2f), 3.2f, (float)rng.NextDouble() * 360f);
            }
            for (float z = -hd; z <= hd; z += 7.5f, i++)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    Model(root, mts[i % 2], new Vector3(side * (hw + 5.5f + (float)rng.NextDouble() * 2f), -2.2f, z), 6f + (float)rng.NextDouble() * 2f, (float)rng.NextDouble() * 360f);
                    Model(root, clusters[(i + (side > 0 ? 1 : 0)) % 4], new Vector3(side * (hw + 2.2f), 0f, z + 3.5f), 3.2f, (float)rng.NextDouble() * 360f);
                }
            }
            string[] hills = { "Env/hill_single_A", "Env/hill_single_B", "Env/hill_single_C" };
            for (float x = -hw; x <= hw; x += 5f, i++)
                Model(root, hills[i % 3], new Vector3(x + (float)rng.NextDouble() * 2f, -0.1f, -hd - 2.5f), 4.5f, (float)rng.NextDouble() * 360f);
        }

        // ───────── 模型小工具（沒有素材時退回灰盒）─────────

        /// <summary>放一個模型；collider 給尺寸就在底部中央放一個看不見的碰撞箱。</summary>
        private static Transform Model(Transform root, string path, Vector3 pos, float scale, float yaw, Vector3? collider = null, bool shadows = true)
        {
            Transform m = null;
            if (path.StartsWith("Env/rock_single") && PetCozy.Available)
            {
                // 自己做的石頭（五種輪流）。KayKit 的石頭單位比較小，換算大約 0.35 倍。
                int h = Mathf.Abs(Mathf.RoundToInt(pos.x * 5.7f + pos.z * 2.3f));
                m = PetCozy.Spawn("CozyRock" + (h % 5), root, pos, scale * 0.35f, yaw, false, shadows);
            }
            else if (art) m = PetArt.Spawn(path, root, pos, scale, yaw, shadows);
            if (collider.HasValue)
            {
                var size = collider.Value;
                if (m == null) PetRoom.Box(root, path, pos + Vector3.up * size.y / 2f, size, stoneMat, new Vector3(0f, yaw, 0f));
                else PetArt.Solid(root, path + "_col", pos + Vector3.up * size.y / 2f, size, yaw);
            }
            return m;
        }

        private static void AddOccluder(Transform t)
        {
            if (t != null) Occluders.AddRange(t.GetComponentsInChildren<Renderer>());
        }

        /// <summary>每幀：擋在鏡頭和角色中間的樹／小屋只留影子，角色永遠看得到。</summary>
        public static void FadeOccluders(Vector3 player, Vector3 cam)
        {
            var a = PetPhys.Flat(player); var b = PetPhys.Flat(cam);
            var ab = b - a; float len2 = Mathf.Max(ab.sqrMagnitude, 0.01f);
            foreach (var r in Occluders)
            {
                if (r == null) continue;
                var p = PetPhys.Flat(r.bounds.center);
                float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / len2);
                float d = (a + ab * t - p).magnitude;
                float radius = Mathf.Max(r.bounds.extents.x, r.bounds.extents.z) + 0.6f;
                bool hide = t > 0.02f && d < radius;   // 在角色和鏡頭之間（鏡頭那一側）
                var mode = hide ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
                if (r.shadowCastingMode != mode) r.shadowCastingMode = mode;
            }
        }

        private static readonly int SeeId = Shader.PropertyToID("_PetSee");

        /// <summary>
        /// 每幀（小區域）：把角色在畫面上的位置交給 shader；擋在前面的樹／小屋只有角色周圍那一圈慢慢變淡（網點），不會整棵消失。
        /// radius＝0 關掉。
        /// </summary>
        public static void SeeThrough(Camera cam, Vector3 player, float radius = 0.13f)
        {
            if (cam == null) { Shader.SetGlobalVector(SeeId, Vector4.zero); return; }
            var focus = player + Vector3.up * 0.8f;
            var vp = cam.WorldToViewportPoint(focus);
            Shader.SetGlobalVector(SeeId, new Vector4(vp.x, vp.y, radius, vp.z));
        }

        private static void Tree(Transform root, Vector3 p, float s, float yaw, bool a)
        {
            PetArt.SolidCylinder(root, "TreeTrunk", p, 0.35f * s, 2.5f);
            if (PetCozy.Available)
            {
                // 自己做的樹：四種綠樹輪流，偶爾一棵粉紅花樹。
                int h = Mathf.Abs(Mathf.RoundToInt(p.x * 7.3f + p.z * 3.1f));
                string[] kinds = { "CozyTreeA", "CozyTreeB", "CozyTreeC", "CozyTreeD" };
                string kind = h % 7 == 0 ? "CozyTreeBlossom" : kinds[h % 4];
                AddOccluder(PetCozy.Spawn(kind, root, p, 1.35f * s, yaw));
                return;
            }
            if (art) { AddOccluder(PetArt.Spawn(a ? "Env/tree_single_A" : "Env/tree_single_B", root, p, 3.3f * s, yaw)); return; }
            PetRoom.Part(root, PrimitiveType.Cylinder, p + Vector3.up * 1.2f * s, new Vector3(0.55f * s, 1.2f * s, 0.55f * s), PetRoom.Mat("Trunk", new Color(0.4f, 0.3f, 0.22f)));
            PetRoom.Part(root, PrimitiveType.Sphere, p + Vector3.up * 3.0f * s, new Vector3(2.8f, 2.4f, 2.8f) * s, PetRoom.Mat("Leaf", new Color(0.3f, 0.5f, 0.28f)));
        }

        private static void Hut(Transform root, Vector3 p, string color, float yaw)
        {
            AddOccluder(Model(root, "Env/building_home_A_" + color, p, 3.6f, yaw, new Vector3(2.8f, 3.2f, 3f)));
        }

        /// <summary>石牆岩壁：一段一段的牆模型排成一列，碰撞是一整條。</summary>
        private static void Ridge(Transform root, Vector3 center, float length, bool alongZ, Material fallback)
        {
            var size = alongZ ? new Vector3(1.5f, 2f, length) : new Vector3(length, 2f, 1.5f);
            if (!art) { PetRoom.Box(root, "Ridge", center + Vector3.up, size, fallback); return; }
            PetArt.Solid(root, "Ridge", center + Vector3.up, size);
            int n = Mathf.Max(1, Mathf.RoundToInt(length / 3.2f));
            float seg = length / n;
            var dir = alongZ ? Vector3.forward : Vector3.right;
            for (int i = 0; i < n; i++)
            {
                var pos = center + dir * (-length / 2f + seg * (i + 0.5f));
                var m = PetArt.Spawn("Env/wall_straight", root, pos, 1f, alongZ ? 90f : 0f);
                if (m != null) m.localScale = new Vector3(seg / 2f, 1.75f, 1.8f);
            }
        }

        /// <summary>遺跡斷牆（比較矮）。</summary>
        private static void RuinWall(Transform root, Vector3 center, float length, bool alongZ)
        {
            var size = alongZ ? new Vector3(0.6f, 1.2f, length) : new Vector3(length, 1.2f, 0.6f);
            if (!art) { PetRoom.Box(root, "Ruin", center + Vector3.up * 0.6f, size, stoneMat); return; }
            PetArt.Solid(root, "Ruin", center + Vector3.up * 0.6f, size);
            int n = Mathf.Max(1, Mathf.RoundToInt(length / 2.4f));
            float seg = length / n;
            var dir = alongZ ? Vector3.forward : Vector3.right;
            for (int i = 0; i < n; i++)
            {
                var pos = center + dir * (-length / 2f + seg * (i + 0.5f));
                var m = PetArt.Spawn("Env/wall_straight", root, pos, 1f, alongZ ? 90f : 0f);
                if (m != null) m.localScale = new Vector3(seg / 2f, 1.1f - 0.25f * (i % 2), 0.8f);
            }
        }
    }
}
