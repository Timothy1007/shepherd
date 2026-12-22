using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    // 赤土高原：地面網格與顏色、斷崖外的遠景、草（各區共用；預先計算在 PetRedEarth.Prepare.cs）。
    public static partial class PetRedEarth
    {
        // ───────── 地面 ─────────
        private static GroundData BuildGround(Transform root)
        {
            var data = shownGround = TakeGround();
            var mesh = new Mesh { name = "RedEarthGround", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.vertices = data.Verts; mesh.triangles = data.Tris;
            mesh.RecalculateNormals();
            mesh.colors = data.Colors;
            mesh.SetUVs(3, data.BedTags);
            mesh.RecalculateBounds();
            var go = new GameObject("GroundVisual");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mat = PetCozy.NewMaterial("RedEarthGround");
            if (mat != null) { mat.SetFloat("_RimStrength", 0f); mat.SetFloat("_ShadeEdge", -0.35f); }
            go.AddComponent<MeshRenderer>().sharedMaterial = mat != null ? mat : PetRoom.Mat("Ground", Earth1);
            var col2 = new GameObject("Ground");
            col2.transform.SetParent(root, false);
            col2.AddComponent<MeshCollider>().sharedMesh = mesh;
            PetArt.Solid(root, "SafetyFloor", new Vector3(0f, -14f, 0f), new Vector3(200f, 0.5f, 200f));
            return data;
        }

        /// <summary>地面每一點的顏色、乾河道標記（純數學，背景執行緒也能算）。</summary>
        private static void GroundColor(GroundData data, int k, Vector3 normal)
        {
            {
                var verts = data.Verts; var bedTags = data.BedTags; var cols = data.Colors;
                var p = verts[k];
                float big = Mathf.PerlinNoise(p.x * 0.06f + 3f, p.z * 0.06f + 3f);
                float fine = Mathf.PerlinNoise(p.x * 0.9f, p.z * 0.9f);
                var col = Color.Lerp(Earth2, Earth1, Mathf.Clamp01(big * 0.8f + fine * 0.35f));
                // 乾草地（顏色偏金黃，草會長在這裡）
                float grass = Smooth(0.42f, 0.62f, Mathf.PerlinNoise(p.x * 0.11f + 40f, p.z * 0.11f + 40f));
                col = Color.Lerp(col, Color.Lerp(DryGrass, Earth1, fine * 0.5f), grass * 0.55f);
                // 被踩實的小路
                float trail = 1f - Smooth(0.7f, 1.6f, TrailDist(p) + (fine - 0.5f) * 0.6f);
                col = Color.Lerp(col, Color.Lerp(Path1, Path2, fine), trail * 0.8f);
                float valley = 1f - Smooth(3.2f, 6.4f, PetMural.Dist(p) + fine);
                if (valley > 0f)
                {
                    var mural = PetMural.ToLocal(p);
                    float track = Mathf.Abs(mural.x - .46f*(mural.z+1f)) + fine*.55f;
                    float worn = 1f - Smooth(.45f, 1.7f, track);
                    col = Color.Lerp(col, Color.Lerp(Path1, Path2, fine), valley*(.31f + .56f*worn));
                }
                // 乾河道：灰灰的、龜裂的泥（之後的異域）
                var local = PetRiver.Lc(p);
                float bed = local.x >= 0f
                    ? (1f - Smooth(PetRiver.HalfW - .12f, PetRiver.HalfW + .15f, Mathf.Abs(local.z)))
                        * (1f - Smooth(PetRiver.Length, PetRiver.Length + .3f, local.x))
                    : 1f - Smooth(1.82f, 2.48f, BedDistance(p.x, p.z));
                // Negative UV3.w is reserved for the terrain. Props never receive this tag.
                bedTags[k] = new Vector4(bed, 0f, 0f, -1f);
                float crack = 1f - 0.12f * Smooth(0.03f, 0f, Mathf.Abs(Mathf.PerlinNoise(p.x * 1.6f, p.z * 1.6f) - 0.5f));
                col = Color.Lerp(col, Color.Lerp(Bed1, Bed2, fine) * crack, bed);
                // 斷崖：一層一層的紅色岩層
                float cliff = Smooth(0.82f, 0.55f, normal.y);
                float band = Mathf.Repeat(p.y * 1.7f + fine * 0.35f + big * 0.6f, 1f);
                var rock = band < 0.3f ? Strata1 : band < 0.55f ? Strata2 : band < 0.62f ? StrataPale : band < 0.85f ? Strata3 : Strata2;
                rock = Color.Lerp(rock, rock * 0.85f, fine);
                col = Color.Lerp(col, rock, cliff);
                // 大山：越高越是裸露的深色岩石
                col = Color.Lerp(col, Color.Lerp(Hex(0x7E3E2A), Hex(0x96503A), fine), Smooth(MesaTop + 2.5f, MesaTop + 9f, p.y) * 0.8f);
                // 斷崖頂邊緣一點亮色（夕陽照到的邊）
                col = Color.Lerp(col, EarthLit, Smooth(0.86f, 0.95f, normal.y) * Smooth(0.2f, 1.5f, data.Slope(p)) * 0.25f);
                col.a = 1f;
                cols[k] = col;
            }
        }

        /// <summary>斷崖外面：遠方的低地（帶霧）、粉紅色的鹽湖、更遠的平頂山。</summary>
        private static void BuildDistance(Transform root)
        {
            if (PetGame.PaintedPreview) return; // D builds the full basin and salt flats.
            var low = PetRoom.Part(root, PrimitiveType.Cube, new Vector3(60f, -12.6f, 0f), new Vector3(140f, 0.2f, 180f), PetRoom.Mat("Lowland", Hex(0x9C5A3C)));
            low.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Object.DestroyImmediate(low.GetComponent<Collider>());
            var lake = PetRoom.Part(root, PrimitiveType.Cylinder, new Vector3(58f, -12.45f, 14f), new Vector3(34f, 0.02f, 20f), PetRoom.Mat("SaltLake", Hex(0xE7A9A0)));
            lake.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Object.DestroyImmediate(lake.GetComponent<Collider>());
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            var rng = new System.Random(5);
            // 遠方的平頂山（mesa），顏色偏淡，像隔著熱空氣
            foreach (var (x, z, w, hh) in new[] { (48f, -18f, 9f, 7f), (70f, 2f, 14f, 10f), (52f, 34f, 10f, 8f), (82f, 26f, 8f, 6f), (40f, 44f, 12f, 9f) })
            {
                var col = Color.Lerp(Hex(0xB0603E), Hex(0xE4B496), 0.45f);
                Cyl(v, c, tr, new Vector3(x, -12.5f, z), w * 0.55f, hh, col, 9, w * 0.42f);
                Cyl(v, c, tr, new Vector3(x, -12.5f + hh, z), w * 0.42f, 0.25f, col * 1.05f, 9, w * 0.4f);
            }
            for (int i = 0; i < c.Count; i++) { var k = c[i]; k.a = 1f; c[i] = k; }
            var go = PetGlade.MeshObject(root, "FarMesas", v, c, tr, propMat);
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ───────── 草 ─────────
        private static readonly Color GrassBase = Hex(0x8C6A2E), GrassTip = Hex(0xD8B25A);

        private static void BuildGrass(Transform root, GroundData data)
        {
            var mesh = new Mesh { name = "RedEarthGrass", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(data.GrassVerts); mesh.SetUVs(0, data.GrassUvs); mesh.SetColors(data.GrassColors); mesh.SetTriangles(data.GrassTris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject("Grass");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r2 = go.AddComponent<MeshRenderer>();
            var sh = Shader.Find("PetProto/CozyGrass");
            r2.sharedMaterial = sh != null ? new Material(sh) { name = "RedEarthGrass" } : PetArt.GrassMat(GrassBase, GrassTip);
            r2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>草叢的三角形（純數學，背景執行緒也能算）。用自己的亂數，不跟其他擺設共用，才能提早算。</summary>
        private static void ComputeGrass(GroundData data)
        {
            var rng = new System.Random(GrassSeed);
            var verts = data.GrassVerts; var uvs = data.GrassUvs; var cols = data.GrassColors; var tris = data.GrassTris;
            var gBase = GrassBase; var tip1 = GrassTip; var tip2 = Hex(0xE8CC80); var tip3 = Hex(0xB9A04A);
            int tufts = 0;
            for (int tries = 0; tries < 80000 && tufts < 12000; tries++)
            {
                var p = new Vector3(-WestReach + (float)rng.NextDouble() * (EastReach + WestReach), 0f, -SouthReach + (float)rng.NextDouble() * (HalfD + SouthReach));
                if (!Inside(p, 0.5f, true) || PetMural.Busy(p)) continue;   // 壁畫谷裡也長草（壁畫前、坑邊除外）
                float clump = Mathf.PerlinNoise(p.x * 0.11f + 40f, p.z * 0.11f + 40f);
                if (clump < 0.45f + (float)rng.NextDouble() * 0.12f) continue;
                if (TrailDist(p) < 1.1f || RiverDist(p) < 2.6f || data.Slope(p) > 0.5f) continue;
                if (PetPhys.FlatDist(p, MouthC) < 3.5f || PetPhys.FlatDist(p, VillageC) < VillageR - 0.5f) continue;
                p.y = data.HeightAt(p.x, p.z);   // 地面網格本身就是這些格點連成的三角形，內插的高度反而更貼地
                tufts++;
                int blades = 8 + rng.Next(6);
                for (int b = 0; b < blades; b++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                    var side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.035f;
                    var off = new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * 0.4f;
                    float hgt = 0.16f + (float)rng.NextDouble() * 0.24f;
                    var lean = new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * 0.14f;
                    float pick = (float)rng.NextDouble();
                    var tip = pick < 0.45f ? tip1 : pick < 0.8f ? tip2 : tip3;
                    int i0 = verts.Count;
                    verts.Add(p + off - side); verts.Add(p + off + side); verts.Add(p + off + lean + Vector3.up * hgt);
                    uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(1f, 0f)); uvs.Add(new Vector2(0.5f, 1f));
                    cols.Add(gBase); cols.Add(gBase); cols.Add(tip);
                    tris.Add(i0); tris.Add(i0 + 2); tris.Add(i0 + 1);
                }
            }
        }
    }
}
