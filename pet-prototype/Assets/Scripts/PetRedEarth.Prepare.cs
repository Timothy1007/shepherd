using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 地面（高度、顏色）和草是蓋高原時最花時間的部分，而且都是純數學、不碰場景物件。
    /// 從工坊開始滾下山洞時就丟到背景執行緒先算（使用者 2026-12-17：換場的黑畫面太久），
    /// 全黑換到高原時直接拿來用；沒有預先算（例如直接開高原、F5）就當場算。
    /// </summary>
    public static partial class PetRedEarth
    {
        /// <summary>草的亂數種子（草用自己的亂數，才能跟其他擺設分開、提早算）。</summary>
        private const int GrassSeed = 4207;
        /// <summary>洞口地面比洞口地板高不到這麼多（m）的三角形不挖掉：門口的平地。</summary>
        private const float MouthDoorstep = 0.2f;

        private sealed class GroundData
        {
            public bool Painted, Vista, West, Folded, Relief;   // West: V4.2 灰盒的地形（PetRedEarth.WestV42）
            public float X0, Z0, Step;
            public int Nx, Nz;
            public Vector3[] Verts;
            public int[] Tris;
            public Color[] Colors;
            public Vector4[] BedTags;
            public readonly List<Vector3> GrassVerts = new List<Vector3>();
            public readonly List<Vector2> GrassUvs = new List<Vector2>();
            public readonly List<Color> GrassColors = new List<Color>();
            public readonly List<int> GrassTris = new List<int>();

            /// <summary>格點高度內插（就是地面網格三角形的高度）；網格外面才用精確的 Height。</summary>
            public float HeightAt(float x, float z)
            {
                float fx = (x - X0) / Step, fz = (z - Z0) / Step;
                int i = Mathf.FloorToInt(fx), j = Mathf.FloorToInt(fz);
                if (i < 0 || j < 0 || i >= Nx || j >= Nz) return Height(x, z);
                float tx = fx - i, tz = fz - j;
                int row = Nx + 1, a = j * row + i;
                float bottom = Mathf.Lerp(Verts[a].y, Verts[a + 1].y, tx);
                float top = Mathf.Lerp(Verts[a + row].y, Verts[a + row + 1].y, tx);
                return Mathf.Lerp(bottom, top, tz);
            }

            /// <summary>大概的坡度：上色、種草用，比每次重算 4 次 Height 快很多。擺道具還是用精確的 Slope。</summary>
            public float Slope(Vector3 p)
            {
                const float e = 0.35f;   // 跟 PetRedEarth.Slope 一樣的取樣距離，結果才接近
                float hx = HeightAt(p.x + e, p.z) - HeightAt(p.x - e, p.z), hz = HeightAt(p.x, p.z + e) - HeightAt(p.x, p.z - e);
                return new Vector2(hx, hz).magnitude / (2f * e);
            }
        }

        private static Task<GroundData> preparing;
        private static GroundData shownGround;

        /// <summary>
        /// 畫面上那層地面的高度（從已經算好的網格內插）。擺花草、石頭用這個：貼著看得到的地面，也比 Height 快上百倍。
        /// 碰撞、路線和玩法判斷還是用 Height。
        /// </summary>
        public static float ShownHeight(float x, float z) => shownGround != null ? shownGround.HeightAt(x, z) : Height(x, z);

        /// <summary>背景算好地面以後接著做的事（手繪高原先挑好草地的位置）。在背景執行緒上呼叫，不能碰場景物件。</summary>
        public static event System.Action GroundPrepared;

        /// <summary>在背景先算好地面和草（已經在算就不重複）。</summary>
        public static void PrepareInBackground()
        {
            if (preparing != null) return;
            bool painted = PetGame.PaintedPreview, vista = PetGame.VistaPreview;
            preparing = Task.Run(() =>
            {
                var ground = shownGround = ComputeGround(painted, vista);
                GroundPrepared?.Invoke();
                return ground;
            });
        }

        private static GroundData TakeGround()
        {
            var task = preparing;
            preparing = null;
            if (task != null)
            {
                try
                {
                    var d = task.Result;   // 還沒算完就等它（滾下山洞有 3 秒多，通常早就好了）
                    if (d.Painted == PetGame.PaintedPreview && d.Vista == PetGame.VistaPreview && d.West == WestV42 &&
                        d.Folded == WestV43 && d.Relief == WestV44) return d;
                }
                catch (System.Exception e) { Debug.LogWarning("高原地面預先計算失敗，改成當場算：" + e.Message); }
            }
            return ComputeGround(PetGame.PaintedPreview, PetGame.VistaPreview);
        }

        private static GroundData ComputeGround(bool painted, bool vista)
        {
            var d = new GroundData { Painted = painted, Vista = vista, West = WestV42, Folded = WestV43, Relief = WestV44 };
            float x0 = -WestReach - 22f, x1 = EastReach + 6f, z0 = -SouthReach - (painted ? 18f : 4f),
                z1 = HalfD + 48f, step = painted ? .25f : 1f / 3f;
            int nx = Mathf.RoundToInt((x1 - x0) / step), nz = Mathf.RoundToInt((z1 - z0) / step);
            d.X0 = x0; d.Z0 = z0; d.Step = step; d.Nx = nx; d.Nz = nz;
            var verts = d.Verts = new Vector3[(nx + 1) * (nz + 1)];
            d.Colors = new Color[verts.Length];
            d.BedTags = new Vector4[verts.Length];
            // 每個點互不相干：分給多個核心一起算
            Parallel.For(0, nz + 1, j =>
            {
                for (int i = 0; i <= nx; i++)
                {
                    float x = x0 + i * step, z = z0 + j * step;
                    verts[j * (nx + 1) + i] = new Vector3(x, Height(x, z), z);
                }
            });
            var tris = d.Tris = new int[nx * nz * 6];
            float mouthFloor = MouthFloor;
            int ti = 0;
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    int a = j * (nx + 1) + i, b = a + 1, cc = a + nx + 1, dd = cc + 1;
                    // 山洞口：岩壁上挖一個洞（洞口的石頭框住邊緣）。門口的平地留著（高度貼近洞口地板的不挖），
                    // 不然門口地面會破一個洞、看穿到地底下。
                    float cx = x0 + (i + 0.5f) * step, cz = z0 + (j + 0.5f) * step;
                    float cy = (verts[a].y + verts[b].y + verts[cc].y) / 3f;
                    if (Mathf.Abs(cx - MouthC.x) < 1.3f && cz > MouthC.z - 0.6f && cz < MouthC.z + 1.9f
                        && cy < mouthFloor + 2.35f && cy > mouthFloor + MouthDoorstep)
                    { for (int n = 0; n < 6; n++) tris[ti++] = a; continue; }
                    tris[ti++] = a; tris[ti++] = cc; tris[ti++] = b;
                    tris[ti++] = b; tris[ti++] = cc; tris[ti++] = dd;
                }
            // 上色要用的法線：跟 Mesh.RecalculateNormals 一樣把周圍三角形的面法線加起來（背景執行緒不能碰 Mesh）
            var normals = new Vector3[verts.Length];
            for (int t = 0; t < tris.Length; t += 3)
            {
                int a = tris[t], b = tris[t + 1], c = tris[t + 2];
                if (a == b) continue;   // 洞口挖掉的三角形
                var n = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]).normalized;
                normals[a] += n; normals[b] += n; normals[c] += n;
            }
            Parallel.For(0, verts.Length, k => GroundColor(d, k, normals[k].sqrMagnitude > 0f ? normals[k].normalized : Vector3.up));
            if (!painted) ComputeGrass(d);
            return d;
        }
    }
}
