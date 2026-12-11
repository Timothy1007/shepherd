using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 小區域樣品（使用者 2026-12-10：先做一小塊就好——一個小屋、一片森林、一小塊失色）。
    /// 44×34 m。地形有高低（使用者 2026-12-10：地圖太平面；參考《垂釣手記》的模型台）：
    ///   低地：南邊出發，過小橋跨過小溪；西邊小屋；東南一個水池。
    ///   高台（+1.6 m）：北邊整條森林＋東北的「異域」。上去的路：沿著沙路的斜坡（往異域）、小屋北邊的石階（往森林）。
    ///   山丘（+3.2 m）：西北角，上不去，只是讓畫面有三層。
    /// 異域外：草和樹隨風擺動、空中飄著花粉光點（世界在呼吸）。異域裡：顏色被抽掉、風停了、灰塵停在半空中。
    /// 怎麼修復還沒決定；按 G 只是「預覽」修好時的樣子（再按一次變回去）。
    /// </summary>
    public static class PetGlade
    {
        public const float Width = 44f, Depth = 34f, Level = 2.4f;
        public static readonly Vector3 StartPos = new Vector3(0f, 0.05f, -15f);
        public static readonly Vector3 HutPos = new Vector3(-7f, 0f, -1.5f);
        public static readonly Vector3 VoidCenter = new Vector3(10f, Level, 5f);
        public const float VoidRadius = 7.5f;

        // 地形
        private static readonly Vector2 PlateauC = new Vector2(11f, 5f), HillC = new Vector2(-15f, 11.5f), PondC = new Vector2(12f, -9.5f);
        private const float PlateauR = 10f, NorthZ = 9f, HillR = 5.5f, PondR = 4f, WaterY = -0.38f;
        public static readonly Vector2 RampA = new Vector2(1.6f, -6.4f), RampB = new Vector2(6.6f, -0.2f);
        public static readonly Vector2 StairA = new Vector2(-4f, 7.2f), StairB = new Vector2(-4f, 10.8f);
        private const float RampHalfW = 1.7f, StairHalfW = 1.1f;
        private static readonly Vector2[] Creek = { new Vector2(9f, -10.5f), new Vector2(4f, -12f), new Vector2(-3f, -12.3f), new Vector2(-10f, -13.5f), new Vector2(-24f, -13f) };
        public static readonly Vector3 BridgePos = new Vector3(-0.27f, 0f, -12.17f);

        // 異域裡的機關（使用者 2026-12-10：燈照出現實；找回現實的東西放回原位才解除異域）
        public static readonly Vector2 IslandC = new Vector2(14.3f, 8.6f);
        public const float MoatR = 3f;
        public static readonly Vector3 PillarC = new Vector3(6f, Level, 9f);
        public const float PillarHalf = 1.2f, PillarH = 1.7f;
        public static readonly Vector3 BenchPos = new Vector3(8.8f, 0f, 1.6f), PostPos = new Vector3(11.6f, 0f, 1.2f);
        public static Vector2 RealBridgeDir => (IslandC - new Vector2(VoidCenter.x, VoidCenter.z)).normalized;
        public static Vector3 RealBridgeA => To3(IslandC - RealBridgeDir * 4.3f, Level);
        public static Vector3 RealBridgeB => To3(IslandC - RealBridgeDir * 1.7f, Level);
        private static Vector3 To3(Vector2 p, float y) => new Vector3(p.x, y, p.y);
        /// <summary>這次蓋好的機關（給 PetGame 用）。</summary>
        public static PetRealm Realm { get; private set; }

        private static readonly Vector3[][] Paths =
        {
            new[] { new Vector3(0f, 0f, -17f), new Vector3(-0.5f, 0f, -9f), new Vector3(-5f, 0f, -5.5f), new Vector3(-7f, 0f, -4f) },
            new[] { new Vector3(-0.5f, 0f, -9f), new Vector3(3.5f, 0f, -4f), new Vector3(7.5f, 0f, 1f) },
            new[] { new Vector3(-5f, 0f, -5.5f), new Vector3(-3.6f, 0f, 1.5f), new Vector3(-4f, 0f, 7.2f), new Vector3(-4f, 0f, 12f) },
        };

        private static Material treeMat, hutMat, propMat;

        // ───────── 地形高度 ─────────
        private static float Step01(float d) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.22f, -0.22f, d));
        private static float Smooth01(float a, float b, float v) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, v));

        private static float SegDist(Vector2 p, Vector2 a, Vector2 b, out float t)
        {
            var ab = b - a;
            t = Vector2.Dot(p - a, ab) / ab.sqrMagnitude;
            return (p - (a + ab * Mathf.Clamp01(t))).magnitude;
        }

        private static float PolyDist(Vector2 p, Vector2[] line)
        {
            float best = 999f;
            for (int i = 0; i + 1 < line.Length; i++) best = Mathf.Min(best, SegDist(p, line[i], line[i + 1], out _));
            return best;
        }

        private static float Ramp(float h, Vector2 p, Vector2 a, Vector2 b, float h1, float halfW)
        {
            var ab = b - a; float len = ab.magnitude;
            float t = Vector2.Dot(p - a, ab) / (len * len);
            if (t < -0.3f || t > 1.3f) return h;
            float lat = Mathf.Abs((p.x - a.x) * ab.y - (p.y - a.y) * ab.x) / len;
            float m = Mathf.InverseLerp(halfW + 0.6f, halfW, lat) * Mathf.InverseLerp(-0.3f, 0f, t) * Mathf.InverseLerp(1.3f, 1f, t);
            if (m <= 0f) return h;
            return Mathf.Lerp(h, h1 * Mathf.Clamp01(t), Mathf.SmoothStep(0f, 1f, m));
        }

        private static float EdgeNoise(float x, float z) => (Mathf.PerlinNoise(x * 0.22f + 5f, z * 0.22f + 5f) - 0.5f) * 1.8f;

        /// <summary>地面高度（不含橋）。</summary>
        public static float Height(float x, float z)
        {
            var p = new Vector2(x, z);
            float n = EdgeNoise(x, z);
            float dA = Vector2.Distance(p, PlateauC) + n - PlateauR;
            float dN = NorthZ + n - z;
            float h = Level * Step01(Mathf.Min(dA, dN));
            h += Level * Step01(Vector2.Distance(p, HillC) + n - HillR);
            h = Ramp(h, p, RampA, RampB, Level, RampHalfW);
            h = Ramp(h, p, StairA, StairB, Level, StairHalfW);
            h -= 0.9f * Smooth01(1.35f, 0.6f, PolyDist(p, Creek));
            h -= 1.0f * Smooth01(0.7f, -0.7f, Vector2.Distance(p, PondC) + n * 0.5f - PondR);
            h -= 1.9f * Smooth01(1.0f, 0.6f, Mathf.Abs(Vector2.Distance(p, IslandC) - MoatR));   // 異域裡的護城溝，中間是小島
            float outside = Mathf.Max(Mathf.Abs(x) - (Width / 2f + 3f), Mathf.Abs(z) - (Depth / 2f + 3f));
            return h * (1f - Mathf.Clamp01(outside / 2f));
        }

        public static float Height(Vector3 p) => Height(p.x, p.z);
        public static Vector3 OnGround(Vector3 p, float lift = 0f) => new Vector3(p.x, Height(p.x, p.z) + lift, p.z);

        private static float Slope(Vector3 p)
        {
            const float e = 0.35f;
            float dx = Height(p.x + e, p.z) - Height(p.x - e, p.z);
            float dz = Height(p.x, p.z + e) - Height(p.x, p.z - e);
            return Mathf.Sqrt(dx * dx + dz * dz) / (2f * e);
        }

        private static bool OnWayUp(Vector3 p, float pad)
        {
            var q = new Vector2(p.x, p.z);
            return SegDist(q, RampA, RampB, out _) < RampHalfW + pad || SegDist(q, StairA, StairB, out _) < StairHalfW + pad;
        }

        public static PetMap.Layout Build(Transform parent)
        {
            var root = new GameObject("Map").transform;
            root.SetParent(parent, false);
            var L = new PetMap.Layout { PlayerStart = OnGround(StartPos, 0.05f) };
            PetMap.Occluders.Clear();
            var rng = new System.Random(11);
            bool cozy = PetCozy.Available;
            treeMat = PetCozy.NewMaterial("CozyTreeWind");
            if (treeMat != null) { treeMat.SetFloat("_Wind", 0.018f); treeMat.SetFloat("_SeeThrough", 1f); }
            hutMat = PetCozy.NewMaterial("CozyHut");
            if (hutMat != null) hutMat.SetFloat("_SeeThrough", 1f);
            propMat = PetCozy.NewMaterial("GladeProps");

            // 邊界（看不見的牆）＋地面。
            float hw = Width / 2f, hd = Depth / 2f, h = 8f, t = 1f;
            PetArt.Solid(root, "EdgeN", new Vector3(0f, h / 2f - 1f, hd + t / 2f), new Vector3(Width + 2f * t, h, t));
            PetArt.Solid(root, "EdgeS", new Vector3(0f, h / 2f - 1f, -hd - t / 2f), new Vector3(Width + 2f * t, h, t));
            PetArt.Solid(root, "EdgeE", new Vector3(hw + t / 2f, h / 2f - 1f, 0f), new Vector3(t, h, Depth));
            PetArt.Solid(root, "EdgeW", new Vector3(-hw - t / 2f, h / 2f - 1f, 0f), new Vector3(t, h, Depth));
            BuildGround(root);
            BuildWater(root);
            BuildBridge(root);
            BuildStairs(root);
            Realm = BuildRealm(root);

            // ── 小屋（西）──
            var hut = cozy ? PetCozy.Spawn("CozyHut", root, HutPos, 1.4f, 215f) : null;
            if (hut != null) { SetMat(hut, hutMat); PetMap.Occluders.AddRange(hut.GetComponentsInChildren<Renderer>()); }
            else PetRoom.Part(root, PrimitiveType.Cylinder, HutPos + Vector3.up * 1.4f, new Vector3(3.6f, 1.4f, 3.6f), PetRoom.Mat("Hut", new Color(0.9f, 0.82f, 0.65f)));
            PetArt.SolidCylinder(root, "HutCol", HutPos, 1.9f, 3f);
            L.Labels.Add(("小屋", HutPos + new Vector3(0f, 0f, -2.6f)));

            // ── 森林（北邊高台、西邊）＋邊緣一圈樹 ──
            var trees = new List<Vector3>();
            bool Free(Vector3 p, float minGap)
            {
                if (PetPhys.FlatDist(p, StartPos) < 4.5f) return false;
                if (PetPhys.FlatDist(p, HutPos) < 5f) return false;
                if (PathDist(p) < 2.2f) return false;
                if (PetPhys.FlatDist(p, VoidCenter) < 3.2f) return false;   // 異域中心留給結晶和失序體
                if (Height(p) < -0.05f || Slope(p) > 0.3f || OnWayUp(p, 1.6f)) return false;   // 不種在水裡、懸崖上、路上
                if (PolyDist(new Vector2(p.x, p.z), Creek) < 1.8f) return false;
                if (Vector2.Distance(new Vector2(p.x, p.z), IslandC) < MoatR + 2f) return false;
                if (PetPhys.FlatDist(p, PillarC) < 5.5f || PetPhys.FlatDist(p, BenchPos) < 2.5f || PetPhys.FlatDist(p, PostPos) < 2.5f) return false;
                foreach (var q in trees) if (PetPhys.FlatDist(q, p) < minGap) return false;
                return true;
            }
            for (float x = -hw + 1f; x <= hw - 1f; x += 3.4f)
                foreach (float z in new[] { hd - 1.2f, -hd + 1.2f })
                {
                    var p = new Vector3(x + (float)rng.NextDouble() * 1.2f, 0f, z + ((float)rng.NextDouble() - 0.5f) * 1.5f);
                    if (z < 0f && Mathf.Abs(p.x) < 5f) continue;   // 南邊（入口）留空
                    if (Free(p, 2.6f)) { trees.Add(p); }
                }
            for (float z = -hd + 3f; z <= hd - 3f; z += 3.4f)
                foreach (float x in new[] { -hw + 1.2f, hw - 1.2f })
                {
                    var p = new Vector3(x + ((float)rng.NextDouble() - 0.5f) * 1.5f, 0f, z + (float)rng.NextDouble() * 1.2f);
                    if (Free(p, 2.6f)) trees.Add(p);
                }
            for (int tries = 0; tries < 1400 && trees.Count < 80; tries++)
            {
                var p = new Vector3(-hw + 2f + (float)rng.NextDouble() * (Width - 4f), 0f, -hd + 2f + (float)rng.NextDouble() * (Depth - 4f));
                float forest = Mathf.Max(Mathf.Clamp01((-8f - p.x) / 4f), Mathf.Clamp01((p.z - 9f) / 3f));
                bool inVoid = PetPhys.FlatDist(p, VoidCenter) < VoidRadius - 1f;
                if (rng.NextDouble() > Mathf.Max(forest, inVoid ? 0.45f : 0.06f)) continue;
                if (!Free(p, 3f)) continue;
                trees.Add(p);
            }
            foreach (var p in trees) Tree(root, OnGround(p), 0.85f + (float)rng.NextDouble() * 0.4f, (float)rng.NextDouble() * 360f);
            L.Labels.Add(("森林", OnGround(new Vector3(-12f, 0f, 12.5f))));

            // ── 異域（東北高台）：失序結晶＋失序體 ──
            var crystalMat = PetCozy.NewMaterial("VoidCrystal");
            if (crystalMat != null) crystalMat.SetFloat("_EmitBoost", 1.15f);
            foreach (var (o, s) in new[] { (new Vector3(0.6f, 0f, 1.2f), 1.25f), (new Vector3(-2.8f, 0f, -1.6f), 0.9f), (new Vector3(3.2f, 0f, -2.4f), 0.8f), (new Vector3(-1.5f, 0f, 3.6f), 0.75f) })
                Crystal(root, OnGround(VoidCenter + o), s, rng, crystalMat);
            L.Labels.Add(("異域（失色）", VoidCenter + new Vector3(0f, 0f, 2f)));
            L.Camps.Add(new PetMap.CampDef
            {
                Name = "失序體", Center = VoidCenter, Radius = VoidRadius - 1f,
                Members = new[] { (EnemyKind.Charger, OnGround(VoidCenter + new Vector3(-1.5f, 0f, -0.5f), 0.05f)), (EnemyKind.Charger, OnGround(VoidCenter + new Vector3(1.8f, 0f, 0.8f), 0.05f)) },
            });

            // ── 野生的小動物（森林）──
            L.Grazers.AddRange(new[] { OnGround(new Vector3(-15f, 0f, -6f), 0.05f), OnGround(new Vector3(-12f, 0f, 3f), 0.05f) });

            // ── 可以撿來丟的石頭＋裝飾石頭 ──
            foreach (var p in new[] { new Vector3(3f, 0f, -9.5f), new Vector3(-3f, 0f, -7f), new Vector3(4f, 0f, -2f), new Vector3(-10f, 0f, -6f) })
                L.Rocks.Add(OnGround(p));
            if (cozy)
                foreach (var (p, s) in new[] { (new Vector3(-4.5f, 0f, -0.5f), 0.45f), (new Vector3(6f, 0f, -8f), 0.6f), (new Vector3(-17f, 0f, -10f), 0.7f), (new Vector3(15f, 0f, 10f), 0.55f), (new Vector3(13f, 0f, 2f), 0.5f), (new Vector3(8.4f, 0f, -12.6f), 0.5f), (new Vector3(15.6f, 0f, -12f), 0.65f) })
                    PetCozy.Spawn("CozyRock" + (Mathf.Abs(Mathf.RoundToInt(p.x * 3f + p.z)) % 5), root, OnGround(p, -0.05f), s, (float)rng.NextDouble() * 360f);

            // 用不到的機關（壓力板、柵門、撤離點）放到很遠、藏起來。
            L.World = new PetWorldLayout { Plate = new Vector3(0f, -40f, 300f), Gate = new Vector3(20f, -40f, 300f), Exit = new Vector3(0f, -40f, 999f), Crates = new (Vector3, bool)[0], Hidden = true };

            // 懸崖腳下散一些石頭（讓高低差更明顯）。
            if (cozy)
                for (float z = -Depth / 2f + 1f; z < Depth / 2f; z += 1.3f)
                    for (float x = -Width / 2f + 1f; x < Width / 2f; x += 1.3f)
                    {
                        var p = new Vector3(x + ((float)rng.NextDouble() - 0.5f) * 0.8f, 0f, z + ((float)rng.NextDouble() - 0.5f) * 0.8f);
                        if (Slope(p) < 1.6f || OnWayUp(p, 0.4f) || rng.NextDouble() > 0.2 || Vector2.Distance(new Vector2(p.x, p.z), IslandC) < MoatR + 1.5f) continue;
                        // 往下坡找腳下
                        float hx = Height(p.x + 0.3f, p.z) - Height(p.x - 0.3f, p.z), hz = Height(p.x, p.z + 0.3f) - Height(p.x, p.z - 0.3f);
                        var down = -new Vector3(hx, 0f, hz).normalized;
                        var foot = p + down * 0.5f;
                        PetCozy.Spawn("CozyRock" + rng.Next(5), root, OnGround(foot, -0.1f), 0.35f + (float)rng.NextDouble() * 0.45f, (float)rng.NextDouble() * 360f);
                    }

            BuildGrass(root, rng);
            var zone = root.gameObject.AddComponent<PetVoidZone>();
            zone.Init(VoidCenter, VoidRadius, Width, Depth);
            Physics.SyncTransforms();
            return L;
        }

        private static void SetMat(Transform t, Material m)
        {
            if (m == null) return;
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = m;
                r.sharedMaterials = mats;
            }
        }

        private static void Tree(Transform root, Vector3 p, float s, float yaw)
        {
            PetArt.SolidCylinder(root, "TreeTrunk", p, 0.35f * s, 2.5f);
            int h = Mathf.Abs(Mathf.RoundToInt(p.x * 7.3f + p.z * 3.1f));
            string[] kinds = { "CozyTreeA", "CozyTreeB", "CozyTreeC", "CozyTreeD" };
            string kind = h % 6 == 0 ? "CozyTreeBlossom" : kinds[h % 4];
            var tr = PetCozy.Spawn(kind, root, p, 1.35f * s, yaw);
            if (tr == null)
            {
                PetRoom.Part(root, PrimitiveType.Cylinder, p + Vector3.up * 1.2f * s, new Vector3(0.55f * s, 1.2f * s, 0.55f * s), PetRoom.Mat("Trunk", new Color(0.4f, 0.3f, 0.22f)));
                PetRoom.Part(root, PrimitiveType.Sphere, p + Vector3.up * 3.0f * s, new Vector3(2.8f, 2.4f, 2.8f) * s, PetRoom.Mat("Leaf", new Color(0.3f, 0.5f, 0.28f)));
                return;
            }
            SetMat(tr, treeMat);
            PetMap.Occluders.AddRange(tr.GetComponentsInChildren<Renderer>());
        }

        /// <summary>失序結晶：幾根歪歪的五角尖柱（半發光的灰紫色）。</summary>
        private static void Crystal(Transform root, Vector3 at, float s, System.Random rng, Material mat)
        {
            var verts = new List<Vector3>(); var cols = new List<Color>(); var tris = new List<int>();
            for (int k = 0; k < 5; k++)
            {
                float hgt = (0.6f + (float)rng.NextDouble() * 0.8f) * (k == 0 ? 1.6f : 1f) * s;
                float r = hgt * 0.2f;
                var tilt = Quaternion.Euler(((float)rng.NextDouble() - 0.5f) * 50f, (float)rng.NextDouble() * 360f, ((float)rng.NextDouble() - 0.5f) * 50f);
                if (k == 0) tilt = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                var off = k == 0 ? Vector3.zero : new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * 0.8f * s;
                var tip = off + tilt * (Vector3.up * hgt);
                var c = Color.Lerp(new Color(0.55f, 0.56f, 0.7f, 0.55f), new Color(0.8f, 0.82f, 0.95f, 0.4f), (float)rng.NextDouble());
                for (int j = 0; j < 5; j++)
                {
                    float a0 = j * Mathf.PI * 2f / 5f, a1 = (j + 1) * Mathf.PI * 2f / 5f;
                    var b0 = off + tilt * new Vector3(Mathf.Cos(a0) * r, -0.1f, Mathf.Sin(a0) * r);
                    var b1 = off + tilt * new Vector3(Mathf.Cos(a1) * r, -0.1f, Mathf.Sin(a1) * r);
                    int i0 = verts.Count;
                    verts.Add(b0); verts.Add(tip); verts.Add(b1);
                    var cc = j % 2 == 0 ? c : c * 0.85f; cc.a = c.a;
                    cols.Add(cc); cols.Add(cc); cols.Add(cc);
                    tris.Add(i0); tris.Add(i0 + 1); tris.Add(i0 + 2);
                }
            }
            var mesh = new Mesh { name = "VoidCrystal" };
            mesh.SetVertices(verts); mesh.SetColors(cols); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject("VoidCrystal");
            go.transform.SetParent(root, false);
            go.transform.position = at;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat != null ? mat : PetRoom.Mat("Crystal", new Color(0.6f, 0.6f, 0.7f));
            PetArt.SolidCylinder(root, "CrystalCol", at, 0.45f * s, 1.5f);
        }

        // ───────── 路 ─────────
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

        private static float Sand(Vector3 p)
        {
            float n = Mathf.PerlinNoise(p.x * 0.35f + 9f, p.z * 0.35f + 9f) * 0.7f;
            float s = Mathf.Clamp01((1.15f + n * 0.6f - PathDist(p)) / 0.5f);
            s = Mathf.Max(s, Mathf.Clamp01((3.1f + n - PetPhys.FlatDist(p, HutPos + new Vector3(0f, 0f, -1.2f))) / 1.2f) * 0.8f);   // 小屋前的空地
            return s;
        }

        // ───────── 小網格工具：頂點色方塊（用溫馨 shader）─────────
        internal static void AddBox(List<Vector3> v, List<Color> c, List<int> tr, Vector3 center, Vector3 size, Quaternion rot, Color col)
        {
            var e = size * 0.5f;
            Vector3[] n = { Vector3.up, Vector3.down, Vector3.forward, Vector3.back, Vector3.right, Vector3.left };
            foreach (var f in n)
            {
                var u = Mathf.Abs(f.y) > 0.5f ? Vector3.right : Vector3.up;
                var w = Vector3.Cross(f, u);
                int i0 = v.Count;
                var shade = f.y > 0.5f ? col : f.y < -0.5f ? col * 0.6f : col * 0.86f; shade.a = 1f;
                foreach (var (a, b) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) })
                {
                    var local = Vector3.Scale(f + u * a + w * b, e);
                    v.Add(center + rot * local); c.Add(shade);
                }
                tr.Add(i0); tr.Add(i0 + 1); tr.Add(i0 + 2); tr.Add(i0); tr.Add(i0 + 2); tr.Add(i0 + 3);
            }
        }

        internal static GameObject MeshObject(Transform root, string name, List<Vector3> v, List<Color> c, List<int> tr, Material mat)
        {
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetColors(c); mesh.SetTriangles(tr, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat != null ? mat : PetRoom.Mat(name, c.Count > 0 ? c[0] : Color.gray);
            return go;
        }

        // ───────── 小橋（跨過小溪）─────────
        private static void BuildBridge(Transform root)
        {
            var dir = PetPhys.Flat(Paths[0][1] - Paths[0][0]).normalized;
            BridgeMesh(root, "Bridge", BridgePos, dir, 4.2f, 1.9f, 0.22f, propMat, new List<Collider>());
        }

        /// <summary>木頭小橋（畫面＋橋面、欄杆的碰撞）。center.y＝兩端的地面高度。</summary>
        private static GameObject BridgeMesh(Transform root, string name, Vector3 center, Vector3 dir, float len, float wid, float arch, Material mat, List<Collider> cols)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            var rot = Quaternion.LookRotation(dir);
            var side = rot * Vector3.right;
            var wood1 = new Color(0.62f, 0.44f, 0.3f); var wood2 = new Color(0.72f, 0.53f, 0.36f); var dark = new Color(0.45f, 0.32f, 0.24f);
            int planks = Mathf.RoundToInt(len / 0.42f);
            for (int i = 0; i < planks; i++)
            {
                float u = (i + 0.5f) / planks;
                float y = 0.1f + arch * Mathf.Sin(Mathf.PI * u);
                var pc = center + dir * ((u - 0.5f) * len) + Vector3.up * y;
                AddBox(v, c, tr, pc, new Vector3(wid + (i % 3 == 0 ? 0.1f : 0f), 0.1f, len / planks * 0.9f), rot, i % 2 == 0 ? wood1 : wood2);
            }
            foreach (float s in new[] { -1f, 1f })
            {
                for (int k = 0; k <= 3; k++)
                {
                    float u = k / 3f;
                    float y = 0.1f + arch * Mathf.Sin(Mathf.PI * u);
                    var pp = center + dir * ((u - 0.5f) * len) + side * (s * (wid / 2f - 0.05f));
                    AddBox(v, c, tr, pp + Vector3.up * (y - 0.1f), new Vector3(0.14f, 1.3f, 0.14f), rot, dark);
                }
                for (int k = 0; k < 3; k++)
                {
                    float u0 = k / 3f, u1 = (k + 1) / 3f;
                    var a = center + dir * ((u0 - 0.5f) * len) + Vector3.up * (0.1f + arch * Mathf.Sin(Mathf.PI * u0) + 0.62f);
                    var b = center + dir * ((u1 - 0.5f) * len) + Vector3.up * (0.1f + arch * Mathf.Sin(Mathf.PI * u1) + 0.62f);
                    var mid = (a + b) / 2f + side * (s * (wid / 2f - 0.05f));
                    AddBox(v, c, tr, mid, new Vector3(0.1f, 0.1f, (b - a).magnitude + 0.06f), Quaternion.LookRotation(b - a), wood2);
                }
                // 欄杆的牆（不會從橋邊掉下去）
                cols.Add(PetArt.Solid(root, name + "Rail", center + side * (s * (wid / 2f + 0.05f)) + Vector3.up * 0.6f, new Vector3(0.2f, 1.6f, len), rot.eulerAngles.y).GetComponent<Collider>());
            }
            var go = MeshObject(root, name, v, c, tr, mat);
            cols.Add(PetArt.Solid(root, name + "Deck", center + Vector3.up * 0.05f, new Vector3(wid, 0.3f, len + 0.4f), rot.eulerAngles.y).GetComponent<Collider>());
            return go;
        }

        // ───────── 異域裡的機關 ─────────
        private static Material RealmMat(string name, float realm)
        {
            var m = PetCozy.NewMaterial(name);
            if (m == null) return null;
            m.SetFloat("_Realm", realm);
            if (realm == 1f) m.SetFloat("_VoidImmune", 1f);   // 現實的東西：照得到就是彩色的
            return m;
        }

        private static PetRealm BuildRealm(Transform root)
        {
            var R = new PetRealm();
            // 1) 只存在現實的橋：跨過護城溝到小島。燈照著才看得到、才走得過去。
            var a = RealBridgeA; var b = RealBridgeB;
            var dir = (b - a).normalized;
            R.BridgeCenter = (a + b) / 2f; R.BridgeA = a - dir * 0.4f; R.BridgeB = b + dir * 0.4f;
            R.BridgeVis = BridgeMesh(root, "RealBridge", R.BridgeCenter, dir, (b - a).magnitude + 0.8f, 1.8f, 0.12f, RealmMat("RealBridge", 1f), R.BridgeCols);
            R.BridgeVis.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // 護城溝：看不見的牆圍一圈（橋那裡留空；燈熄了掉下去會被拉回橋頭）。
            var gap = To3(IslandC - RealBridgeDir * MoatR, 0f);
            for (int k = 0; k < 28; k++)
            {
                float ang = k / 28f * Mathf.PI * 2f;
                var q = new Vector3(IslandC.x + Mathf.Cos(ang) * MoatR, 0f, IslandC.y + Mathf.Sin(ang) * MoatR);
                if (PetPhys.FlatDist(q, gap) < 1.5f) continue;
                PetArt.SolidCylinder(root, "MoatWall", new Vector3(q.x, -1f, q.z), 0.7f, 6f);
            }

            // 2) 灰色的石台（兩邊都有）＋只存在異域的水晶台階：燈熄了才踩得上去。
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            float gy = Height(PillarC);
            AddBox(v, c, tr, new Vector3(PillarC.x, gy + PillarH / 2f - 0.3f, PillarC.z), new Vector3(PillarHalf * 2f, PillarH + 0.6f, PillarHalf * 2f), Quaternion.Euler(0f, 12f, 0f), new Color(0.64f, 0.6f, 0.55f));
            AddBox(v, c, tr, new Vector3(PillarC.x + 0.2f, gy + PillarH + 0.05f, PillarC.z - 0.1f), new Vector3(PillarHalf * 1.7f, 0.12f, PillarHalf * 1.7f), Quaternion.Euler(0f, 30f, 0f), new Color(0.72f, 0.68f, 0.6f));
            MeshObject(root, "Pillar", v, c, tr, propMat);
            PetArt.Solid(root, "PillarCol", new Vector3(PillarC.x, gy + PillarH / 2f - 0.3f, PillarC.z), new Vector3(PillarHalf * 2f, PillarH + 0.6f, PillarHalf * 2f), 12f);
            var stepMat = RealmMat("VoidSteps", 2f);
            if (stepMat != null) stepMat.SetFloat("_EmitBoost", 1.1f);
            var toCenter = PetPhys.Flat(VoidCenter - PillarC).normalized;
            var srot = Quaternion.LookRotation(-toCenter);
            for (int j = 0; j < 5; j++)
            {
                float top = PillarH - j * 0.34f;
                var p = PillarC + toCenter * (PillarHalf + 0.45f + j * 0.9f);
                float g = Height(p);
                var sv = new List<Vector3>(); var sc = new List<Color>(); var st = new List<int>();
                var col = Color.Lerp(new Color(0.62f, 0.62f, 0.78f, 0.6f), new Color(0.78f, 0.8f, 0.95f, 0.5f), j / 4f);
                AddBox(sv, sc, st, new Vector3(p.x, gy + top / 2f - 0.2f, p.z), new Vector3(1.1f, top + 0.4f, 0.92f), srot, col);
                for (int q = 0; q < sc.Count; q++) { var cc = sc[q]; cc.a = col.a; sc[q] = cc; }   // 半發光
                var go = MeshObject(root, "VoidStep", sv, sc, st, stepMat);
                go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var cl = PetArt.Solid(root, "VoidStepCol", new Vector3(p.x, gy + top / 2f - 0.2f, p.z), new Vector3(1.1f, top + 0.4f, 0.92f), srot.eulerAngles.y).GetComponent<Collider>();
                R.Steps.Add((new Vector3(p.x, gy, p.z), cl));
            }

            // 3) 兩樣現實的東西＋它們原本的位置（長椅、燈柱，兩邊都有）。
            var wood = new Color(0.66f, 0.47f, 0.32f);
            v = new List<Vector3>(); c = new List<Color>(); tr = new List<int>();
            var bp = OnGround(BenchPos); var brot = Quaternion.Euler(0f, 20f, 0f);
            AddBox(v, c, tr, bp + Vector3.up * 0.45f, new Vector3(1.8f, 0.1f, 0.55f), brot, wood);
            AddBox(v, c, tr, bp + Vector3.up * 0.8f + brot * new Vector3(0f, 0f, 0.25f), new Vector3(1.8f, 0.45f, 0.08f), brot, wood * 0.9f);
            foreach (float s in new[] { -0.75f, 0.75f }) AddBox(v, c, tr, bp + brot * new Vector3(s, 0.22f, 0f), new Vector3(0.1f, 0.45f, 0.5f), brot, wood * 0.8f);
            var pp = OnGround(PostPos);
            AddBox(v, c, tr, pp + Vector3.up * 1.1f, new Vector3(0.16f, 2.2f, 0.16f), Quaternion.identity, wood * 0.85f);
            AddBox(v, c, tr, pp + new Vector3(0.3f, 2.1f, 0f), new Vector3(0.7f, 0.1f, 0.1f), Quaternion.identity, wood * 0.85f);
            MeshObject(root, "BenchAndPost", v, c, tr, propMat);
            PetArt.Solid(root, "BenchCol", bp + Vector3.up * 0.4f, new Vector3(1.8f, 0.8f, 0.6f), 20f);
            PetArt.SolidCylinder(root, "PostCol", pp, 0.15f, 2.2f);

            R.Relics.Add(MakeRelic(root, "書", OnGround(To3(IslandC, 0f), 0.45f), bp + Vector3.up * 0.58f, "長椅", true));
            R.Relics.Add(MakeRelic(root, "燈籠", new Vector3(PillarC.x, gy + PillarH + 0.5f, PillarC.z), pp + new Vector3(0.55f, 1.7f, 0f), "燈柱", false));
            return R;
        }

        private static PetRelic MakeRelic(Transform root, string name, Vector3 at, Vector3 home, string homeName, bool book)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            if (book)
            {
                AddBox(v, c, tr, Vector3.zero, new Vector3(0.5f, 0.1f, 0.36f), Quaternion.identity, new Color(0.75f, 0.3f, 0.28f));
                AddBox(v, c, tr, new Vector3(0.02f, 0f, 0f), new Vector3(0.46f, 0.07f, 0.33f), Quaternion.identity, new Color(0.97f, 0.93f, 0.82f));
            }
            else
            {
                AddBox(v, c, tr, new Vector3(0f, -0.05f, 0f), new Vector3(0.3f, 0.36f, 0.3f), Quaternion.identity, new Color(1f, 0.82f, 0.45f, 0f));   // alpha 0＝自己發光
                AddBox(v, c, tr, new Vector3(0f, 0.17f, 0f), new Vector3(0.38f, 0.07f, 0.38f), Quaternion.identity, new Color(0.35f, 0.25f, 0.2f));
                AddBox(v, c, tr, new Vector3(0f, -0.25f, 0f), new Vector3(0.36f, 0.06f, 0.36f), Quaternion.identity, new Color(0.35f, 0.25f, 0.2f));
                AddBox(v, c, tr, new Vector3(0f, 0.3f, 0f), new Vector3(0.05f, 0.2f, 0.05f), Quaternion.identity, new Color(0.3f, 0.22f, 0.18f));
            }
            var go = MeshObject(root, "Relic_" + name, v, c, tr, RealmMat("Relic_" + name, 1f));
            go.transform.position = at;
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // 一圈小光點：告訴玩家「這裡有東西」（也只在燈照到時看得見）。
            return new PetRelic { Name = name, HomeName = homeName, Vis = go.transform, Spot = at, Home = home };
        }

        // ───────── 石階（小屋北邊，上到森林高台）─────────
        private static void BuildStairs(Transform root)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            var a3 = new Vector3(StairA.x, 0f, StairA.y); var b3 = new Vector3(StairB.x, 0f, StairB.y);
            var dir = (b3 - a3).normalized; float len = (b3 - a3).magnitude;
            var rot = Quaternion.LookRotation(dir);
            int steps = 9;
            for (int k = 0; k < steps; k++)
            {
                float u0 = (float)k / steps, u1 = (k + 1f) / steps;
                float top = Level * u1 - 0.02f;
                var center = a3 + dir * (len * (u0 + u1) / 2f);
                float hgt = top + 0.4f;
                var col = Color.Lerp(new Color(0.66f, 0.63f, 0.58f), new Color(0.76f, 0.72f, 0.64f), (k * 37 % 10) / 10f);
                AddBox(v, c, tr, center + Vector3.up * (top - hgt / 2f), new Vector3(StairHalfW * 2f + (k % 2) * 0.12f, hgt, len / steps + 0.04f), rot, col);
            }
            // 兩側的石頭邊
            foreach (float s in new[] { -1f, 1f })
                for (int k = 0; k < 4; k++)
                {
                    float u = (k + 0.5f) / 4f;
                    var pc = a3 + dir * (len * u) + rot * Vector3.right * (s * (StairHalfW + 0.2f));
                    float top = Level * Mathf.Min(1f, u + 0.18f) + 0.15f;
                    AddBox(v, c, tr, pc + Vector3.up * (top / 2f - 0.2f), new Vector3(0.45f, top + 0.4f, len / 4f + 0.05f), rot, new Color(0.58f, 0.56f, 0.52f));
                }
            MeshObject(root, "Stairs", v, c, tr, propMat);
        }

        // ───────── 水（水池＋小溪）：看不見的牆擋住，不能走進水裡 ─────────
        private static void BuildWater(Transform root)
        {
            // 水面網格：只蓋在比水面低的地方附近（頂點色 r＝深度）。
            float step = 0.5f;
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            for (float z = -Depth / 2f - 3f; z < Depth / 2f; z += step)
                for (float x = -Width / 2f - 3f; x < Width / 2f + 3f; x += step)
                {
                    float hMin = Mathf.Min(Mathf.Min(Height(x, z), Height(x + step, z)), Mathf.Min(Height(x, z + step), Height(x + step, z + step)));
                    if (hMin > WaterY + 0.02f) continue;
                    int i0 = v.Count;
                    foreach (var (dx, dz) in new[] { (0f, 0f), (step, 0f), (step, step), (0f, step) })
                    {
                        v.Add(new Vector3(x + dx, WaterY, z + dz));
                        float depth = Mathf.Clamp01((WaterY - Height(x + dx, z + dz)) / 0.55f);
                        c.Add(new Color(depth, 0f, 0f, 1f));
                    }
                    tr.Add(i0); tr.Add(i0 + 2); tr.Add(i0 + 1); tr.Add(i0); tr.Add(i0 + 3); tr.Add(i0 + 2);
                }
            var sh = Shader.Find("PetProto/CozyWater");
            var go = MeshObject(root, "Water", v, c, tr, sh != null ? new Material(sh) { name = "CozyWater" } : PetRoom.Mat("Water", new Color(0.4f, 0.65f, 0.8f)));
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // 看不見的牆：水池一圈＋沿著小溪（橋那裡留空）。
            PetArt.SolidCylinder(root, "PondWall", new Vector3(PondC.x, -1.5f, PondC.y), PondR - 0.25f, 5f);
            for (int i = 0; i + 1 < Creek.Length; i++)
            {
                var a = Creek[i]; var b = Creek[i + 1];
                int n = Mathf.CeilToInt((b - a).magnitude / 0.7f);
                for (int k = 0; k <= n; k++)
                {
                    var q = Vector2.Lerp(a, b, (float)k / n);
                    if (Vector2.Distance(q, new Vector2(BridgePos.x, BridgePos.z)) < 1.9f) continue;
                    if (Mathf.Abs(q.x) > Width / 2f + 1f) continue;
                    PetArt.SolidCylinder(root, "CreekWall", new Vector3(q.x, -1.5f, q.y), 0.75f, 5f);
                }
            }
        }

        // ───────── 地面：頂點色網格＋同形狀的碰撞（用溫馨 shader，所以異域裡也會自動失色）─────────
        private static void BuildGround(Transform root)
        {
            float sx = 64f, sz = 54f, step = 1f / 3f;
            int nx = Mathf.RoundToInt(sx / step), nz = Mathf.RoundToInt(sz / step);
            var verts = new Vector3[(nx + 1) * (nz + 1)];
            var cols = new Color[verts.Length];
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float x = -sx / 2f + i * step, z = -sz / 2f + j * step;
                    verts[j * (nx + 1) + i] = new Vector3(x, Height(x, z), z);
                }
            var tris = new int[nx * nz * 6];
            int ti = 0;
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                    tris[ti++] = b; tris[ti++] = c; tris[ti++] = d;
                }
            var mesh = new Mesh { name = "GladeGround", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.vertices = verts; mesh.triangles = tris;
            mesh.RecalculateNormals();
            var normals = mesh.normals;

            var g1 = new Color(0.45f, 0.64f, 0.3f); var g2 = new Color(0.6f, 0.75f, 0.36f);
            var f1 = new Color(0.32f, 0.5f, 0.26f); var f2 = new Color(0.42f, 0.58f, 0.3f);
            var s1 = new Color(0.8f, 0.7f, 0.5f); var s2 = new Color(0.88f, 0.8f, 0.6f);
            var r1 = new Color(0.44f, 0.38f, 0.34f); var r2 = new Color(0.6f, 0.52f, 0.44f);
            var bed1 = new Color(0.36f, 0.5f, 0.45f); var bed2 = new Color(0.22f, 0.36f, 0.4f);
            for (int k = 0; k < verts.Length; k++)
            {
                var p = verts[k];
                float big = Mathf.PerlinNoise(p.x * 0.07f + 3f, p.z * 0.07f + 3f);
                float fine = Mathf.PerlinNoise(p.x * 0.8f, p.z * 0.8f);
                float kk = Mathf.Clamp01(big * 0.75f + fine * 0.3f);
                var c = Color.Lerp(g1, g2, kk);
                float forest = Mathf.Max(Mathf.Clamp01((-8f - p.x) / 5f), Mathf.Clamp01((p.z - 8f) / 4f));
                forest = Mathf.Max(forest, Mathf.Clamp01((Mathf.Abs(p.x) - Width / 2f + 3f) / 3f));
                c = Color.Lerp(c, Color.Lerp(f1, f2, kk), forest);
                c = Color.Lerp(c, Color.Lerp(s1, s2, fine), Sand(p));
                // 岸邊：濕沙；水底：越深越暗
                float wet = Smooth01(-0.05f, -0.3f, p.y);
                c = Color.Lerp(c, Color.Lerp(s1, s2, fine) * 0.92f, wet);
                c = Color.Lerp(c, Color.Lerp(bed1, bed2, Mathf.Clamp01((WaterY - p.y) / 0.5f)), Smooth01(WaterY + 0.05f, WaterY - 0.15f, p.y));
                // 懸崖：岩石，一層一層的橫紋
                float cliff = Smooth01(0.8f, 0.55f, normals[k].y);
                float band = Mathf.Repeat(p.y * 2.6f + fine * 0.5f, 1f);
                var rock = Color.Lerp(r1, r2, band < 0.5f ? 0.25f + fine * 0.3f : 0.75f + fine * 0.25f);
                c = Color.Lerp(c, rock, cliff);
                c.a = 1f;
                cols[k] = c;
            }
            mesh.colors = cols;
            mesh.RecalculateBounds();
            var go = new GameObject("GroundVisual");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mat = PetCozy.NewMaterial("GladeGround");
            if (mat != null) { mat.SetFloat("_RimStrength", 0f); mat.SetFloat("_ShadeEdge", -0.35f); }
            go.AddComponent<MeshRenderer>().sharedMaterial = mat != null ? mat : PetRoom.Mat("Ground", new Color(0.5f, 0.68f, 0.33f));
            var col = new GameObject("Ground");
            col.transform.SetParent(root, false);
            col.AddComponent<MeshCollider>().sharedMesh = mesh;
            PetArt.Solid(root, "SafetyFloor", new Vector3(0f, -3f, 0f), new Vector3(sx, 0.5f, sz));
            var outer = PetRoom.Part(root, PrimitiveType.Cube, new Vector3(0f, -1.15f, 0f), new Vector3(260f, 0.1f, 220f), PetRoom.Mat("OuterGround", new Color(0.32f, 0.48f, 0.26f)));
            outer.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Object.DestroyImmediate(outer.GetComponent<Collider>());
        }

        // ───────── 草叢＋小花（會隨風擺）─────────
        private static void BuildGrass(Transform root, System.Random rng)
        {
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var cols = new List<Color>(); var tris = new List<int>();
            var gBase = new Color(0.3f, 0.48f, 0.2f); var gTip1 = new Color(0.55f, 0.75f, 0.3f); var gTip2 = new Color(0.74f, 0.86f, 0.42f);
            Color[] petals = { new Color(1f, 0.95f, 0.88f), new Color(1f, 0.72f, 0.8f), new Color(1f, 0.86f, 0.35f), new Color(0.75f, 0.7f, 1f) };
            float hw = Width / 2f + 4f, hd = Depth / 2f + 4f;
            int tufts = 0;
            for (int tries = 0; tries < 24000 && tufts < 5200; tries++)
            {
                var p = new Vector3(-hw + (float)rng.NextDouble() * hw * 2f, 0f, -hd + (float)rng.NextDouble() * hd * 2f);
                if (Sand(p) > 0.25f) continue;
                if (PetPhys.FlatDist(p, HutPos) < 2.3f) continue;
                float clump = Mathf.PerlinNoise(p.x * 0.18f + 70f, p.z * 0.18f + 70f);
                if (clump < 0.36f) continue;
                float gy = Height(p);
                if (gy < -0.02f) continue;   // 水裡、岸邊不長
                if (Slope(p) > 0.45f || OnWayUp(p, 0.1f)) continue;            // 懸崖、石階上不長
                p.y = gy;
                tufts++;
                int blades = 4 + rng.Next(4);
                for (int b = 0; b < blades; b++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                    var side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.06f;
                    var off = new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * 0.4f;
                    float hgt = 0.22f + (float)rng.NextDouble() * 0.32f;
                    var lean = new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * 0.2f;
                    var tip = Color.Lerp(gTip1, gTip2, (float)rng.NextDouble());
                    int i0 = verts.Count;
                    verts.Add(p + off - side); verts.Add(p + off + side); verts.Add(p + off + lean + Vector3.up * hgt);
                    uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(1f, 0f)); uvs.Add(new Vector2(0.5f, 1f));
                    cols.Add(gBase); cols.Add(gBase); cols.Add(tip);
                    tris.Add(i0); tris.Add(i0 + 2); tris.Add(i0 + 1);
                }
                // 小花：一根細莖＋頂端一朵（菱形小片）。
                if (rng.NextDouble() < 0.22)
                {
                    var pc = petals[rng.Next(petals.Length)];
                    var fp = p + new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * 0.3f;
                    float fh = 0.3f + (float)rng.NextDouble() * 0.2f;
                    int i0 = verts.Count;
                    verts.Add(fp + new Vector3(-0.015f, 0f, 0f)); verts.Add(fp + new Vector3(0.015f, 0f, 0f)); verts.Add(fp + Vector3.up * fh);
                    uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(1f, 0f)); uvs.Add(new Vector2(0.5f, 1f));
                    cols.Add(gBase); cols.Add(gBase); cols.Add(gTip1);
                    tris.Add(i0); tris.Add(i0 + 2); tris.Add(i0 + 1);
                    float r = 0.07f; var top = fp + Vector3.up * fh;
                    float ya = (float)rng.NextDouble() * Mathf.PI;
                    var ax = new Vector3(Mathf.Cos(ya), 0f, Mathf.Sin(ya)) * r; var az = new Vector3(-Mathf.Sin(ya), 0.35f, Mathf.Cos(ya)) * r;
                    int j0 = verts.Count;
                    verts.Add(top - ax); verts.Add(top + az); verts.Add(top + ax); verts.Add(top - az);
                    for (int q = 0; q < 4; q++) { uvs.Add(new Vector2(0.5f, 1f)); cols.Add(pc); }
                    tris.Add(j0); tris.Add(j0 + 1); tris.Add(j0 + 2); tris.Add(j0); tris.Add(j0 + 2); tris.Add(j0 + 3);
                }
            }
            var mesh = new Mesh { name = "GladeGrass", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetColors(cols); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject("Grass");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r2 = go.AddComponent<MeshRenderer>();
            var sh = Shader.Find("PetProto/CozyGrass");
            r2.sharedMaterial = sh != null ? new Material(sh) { name = "CozyGrass" } : PetArt.GrassMat(new Color(0.3f, 0.47f, 0.22f), new Color(0.66f, 0.82f, 0.4f));
            r2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    /// <summary>
    /// 異域：每幀把中心和半徑交給 shader（失色＋沒有風）、管空中的光點。
    /// 異域外飄著暖色花粉；異域裡的灰塵停在半空中。按 G＝預覽修好的樣子（只是測試，修復方法之後再討論）。
    /// </summary>
    public sealed class PetVoidZone : MonoBehaviour
    {
        public Vector3 Center;
        public float FullRadius;
        public float Radius { get; private set; }
        public bool Restored { get; private set; }
        private float target;
        private ParticleSystem motes, dust;
        private ParticleSystem.Particle[] buf;
        private static readonly int VoidId = Shader.PropertyToID("_PetVoid");

        public void Init(Vector3 center, float radius, float width, float depth)
        {
            Center = center; FullRadius = radius; Radius = radius; target = radius;
            Apply();
            var sh = Shader.Find("PetProto/CozyMote");
            if (sh == null) return;
            var mat = new Material(sh) { name = "CozyMote" };

            // 暖色花粉、光點（整片空地）。
            motes = MakeSystem("Motes", mat, 360, new Vector3(width + 6f, 3.2f, depth + 6f), new Vector3(0f, 1.8f, 0f));
            var main = motes.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 11f);
            main.startSpeed = 0.04f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.13f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.92f, 0.6f, 0.75f), new Color(1f, 1f, 0.88f, 0.5f));
            var em = motes.emission; em.rateOverTime = 42f;
            var noise = motes.noise; noise.enabled = true; noise.strength = 0.35f; noise.frequency = 0.25f; noise.scrollSpeed = 0.15f;
            var vel = motes.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.08f, 0.22f); vel.y = new ParticleSystem.MinMaxCurve(0.02f, 0.08f); vel.z = new ParticleSystem.MinMaxCurve(0.02f, 0.1f);
            FadeInOut(motes);
            motes.Simulate(10f, true, true); motes.Play();

            // 異域裡的灰塵：幾乎不動（時間停住）。
            dust = MakeSystem("VoidDust", mat, 160, new Vector3(radius * 1.5f, 2.6f, radius * 1.5f), center + new Vector3(0f, 1.5f, 0f), ParticleSystemShapeType.Sphere);
            var dm = dust.main;
            dm.startLifetime = 9999f; dm.startSpeed = 0f; dm.simulationSpeed = 1f;
            dm.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
            dm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.7f, 0.72f, 0.82f, 0.35f), new Color(0.85f, 0.86f, 0.92f, 0.25f));
            var dsh = dust.shape; dsh.radius = radius * 0.8f; dsh.scale = new Vector3(1f, 0.35f, 1f);
            var dem = dust.emission; dem.rateOverTime = 0f; dem.SetBursts(new[] { new ParticleSystem.Burst(0f, 150) });
            dust.Simulate(0.05f, true, true); dust.Play();
            buf = new ParticleSystem.Particle[400];
        }

        private ParticleSystem MakeSystem(string name, Material mat, int max, Vector3 box, Vector3 pos, ParticleSystemShapeType shape = ParticleSystemShapeType.Box)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.maxParticles = max; main.simulationSpace = ParticleSystemSimulationSpace.World; main.playOnAwake = false;
            var sh = ps.shape; sh.enabled = true; sh.shapeType = shape; sh.scale = box;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat; r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return ps;
        }

        private static void FadeInOut(ParticleSystem ps)
        {
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
        }

        /// <summary>預覽：修好（半徑縮到 0）／變回失色。</summary>
        public void TogglePreview()
        {
            Restored = !Restored;
            target = Restored ? 0f : FullRadius;
            if (dust != null)
            {
                if (Restored) dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                else { dust.Clear(); dust.Play(); }
            }
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            if (Input.GetKeyDown(KeyCode.G)) TogglePreview();   // 測試用：預覽修好／變回去
        }

        /// <summary>每幀（PetGame.Step 呼叫）：異域半徑慢慢變化、把狀態交給 shader。</summary>
        public void Tick(float dt)
        {
            // 修好時從邊緣往中心慢慢收（約 3 秒）；變回去比較快。
            float speed = target < Radius ? FullRadius / 3f : FullRadius / 1.2f;
            Radius = Mathf.MoveTowards(Radius, target, speed * dt);
            Apply();
            KillMotesInside();
        }

        private void KillMotesInside()
        {
            if (motes == null || Radius < 0.05f) return;
            int n = motes.GetParticles(buf);
            bool changed = false;
            for (int i = 0; i < n; i++)
            {
                var p = buf[i].position;
                if (PetPhys.FlatDist(p, Center) < Radius + 0.3f && buf[i].remainingLifetime > 0.4f) { buf[i].remainingLifetime = 0.4f; changed = true; }
            }
            if (changed) motes.SetParticles(buf, n);
        }

        // 提燈的光圈、已經修好的地方（PetGame 每幀設定）。
        public Vector3 LightPos;
        public float LightRadius;
        public readonly Vector4[] Fixes = new Vector4[4];
        private static readonly int LightId = Shader.PropertyToID("_PetLight"), FixId = Shader.PropertyToID("_PetFix");

        public void Restore() { if (!Restored) TogglePreview(); }

        /// <summary>這個位置現在算不算「在異域裡」（不管燈）。</summary>
        public bool InVoid(Vector3 p) => Radius > 0.3f && PetPhys.FlatDist(p, Center) < Radius - 0.2f;

        public void Apply()
        {
            Shader.SetGlobalVector(VoidId, new Vector4(Center.x, Center.y, Center.z, Radius));
            Shader.SetGlobalVector(LightId, new Vector4(LightPos.x, LightPos.y, LightPos.z, LightRadius));
            Shader.SetGlobalVectorArray(FixId, Fixes);
        }

        private void OnDestroy() { Shader.SetGlobalVector(VoidId, Vector4.zero); Shader.SetGlobalVector("_PetSee", Vector4.zero); Shader.SetGlobalVector(LightId, Vector4.zero); Shader.SetGlobalVectorArray(FixId, new Vector4[4]); }
    }
}
