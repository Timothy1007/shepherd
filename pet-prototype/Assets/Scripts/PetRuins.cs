using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 開場：陶匠工坊的廢墟（使用者 2026-12-10 同意的序章設計）。
    /// 一間倒塌的石造大屋子，像剖面模型：後牆（北、東）完整很高，前牆（南、西）塌到剩半截，牆外就是黑暗。
    /// 北牆是磚砌的大窯（拱頂塌了一半），窯口被塌下來的碎磚堵住，最大那顆球半埋在磚堆裡；窯的西邊有一條小煙道。
    /// 窯旁邊是風箱（踏板很重，三顆疊起來才踩得下去）；東牆邊是晾坯架（中間那顆卡在最上層）；東北角是柴堆和一綑可以推的柴。
    /// 陶匠住在這裡：西北角高起來的平台是睡覺的地方，南邊有餐桌。地板上有一扇活板門通到地窖（另外一個地方，全黑）。
    /// 主角＝三顆陶土球，大約 1 m 高；家具照人的尺寸做，所以對主角來說都很大。
    /// 刻意避開神殿、教堂的樣子：是一間普通的工坊兼住家。
    /// </summary>
    public static partial class PetRuins
    {
        // 大廳內側範圍（牆的中心線）
        // 使用者 2026-12-22：跑起來有點小 → 9×6.6 m 放大成 11×10 m。東牆、窯口、出口和機關不動，往西、南、北長
        private const float X0 = -6.5f, X1 = 4.5f, Z0 = -5.2f, Z1 = 4.8f, WallT = 0.5f;
        private const float RoofY = 2.9f, WallH = 3.0f;
        // 西北角平台
        private const float PlatX1 = -3.2f, PlatZ0 = 2.6f, PlatH = 0.5f, StepX0 = -5.4f, StepX1 = -4.2f;
        // 東牆缺口（出口）
        private const float BreachZ0 = -0.1f, BreachZ1 = 1.3f;
        // 北牆的窗
        private const float WinX0 = -0.6f, WinX1 = 0f, WinSill = 1.3f, WinTop = 2.3f;
        // 窯（北牆中間偏東）：外牆範圍、窯口、煙道
        private const float KX0 = 0.2f, KX1 = 3.3f, KZ0 = 1.5f, KWall = 0.3f;
        public const float KilnX0 = KX0, KilnX1 = KX1, KilnWall = KWall;   // 使用者 2026-12-11：窯太小，往東擴大
        private const float MouthX0 = 1.15f, MouthX1 = 1.65f, MouthH = 0.55f;
        // 窯口是空的拱門（使用者 2026-12-11）：兩側直到 MouthSpring，上面半圓。
        private const float MouthSpring = 0.3f;
        private static bool InArch(float x, float y) { float cx = (MouthX0 + MouthX1) / 2f, hw = (MouthX1 - MouthX0) / 2f, dx = x - cx; return Mathf.Abs(dx) < hw && (y < MouthSpring || y < MouthSpring + Mathf.Sqrt(hw * hw - dx * dx)); }
        private const float FlueZ0 = 2.45f, FlueZ1 = 2.85f, FlueH = 0.62f;   // 角色控制器跨步時會先往上抬，洞口要留一點頭頂空間

        public static readonly Quaternion MoonRotation = Quaternion.Euler(65f, 200f, 0f);   // 月亮高一點：光比較直、比較短（使用者 2026-12-10：光的角度怪）
        /// <summary>最小那顆在冷掉的窯裡醒來。</summary>
        public static readonly Vector3 StartPos = new Vector3(2.05f, 0.06f, 3.35f);   // 窯的深處醒來，要走一段才到餘燼；離牆遠一點，背後才放得下鏡頭
        /// <summary>窯裡的火（餘燼、柴、火）。</summary>
        public static readonly Vector3 FirePos = new Vector3(1.4f, 0.05f, 2.4f);   // 往裡面挪：小寶吸餘燼時，視線從窯口西邊那段矮牆看過去，不會被拱頂擋住
        /// <summary>窯口前面（推柴、吸火的地方）。</summary>
        public static readonly Vector3 MouthPos = new Vector3(1.4f, 0f, 1.25f);
        /// <summary>窯前牆的外側面（z）。</summary>
        public const float MouthWallFront = KZ0;
        public static readonly Vector3 FluePos = new Vector3(KX0 + KWall / 2f, 0f, (FlueZ0 + FlueZ1) / 2f);
        /// <summary>窯口前的碎磚堆（大球埋在裡面）。</summary>
        public static readonly Vector3 BrickPos = new Vector3(1.4f, 0f, 1.2f);
        public static readonly Vector3 BigPos = new Vector3(1.12f, 0f, 1.15f);
        /// <summary>晾坯架最上層（中球卡在這裡）。</summary>
        public static readonly Vector3 MidShelf = new Vector3(3.98f, 0.775f, -1.75f);
        /// <summary>木箱要推到這裡，中球才跳得下來。</summary>
        public static readonly Vector3 CrateSpot = new Vector3(3.45f, 0f, -1.75f);
        public static readonly Vector3 CrateStart = new Vector3(2.4f, 0f, -0.9f);
        public static readonly Vector3 BundleStart = new Vector3(3.25f, 0f, 1.0f);
        private static readonly Vector3 WheelPos = new Vector3(-2.0f, 0f, -0.1f);
        public static readonly Vector3 PedalPos = new Vector3(-0.78f, 0f, 1.2f);
        public static readonly Vector3 TrapPos = new Vector3(0.3f, 0f, -2.9f);
        public static readonly Vector3 TablePos = new Vector3(-3.4f, 0f, -3.3f);
        /// <summary>書桌（原本揉土台的位置往窯那側挪）。</summary>
        public static readonly Vector3 DeskPos = new Vector3(-4.0f, 0f, -0.9f);   // 使用者 2026-12-11：離麵包桌近一點，北邊的路要讓出來
        public static readonly Vector3 BreadPos = new Vector3(-3.4f - 0.25f * DecorScale, 0.76f * DecorScale + 0.04f, -3.3f + 0.12f * DecorScale);
        public static readonly Vector3 ExitPos = new Vector3(5.6f, 0f, 0.6f);
        /// <summary>山洞通道（東牆缺口外）：走路的那段、矮管道開始、盡頭；爬到 CutX 時切到高原。</summary>
        public const float TunnelX0 = 5.0f, DuctX0 = 9.0f, CutX = 14f, TunnelX1 = 18.5f;
        /// <summary>管道往下斜的坡度（約 9°）：「微微斜」，滾到切換點時低了約 0.8 m，看得出在往下滾但鏡頭不會晃。</summary>
        public const float DuctSlope = 0.16f;
        public const float DarkStart = 2.4f, DarkSmall = 7f, DarkLit = 14f;   // 房間放大後，火燒旺時要照得到最遠的西南角（離窯 11 m）
        public const float CrateSize = 0.42f;
        public static readonly Vector3 BundleSize = new Vector3(0.62f, 0.28f, 0.32f);

        // 地窖：放在很遠的地方（另一個房間），下去時鏡頭跟著換過去。
        public static readonly Vector3 CellarO = new Vector3(40f, 0f, 0f);
        public static Vector3 CellarArrive => CellarO + new Vector3(-3.55f, 0f, 0.85f);
        public static Vector3 LadderPos => CellarO + new Vector3(-4.05f, 0f, 1.3f);
        public static Vector3 MofuNook => CellarO + new Vector3(3.75f, 0f, 0.35f);
        public static Vector3 GapPos => CellarO + new Vector3(2.65f, 0f, 0.5f);   // 往東挪：西邊過道寬一點，合體推箱子才轉得過身
        public static bool InCellar(Vector3 p) => p.x > 30f;

        /// <summary>走出缺口了（轉場）。</summary>
        public static bool PastExit(Vector3 p) => p.x > 5.8f && p.x < 20f;
        /// <summary>靠近出口（還不能走的時候提示）。</summary>
        public static bool NearExit(Vector3 p) => p.x > 3.9f && p.x < 20f && Mathf.Abs(p.z - ExitPos.z) < 1.0f;

        /// <summary>推得動的東西（木箱、柴綑）：只會沿著被推的那一面直直移動。</summary>
        public sealed class Pushable
        {
            public string Name;
            public Transform T;
            public BoxCollider Col;
            public Vector3 Size;
            public bool Gone;
        }

        public sealed class Refs
        {
            public Transform Root, FireFx, Ember, Hatch, HatchHole, BellowsTop, Pedal, Bread;
            public Light FireLight, EmberLight;
            public Collider BrickCol, FlueGate, GapGate;
            public GameObject ExitBlock;
            /// <summary>只在第三人稱打開的補景（牆的上半截、天花板…），和原本只投影的那半片屋頂。</summary>
            public Transform ThirdDress;
            public Renderer HiddenRoof;
            public Transform[] Flames, Bricks;
            public Vector3[] BrickFrom;
            public ParticleSystem Embers;
            public Material MoteMat;
            public Pushable Crate, Bundle, CellarCrate;
            public readonly List<Pushable> Pushables = new List<Pushable>();
        }
        public static Refs Built { get; private set; }

        /// <summary>可以「看看」的東西（不必要）。</summary>
        public static readonly (Vector3 Pos, string Text)[] Looks =
        {
            (WheelPos, "轆轤上還有一團沒拉完的陶土……已經乾裂了。"),
            (new Vector3(3.55f, 0f, -2.3f), "一排還沒燒過的陶坯……有幾個，長得跟我們好像。"),
            (new Vector3(-5.55f, 0f, -2.1f), "釉缸都乾了，只剩一層灰灰的粉。"),
            (new Vector3(-1.1f, 0f, 4.15f), "刮刀、線鋸、木拍子……都掛在固定的位置。"),
            (new Vector3(3.9f, 0f, 3.2f), "水缸還是滿的……陶土最怕水了。"),
            (new Vector3(-5.0f, PlatH, 3.85f), "燒好的碗和罐子……像是正要出貨。"),
            (TablePos, "一杯茶……早就涼了。"),
            (DeskPos, "書疊得亂七八糟……有一本還攤開著。"),
            (new Vector3(3.6f, 0f, 3.7f), "一件沾滿陶土的舊外套。"),
        };

        /// <summary>直立的圓柱（可上下不同半徑）：杯子、壺、盤子用。bottom＝底面中心。</summary>
        private static void AddCyl(List<Vector3> v, List<Color> c, List<int> tr, Vector3 bottom, float r, float h, Color col, int sides = 10, float rTop = -1f)
        {
            if (rTop < 0f) rTop = r;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                var d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)); var d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                int s = v.Count;   // 側面
                v.Add(bottom + d0 * r); v.Add(bottom + d1 * r); v.Add(bottom + d1 * rTop + Vector3.up * h); v.Add(bottom + d0 * rTop + Vector3.up * h);
                for (int k = 0; k < 4; k++) c.Add(col * (0.92f + 0.08f * Mathf.Cos(a0 - 0.8f)));
                tr.AddRange(new[] { s, s + 2, s + 1, s, s + 3, s + 2 });
                s = v.Count;   // 頂面
                v.Add(bottom + Vector3.up * h); v.Add(bottom + d0 * rTop + Vector3.up * h); v.Add(bottom + d1 * rTop + Vector3.up * h);
                for (int k = 0; k < 3; k++) c.Add(col * 1.04f);
                tr.AddRange(new[] { s, s + 2, s + 1 });
            }
        }
        private static float RectIn(float x, float z, float x0, float x1, float z0, float z1) => Mathf.Min(Mathf.Min(x - x0, x1 - x), Mathf.Min(z - z0, z1 - z));
        /// <summary>地板範圍（大廳＋出口的一小段）；正＝在裡面。</summary>
        private static float FloorIn(float x, float z) => Mathf.Max(RectIn(x, z, X0 - 0.45f, X1 + 0.45f, Z0 - 0.45f, Z1 + 0.45f), RectIn(x, z, X1, 7.3f, BreachZ0 - 0.2f, BreachZ1 + 0.2f));

        public static float Height(float x, float z)
        {
            float edge = FloorIn(x, z);
            float bump = (Mathf.PerlinNoise(x * 0.6f + 3f, z * 0.6f + 3f) - 0.5f) * 0.04f;
            if (edge >= 0f) return bump;
            float jag = (Mathf.PerlinNoise(x * 1.7f, z * 1.7f) - 0.5f) * 0.5f;
            return bump - 4.5f * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((-edge + jag * 0.3f) / 0.6f));
        }

        public static Vector3 OnGround(Vector3 p, float lift = 0f) => new Vector3(p.x, Height(p.x, p.z) + lift, p.z);

        public static PetMap.Layout Build(Transform parent)
        {
            var root = new GameObject("Map").transform;
            root.SetParent(parent, false);
            var R = new Refs { Root = root };
            Built = R;
            var L = new PetMap.Layout { PlayerStart = OnGround(StartPos, 0.05f) };
            PetMap.Occluders.Clear();
            var rng = new System.Random(7);
            var mat = PetCozy.NewMaterial("RuinProps");
            var wallMat = PetCozy.NewMaterial("RuinWalls");
            if (wallMat != null) wallMat.SetFloat("_SeeThrough", 1f);
            var moteShader = Shader.Find("PetProto/CozyMote");
            if (moteShader != null) R.MoteMat = new Material(moteShader) { name = "CozyMote" };

            BuildGround(root);
            BuildWalls(root, wallMat, mat, rng, R);
            BuildRoof(root, wallMat, rng);
            BuildKiln(root, wallMat, mat, rng, R);
            BuildProps(root, mat, rng, R);
            BuildCellar(root, wallMat, mat, rng, R);
            BuildMoonlight(root, R);
            BuildGrass(root, rng);
            BuildRoomToGrow(root, mat);
            BuildThirdPersonDress(R, wallMat, mat);

            // 用不到的機關藏起來。
            L.World = new PetWorldLayout { Plate = new Vector3(0f, -40f, 300f), Gate = new Vector3(20f, -40f, 300f), Exit = new Vector3(0f, -40f, 999f), Crates = new (Vector3, bool)[0], Hidden = true };
            Physics.SyncTransforms();
            return L;
        }

        // ───────── 地板：整片石板（牆邊有青苔、裂縫），邊緣是往下掉的岩基 ─────────
        private static void BuildGround(Transform root)
        {
            float sx = 19.8f, sz = 15f, step = 0.15f, cx = 0.6f;
            int nx = Mathf.RoundToInt(sx / step), nz = Mathf.RoundToInt(sz / step);
            var verts = new Vector3[(nx + 1) * (nz + 1)];
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float x = cx - sx / 2f + i * step, z = -sz / 2f + j * step;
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
            var mesh = new Mesh { name = "RuinGround", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.vertices = verts; mesh.triangles = tris;
            mesh.RecalculateNormals();
            var normals = mesh.normals;
            var cols = new Color[verts.Length];
            var flag1 = new Color(0.56f, 0.53f, 0.48f); var flag2 = new Color(0.64f, 0.61f, 0.55f); var grout = new Color(0.34f, 0.32f, 0.29f);
            var moss = new Color(0.36f, 0.44f, 0.27f); var dirt = new Color(0.42f, 0.35f, 0.28f);
            var rock1 = new Color(0.26f, 0.23f, 0.21f); var rock2 = new Color(0.36f, 0.32f, 0.28f);
            for (int k = 0; k < verts.Length; k++)
            {
                var p = verts[k];
                float fine = Mathf.PerlinNoise(p.x * 1.3f, p.z * 1.3f), big = Mathf.PerlinNoise(p.x * 0.35f + 11f, p.z * 0.35f + 11f);
                float gx = p.x / 0.75f + (Mathf.Floor(p.z / 0.55f) % 2f) * 0.5f, gz = p.z / 0.55f;
                bool seam = Mathf.Abs(gx - Mathf.Round(gx)) < 0.06f || Mathf.Abs(gz - Mathf.Round(gz)) < 0.08f;
                float tile = Mathf.PerlinNoise(Mathf.Floor(gx) * 3.1f, Mathf.Floor(gz) * 2.7f);
                var c = seam ? grout : Color.Lerp(flag1, flag2, tile);
                // 牆根：青苔、泥土；破掉的石板
                float wallDist = -RectIn(p.x, p.z, X0 + 0.25f, X1 - 0.25f, Z0 + 0.25f, Z1 - 0.25f);
                float nearWall = Mathf.Clamp01(1f - (-wallDist) / 0.9f);
                c = Color.Lerp(c, Color.Lerp(dirt, moss, fine), nearWall * (0.4f + 0.5f * big));
                if (tile < 0.22f && !seam) c = Color.Lerp(c, dirt, 0.55f);
                // 石堆下面（屋頂塌下來的地方）：灰塵、碎石
                float rub = Mathf.Clamp01(1f - PetPhys.FlatDist(p, BrickPos) / 1.4f);
                c = Color.Lerp(c, new Color(0.5f, 0.47f, 0.42f), rub * 0.6f);
                float cliff = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.85f, 0.5f, normals[k].y));
                float band = Mathf.Repeat(p.y * 2.4f + fine * 0.6f, 1f);
                if (FloorIn(p.x, p.z) < 0f) c = Color.Lerp(c, Color.Lerp(rock1, rock2, band < 0.5f ? 0.2f + fine * 0.3f : 0.7f + fine * 0.3f), Mathf.Max(cliff, 0.6f));
                c.a = 1f;
                cols[k] = c;
            }
            mesh.colors = cols;
            mesh.RecalculateBounds();
            var go = new GameObject("GroundVisual");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var m = PetCozy.NewMaterial("RuinGround");
            if (m != null) { m.SetFloat("_RimStrength", 0f); m.SetFloat("_ShadeEdge", -0.35f); }
            go.AddComponent<MeshRenderer>().sharedMaterial = m != null ? m : PetRoom.Mat("Ground", flag1);
            var col = new GameObject("Ground");
            col.transform.SetParent(root, false);
            col.AddComponent<MeshCollider>().sharedMesh = mesh;
            PetArt.Solid(root, "SafetyFloor", new Vector3(cx, -5f, 0f), new Vector3(sx, 0.5f, sz));
        }

        // ───────── 牆：後面完整、前面塌掉；西北平台＋樓梯；出口 ─────────
        private static void BuildWalls(Transform root, Material wallMat, Material mat, System.Random rng, Refs R)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            var st1 = new Color(0.68f, 0.64f, 0.57f); var st2 = new Color(0.73f, 0.69f, 0.61f); var st3 = new Color(0.62f, 0.59f, 0.53f);
            // fill：只有第三人稱看得到的上半截（原鏡頭從西南看進來，補高會擋住它）。用自己的亂數，原本的牆不會變
            var fv = new List<Vector3>(); var fc = new List<Color>(); var ft = new List<int>(); var fillRng = new System.Random(23);
            void Wall(Vector3 a, Vector3 b, System.Func<float, float> height, System.Func<float, float> fill = null)
            {
                var dir = b - a; float len = dir.magnitude; dir /= len;
                var rot = Quaternion.LookRotation(Vector3.Cross(dir, Vector3.up));
                float course = 0.34f;
                for (float u = 0f; u < len - 0.05f;)
                {
                    float bw = Mathf.Min(0.6f + (float)rng.NextDouble() * 0.3f, len - u);
                    float hgt = height((u + bw / 2f) / len);
                    int rows = Mathf.Max(0, Mathf.RoundToInt(hgt / course));
                    for (int r = 0; r < rows; r++)
                    {
                        float off = r % 2 == 0 ? 0f : 0.18f;
                        float cu = Mathf.Clamp(u + bw / 2f + off, bw / 2f, len - bw / 2f);
                        var center = a + dir * cu + Vector3.up * (course * (r + 0.5f));
                        var col = (r + Mathf.RoundToInt(u * 3f)) % 3 == 0 ? st1 : (r % 2 == 0 ? st2 : st3);
                        var jitter = Quaternion.Euler(0f, ((float)rng.NextDouble() - 0.5f) * 2.5f, 0f);
                        PetGlade.AddBox(v, c, tr, center, new Vector3(WallT * (0.94f + (float)rng.NextDouble() * 0.1f), course * 0.95f, bw * 0.97f), rot * jitter * Quaternion.Euler(0f, 90f, 0f), col);
                    }
                    if (fill != null)
                        for (int r = rows; r < Mathf.RoundToInt(fill((u + bw / 2f) / len) / course); r++)
                        {
                            float cu = Mathf.Clamp(u + bw / 2f + (r % 2 == 0 ? 0f : 0.18f), bw / 2f, len - bw / 2f);
                            PetGlade.AddBox(fv, fc, ft, a + dir * cu + Vector3.up * (course * (r + 0.5f)), new Vector3(WallT * (0.92f + (float)fillRng.NextDouble() * 0.12f), course * 0.95f, bw * 0.97f),
                                rot * Quaternion.Euler(0f, 90f + ((float)fillRng.NextDouble() - 0.5f) * 2.5f, 0f), (r + Mathf.RoundToInt(u * 3f)) % 3 == 0 ? st1 : (r % 2 == 0 ? st2 : st3));
                        }
                    if (hgt > 0.15f || fill != null)
                        PetArt.Solid(root, "WallCol", a + dir * (u + bw / 2f) + Vector3.up * 1.5f, new Vector3(bw, 3f, WallT), Quaternion.LookRotation(dir).eulerAngles.y + 90f);
                    u += bw;
                }
            }
            float Jag(float u, float baseH, float amp, float seed) => Mathf.Max(0f, baseH + amp * (Mathf.PerlinNoise(u * 4f + seed, seed) - 0.5f) * 2f);
            // 北牆（後）：完整，中間偏左一扇窗
            Wall(new Vector3(X0, 0f, Z1), new Vector3(X1, 0f, Z1), u => { float x = Mathf.Lerp(X0, X1, u); return x > WinX0 && x < WinX1 ? WinSill : WallH; });
            for (float x = WinX0 + 0.1f; x < WinX1; x += 0.3f)   // 窗上的過樑
                PetGlade.AddBox(v, c, tr, new Vector3(x + 0.05f, (WinTop + WallH) / 2f, Z1), new Vector3(WallT, WallH - WinTop, 0.32f), Quaternion.identity, st2);
            // 東牆（後）：完整，中間塌開一個缺口（出口）
            Wall(new Vector3(X1, 0f, Z0), new Vector3(X1, 0f, BreachZ0), u => Mathf.Lerp(1.9f, WallH, Mathf.SmoothStep(0f, 1f, u * 1.6f)) - (u > 0.8f ? (u - 0.8f) * 2.5f : 0f));
            Wall(new Vector3(X1, 0f, BreachZ1), new Vector3(X1, 0f, Z1), u => u < 0.15f ? Mathf.Lerp(1.8f, WallH, u / 0.15f) : WallH);
            // 西牆（前左）：塌了，從南邊很矮往北慢慢升高接到後牆
            Wall(new Vector3(X0, 0f, Z0), new Vector3(X0, 0f, Z1), u => Jag(u, 0.45f + 2.2f * u * u * u, 0.15f, 4.1f), u => RuinedTop(u, 0.42f, 1.3f));
            // 南牆（前）：只剩一排兩排，靠東邊升高接到東牆
            Wall(new Vector3(X0, 0f, Z0), new Vector3(X1, 0f, Z0), u => Jag(u, 0.4f + (u > 0.75f ? (u - 0.75f) * 6f : 0f), 0.18f, 2.2f), u => RuinedTop(u, 0.36f, 5.7f));
            R.ThirdDress = new GameObject("ThirdPersonDress").transform;
            R.ThirdDress.SetParent(root, false);
            NoShadow(PetGlade.MeshObject(R.ThirdDress, "WallsUpper", fv, fc, ft, wallMat));
            // 西北角的柱子（後面角落高高的）、靠平台的一根石柱
            for (int r = 0; r < 9; r++)
                PetGlade.AddBox(v, c, tr, new Vector3(X1, 0.17f + r * 0.34f, Z1), new Vector3(0.75f, 0.32f, 0.75f), Quaternion.Euler(0f, r * 4f, 0f), r % 2 == 0 ? st1 : st3);
            var pillar = new Vector3(-2.9f, 0f, 2.2f);
            for (int r = 0; r < 8; r++)
                PetGlade.AddBox(v, c, tr, pillar + Vector3.up * (0.18f + r * 0.36f), new Vector3(0.48f, 0.34f, 0.48f), Quaternion.Euler(0f, r * 9f, 0f), r % 2 == 0 ? st2 : st1);
            PetGlade.AddBox(v, c, tr, pillar + Vector3.up * 2.86f, new Vector3(0.62f, 0.12f, 0.62f), Quaternion.identity, st3);
            PetArt.SolidCylinder(root, "PillarCol", pillar, 0.3f, 3f);
            var walls = PetGlade.MeshObject(root, "RuinWalls", v, c, tr, wallMat);
            PetMap.Occluders.AddRange(walls.GetComponentsInChildren<Renderer>());

            // 平台（高 0.5）＋兩階樓梯
            v = new List<Vector3>(); c = new List<Color>(); tr = new List<int>();
            float px0 = X0 + WallT / 2f, pz1 = Z1 - WallT / 2f;
            var pc = new Vector3((px0 + PlatX1) / 2f, PlatH / 2f, (PlatZ0 + pz1) / 2f);
            var ps = new Vector3(PlatX1 - px0, PlatH, pz1 - PlatZ0);
            PetGlade.AddBox(v, c, tr, pc, ps, Quaternion.identity, new Color(0.6f, 0.57f, 0.51f));
            for (float x = px0 + 0.2f; x < PlatX1; x += 0.62f)   // 平台邊緣一排收邊石（比較看得出高低差）
                PetGlade.AddBox(v, c, tr, new Vector3(x + 0.1f, PlatH - 0.06f, PlatZ0 + 0.12f), new Vector3(0.6f, 0.14f, 0.26f), Quaternion.Euler(0f, ((float)rng.NextDouble() - 0.5f) * 3f, 0f), new Color(0.72f, 0.68f, 0.6f));
            PetArt.Solid(root, "PlatformCol", pc, ps);
            for (int s = 0; s < 2; s++)
            {
                float h = PlatH * (s + 1) / 3f, z0 = PlatZ0 - (2 - s) * 0.3f, z1 = PlatZ0;
                var sc = new Vector3((StepX0 + StepX1) / 2f, h / 2f, (z0 + z1) / 2f);
                var ss = new Vector3(StepX1 - StepX0, h, z1 - z0);
                PetGlade.AddBox(v, c, tr, sc, ss, Quaternion.identity, s == 0 ? new Color(0.66f, 0.62f, 0.55f) : new Color(0.7f, 0.66f, 0.58f));
                PetArt.Solid(root, "StepCol", sc, ss);
            }
            PetGlade.MeshObject(root, "RuinPlatform", v, c, tr, mat);

            // 出口：缺口外一小段路，兩邊擋住，餵完毛球才打開
            foreach (float z in new[] { BreachZ0 - 0.25f, BreachZ1 + 0.25f })
                PetArt.Solid(root, "ExitLaneWall", new Vector3(6f, 1.5f, z), new Vector3(3f, 3f, 0.3f));
            R.ExitBlock = PetArt.Solid(root, "ExitBlock", new Vector3(5.0f, 1.5f, ExitPos.z), new Vector3(0.3f, 3f, 2f));
            // 缺口外面是山洞通道（使用者 2026-12-12）：先走一小段山洞，再鑽一段很矮的管道，管道中間接到高原那一頭
            PetTunnel.Build(root, new[]
            {
                new PetTunnel.Seg { A = new Vector3(TunnelX0, 0f, ExitPos.z), B = new Vector3(DuctX0, 0f, ExitPos.z), W = BreachZ1 - BreachZ0, H = 2.12f },
                new PetTunnel.Seg { A = new Vector3(DuctX0, 0f, ExitPos.z), B = new Vector3(TunnelX1, 0f, ExitPos.z), W = 1.12f, H = 1.55f, CapB = true },
            });   // 剖面上緣不要高過工坊後牆（從工坊裡看不到）
            // 地板以外（大廳前面那一圈岩基）擋住，免得從矮牆的縫走出去
            PetArt.Solid(root, "BaseEdgeS", new Vector3((X0 + X1) / 2f, 1.5f, Z0 - 0.75f), new Vector3(X1 - X0 + 2f, 3f, 0.3f));
            PetArt.Solid(root, "BaseEdgeW", new Vector3(X0 - 0.75f, 1.5f, (Z0 + Z1) / 2f), new Vector3(0.3f, 3f, Z1 - Z0 + 1.4f));
        }

        // ───────── 屋頂：靠後牆一條＋東邊一整條看得到（木椽＋木板，有破洞）；其他部分只擋月光、不擋鏡頭 ─────────
        private static readonly Rect[] RoofHoles =
        {
            Rect.MinMaxRect(-0.95f, 3.55f, -0.15f, 4.25f),   // 月光落在主角醒來的地方
            Rect.MinMaxRect(2.45f, -0.45f, 3.3f, 0.4f),      // 月光落在那堆塌下來的石頭上
        };
        private const float RoofFrontZ = 3.4f, RoofEastX = 2.4f;
        private static bool RoofVisible(float x, float z) => z > RoofFrontZ || x > RoofEastX;

        /// <summary>光從某一點照到地上的位置。</summary>
        public static Vector3 MoonHit(Vector3 from)
        {
            var d = MoonRotation * Vector3.forward;
            return from + d * (from.y / -d.y);
        }

        private static void BuildRoof(Transform root, Material wallMat, System.Random rng)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            var sv = new List<Vector3>(); var sc = new List<Color>(); var st = new List<int>();
            var w1 = new Color(0.46f, 0.34f, 0.24f); var w2 = new Color(0.54f, 0.4f, 0.28f); var w3 = new Color(0.36f, 0.26f, 0.18f);
            bool InHole(float x, float z, float pad) { foreach (var o in RoofHoles) if (x > o.xMin - pad && x < o.xMax + pad && z > o.yMin - pad && z < o.yMax + pad) return true; return false; }
            // 椽子（南北向）：碰到破洞就斷開，斷口垂下來一截
            for (float x = X0 + 0.5f; x < X1; x += 1.0f)
            {
                float zStart = x > RoofEastX ? Z0 - 0.2f : RoofFrontZ;
                var cuts = new List<Rect>();
                foreach (var o in RoofHoles) if (x > o.xMin - 0.08f && x < o.xMax + 0.08f) cuts.Add(o);
                cuts.Sort((a, b) => a.yMin.CompareTo(b.yMin));
                float z0 = zStart;
                foreach (var o in cuts)
                {
                    if (o.yMin > z0 + 0.1f) PetGlade.AddBox(v, c, tr, new Vector3(x, RoofY - 0.06f, (z0 + o.yMin) / 2f), new Vector3(0.15f, 0.17f, o.yMin - z0), Quaternion.identity, w3);
                    PetGlade.AddBox(v, c, tr, new Vector3(x, RoofY - 0.32f, o.yMin + 0.22f), new Vector3(0.15f, 0.17f, 0.6f), Quaternion.Euler(-48f, 0f, 0f), w3);
                    z0 = Mathf.Max(z0, o.yMax);
                }
                if (Z1 + 0.2f > z0 + 0.1f) PetGlade.AddBox(v, c, tr, new Vector3(x, RoofY - 0.06f, (z0 + Z1 + 0.2f) / 2f), new Vector3(0.15f, 0.17f, Z1 + 0.2f - z0), Quaternion.identity, w3);
            }
            // 看得到的屋頂邊緣的大樑（L 形）
            PetGlade.AddBox(v, c, tr, new Vector3((X0 + RoofEastX) / 2f, RoofY - 0.08f, RoofFrontZ), new Vector3(RoofEastX - X0, 0.2f, 0.2f), Quaternion.Euler(0f, 0f, 0.6f), w3);
            PetGlade.AddBox(v, c, tr, new Vector3(RoofEastX, RoofY - 0.08f, (Z0 + RoofFrontZ) / 2f), new Vector3(0.2f, 0.2f, RoofFrontZ - Z0), Quaternion.identity, w3);
            // 木板：東西向一排一排；看不到的部分另外放（只投影）
            int row = 0;
            for (float z = Z0 - 0.2f; z < Z1 + 0.3f; z += 0.3f, row++)
                for (float x = X0 - 0.3f; x < X1 + 0.3f;)
                {
                    float len = 0.6f + (float)rng.NextDouble() * 0.5f;
                    float cx = x + len / 2f;
                    bool hole = InHole(cx, z, 0f) || InHole(x + 0.08f, z, 0f) || InHole(x + len - 0.08f, z, 0f);
                    if (!hole)
                    {
                        bool vis = RoofVisible(cx, z);
                        // 看得到的屋頂和看不到的交界：板子在交界處截斷、參差不齊
                        if (vis && !RoofVisible(x, z)) { float cut = RoofEastX; len = x + len - cut; x = cut; cx = x + len / 2f; }
                        bool edgeGap = vis && ((Mathf.Abs(z - RoofFrontZ - 0.15f) < 0.16f && cx < RoofEastX) || (Mathf.Abs(x - RoofEastX) < 0.05f)) && rng.NextDouble() < 0.4;
                        if (!edgeGap && len > 0.15f)
                        {
                            var col = row % 3 == 0 ? w1 : (row % 3 == 1 ? w2 : w1 * 0.92f);
                            var center = new Vector3(cx, RoofY + 0.06f + (row % 2) * 0.015f, z);
                            var size = new Vector3(len * 0.98f, 0.07f, 0.29f);
                            if (vis) PetGlade.AddBox(v, c, tr, center, size, Quaternion.Euler(0f, 0f, ((float)rng.NextDouble() - 0.5f) * 3f), col);
                            else PetGlade.AddBox(sv, sc, st, center, size, Quaternion.identity, col);
                        }
                    }
                    x += len;
                }
            // 屋樑上吊著的乾草藥（窯的西邊）
            var herb = new Color(0.46f, 0.52f, 0.3f); var herb2 = new Color(0.58f, 0.5f, 0.3f);
            for (int i = 0; i < 4; i++)
            {
                var p = new Vector3(-0.5f + i * 0.0f + 0.5f, RoofY - 0.5f, 3.55f) + new Vector3(i * 0.28f, 0f, 0f);
                PetGlade.AddBox(v, c, tr, p + Vector3.up * 0.22f, new Vector3(0.015f, 0.44f, 0.015f), Quaternion.identity, w3);
                PetGlade.AddBox(v, c, tr, p - Vector3.up * 0.05f, new Vector3(0.12f, 0.26f, 0.12f), Quaternion.Euler(0f, i * 30f, 4f), i % 2 == 0 ? herb : herb2);
            }
            var roof = PetGlade.MeshObject(root, "RuinRoof", v, c, tr, wallMat);
            PetMap.Occluders.AddRange(roof.GetComponentsInChildren<Renderer>());
            var shadowRoof = PetGlade.MeshObject(root, "RuinRoofShadow", sv, sc, st, wallMat);
            Built.HiddenRoof = shadowRoof.GetComponent<Renderer>();
            foreach (var r in shadowRoof.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        }

        // ───────── 磚：一層一層錯開排（hole＝留空的地方：沿牆的位置 u、高度 y）─────────
        /// <summary>窯前牆在 x 處的頂部高度（每一塊磚寬左右變一次）：火源前面最矮，兩側高，窯口上方留一排。</summary>
        private static float FrontTop(float x)
        {
            float n = Mathf.Repeat(Mathf.Sin(Mathf.Floor(x / 0.13f) * 12.9898f) * 43758.5453f, 1f);
            if (x > MouthX0 - 0.1f && x < MouthX1 + 0.1f) return MouthH + 0.12f;   // 拱門上面留一排磚（拱圈另外做）
            if (x > 0.8f && x < 2.75f) return 0.3f + 0.22f * n;
            return 0.84f + 0.16f * n;
        }

        /// <summary>那個位置實際剩下的磚的頂面（一排 0.12）。</summary>
        private static float FrontSurface(float x) => (Mathf.Floor((FrontTop(x) - 0.06f) / 0.12f) + 1f) * 0.12f;
        private static void BrickWall(List<Vector3> v, List<Color> c, List<int> tr, System.Random rng, float x0, float x1, float z0, float z1, float y0, float y1, System.Func<float, float, bool> hole, Color b1, Color b2)
        {
            bool alongX = (x1 - x0) >= (z1 - z0);
            float len = alongX ? x1 - x0 : z1 - z0, thick = alongX ? z1 - z0 : x1 - x0;
            const float course = 0.12f, bl = 0.26f;
            int row = 0;
            for (float y = y0; y < y1 - 0.02f; y += course, row++)
            {
                float hgt = Mathf.Min(course, y1 - y);
                for (float u = row % 2 == 0 ? 0f : -bl / 2f; u < len - 0.01f; u += bl)
                {
                    float a = Mathf.Max(0f, u), b = Mathf.Min(len, u + bl);
                    if (b - a < 0.04f) continue;
                    float mid = (a + b) / 2f;
                    if (hole != null && hole(mid, y + hgt / 2f)) continue;
                    var col = Color.Lerp(b1, b2, (float)rng.NextDouble());
                    var center = alongX ? new Vector3(x0 + mid, y + hgt / 2f, (z0 + z1) / 2f) : new Vector3((x0 + x1) / 2f, y + hgt / 2f, z0 + mid);
                    var size = alongX ? new Vector3((b - a) * 0.96f, hgt * 0.92f, thick) : new Vector3(thick, hgt * 0.92f, (b - a) * 0.96f);
                    PetGlade.AddBox(v, c, tr, center, size, Quaternion.Euler(0f, ((float)rng.NextDouble() - 0.5f) * 1.5f, 0f), col);
                }
            }
        }

        // ───────── 北牆的窯（取代壁爐）：磚砌、拱頂塌了一半；窯口有鐵柵、被碎磚堵住；西邊一條小煙道 ─────────
        private static void BuildKiln(Transform root, Material wallMat, Material mat, System.Random rng, Refs R)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            var b1 = new Color(0.66f, 0.38f, 0.27f); var b2 = new Color(0.56f, 0.31f, 0.23f); var soot = new Color(0.16f, 0.13f, 0.12f);
            float zf = Z1 - WallT / 2f;
            float kx0 = KX0, kx1 = KX1, kz0 = KZ0, w = KWall;
            // 西牆（煙道從這裡穿出去）、東牆、前牆（窯口）
            BrickWall(v, c, tr, rng, kx0, kx0 + w, kz0, zf, 0f, 1.2f, (u, y) => { float z = kz0 + u; return z > FlueZ0 && z < FlueZ1 && y < FlueH; }, b1, b2);
            BrickWall(v, c, tr, rng, kx1 - w, kx1, kz0, zf, 0f, 1.2f, null, b1, b2);
            // 前牆頂部高低錯落（使用者 2026-12-11）：火源前面那段塌得比較矮，小寶在裡面吸餘燼時不會被整片擋住；窯口上方至少留一排磚。
            BrickWall(v, c, tr, rng, kx0 + w, kx1 - w, kz0, kz0 + w, 0f, 1.0f, (u, y) => { float x = kx0 + w + u; return InArch(x, y) || y > FrontTop(x); }, b1, b2);
            // 拱圈：沿著半圓排一圈楔形磚，兩側立兩根磚柱
            {
                float cx = (MouthX0 + MouthX1) / 2f, hw = (MouthX1 - MouthX0) / 2f, rr = hw + 0.05f;
                for (int i = 0; i <= 8; i++)
                {
                    float a = Mathf.PI * i / 8f;
                    var p = new Vector3(cx + Mathf.Cos(a) * rr, MouthSpring + Mathf.Sin(a) * rr, kz0 + w / 2f);
                    PetGlade.AddBox(v, c, tr, p, new Vector3(0.11f, 0.1f, w + 0.03f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f), Color.Lerp(b1, b2, (float)rng.NextDouble()) * 0.92f);
                }
                foreach (float sx in new[] { -1f, 1f })
                    for (int k = 0; k < 3; k++)
                        PetGlade.AddBox(v, c, tr, new Vector3(cx + sx * rr, 0.05f + k * 0.1f, kz0 + w / 2f), new Vector3(0.1f, 0.09f, w + 0.03f), Quaternion.identity, Color.Lerp(b1, b2, (float)rng.NextDouble()) * 0.92f);
            }
            // 牆頭上幾塊鬆掉、歪著的磚
            for (int i = 0; i < 9; i++)
            {
                float x = 0.75f + i * 0.27f + ((float)rng.NextDouble() - 0.5f) * 0.1f;
                if (x > kx1 - w - 0.1f) break;
                float wallTop = FrontSurface(x);
                var brick = new Vector3(x, wallTop + 0.05f, kz0 + w / 2f + ((float)rng.NextDouble() - 0.5f) * 0.12f);
                PetGlade.AddBox(v, c, tr, brick, new Vector3(0.24f, 0.1f, 0.12f), Quaternion.Euler(((float)rng.NextDouble() - 0.5f) * 24f, (float)rng.NextDouble() * 70f - 35f, ((float)rng.NextDouble() - 0.5f) * 30f), Color.Lerp(b1, b2, (float)rng.NextDouble()));
                if (i % 3 == 1)   // 疊第二塊，更亂一點
                    PetGlade.AddBox(v, c, tr, brick + new Vector3(0.05f, 0.1f, 0.02f), new Vector3(0.22f, 0.1f, 0.11f), Quaternion.Euler(((float)rng.NextDouble() - 0.5f) * 30f, (float)rng.NextDouble() * 90f, ((float)rng.NextDouble() - 0.5f) * 20f), Color.Lerp(b1, b2, (float)rng.NextDouble()) * 0.95f);
            }
            // 窯口上面的燻黑、煙道口的燻黑
            PetGlade.AddBox(v, c, tr, new Vector3(kx0 - 0.005f, FlueH + 0.12f, (FlueZ0 + FlueZ1) / 2f), new Vector3(0.01f, 0.24f, FlueZ1 - FlueZ0 + 0.1f), Quaternion.identity, soot);
            // 拱頂（只剩後半）：往內收的磚層
            for (int r = 0; r < 5; r++)
            {
                float y = 1.2f + r * 0.12f, inset = r * 0.2f;
                BrickWall(v, c, tr, rng, kx0 + inset, kx1 - inset, zf - 0.8f + r * 0.04f, zf, y, y + 0.12f, (u, yy) => rng.NextDouble() < 0.06, b1 * 0.95f, b2 * 0.95f);
            }
            // 煙囪：接到屋頂
            BrickWall(v, c, tr, rng, 1.15f, 1.65f, zf - 0.4f, zf, 1.8f, RoofY + 0.4f, null, b1 * 0.92f, b2 * 0.92f);
            // 塌掉的前半拱頂：牆頭上幾塊鬆掉的磚
            for (int i = 0; i < 7; i++)
            {
                bool west = i % 2 == 0;
                float z = kz0 + 0.2f + (float)rng.NextDouble() * 0.8f;
                PetGlade.AddBox(v, c, tr, new Vector3(west ? kx0 + 0.15f : kx1 - 0.15f, 1.26f, z), new Vector3(0.24f, 0.11f, 0.12f), Quaternion.Euler(((float)rng.NextDouble() - 0.5f) * 30f, (float)rng.NextDouble() * 90f, 0f), Color.Lerp(b1, b2, (float)rng.NextDouble()));
            }
            var kiln = PetGlade.MeshObject(root, "Kiln", v, c, tr, wallMat);
            PetMap.Occluders.AddRange(kiln.GetComponentsInChildren<Renderer>());

            // 窯裡：灰燼地、窯口的石檻（使用者 2026-12-11：裡面不要黑黑的東西）
            v = new List<Vector3>(); c = new List<Color>(); tr = new List<int>();
            var ash = new Color(0.34f, 0.32f, 0.3f); var ash2 = new Color(0.42f, 0.4f, 0.37f);
            PetGlade.AddBox(v, c, tr, new Vector3((kx0 + kx1) / 2f, 0.025f, (kz0 + w + zf) / 2f), new Vector3(kx1 - kx0 - 2f * w, 0.05f, zf - kz0 - w), Quaternion.identity, ash);
            for (int i = 0; i < 14; i++)
                PetGlade.AddBox(v, c, tr, new Vector3(kx0 + w + 0.1f + (float)rng.NextDouble() * (kx1 - kx0 - 2f * w - 0.2f), 0.05f, kz0 + w + 0.1f + (float)rng.NextDouble() * 1.1f), new Vector3(0.18f, 0.03f, 0.14f), Quaternion.Euler(0f, (float)rng.NextDouble() * 180f, 0f), ash2);
            // （窯口的鐵柵拿掉了：使用者 2026-12-11，窯口應該是空的拱門，柴從這裡丟進去）
            // 窯裡散落的東西（使用者 2026-12-11：太空了）——都很矮，不擋路；高一點的只靠牆角放
            {
                float ix0 = kx0 + w, ix1 = kx1 - w, iz0 = kz0 + w, iz1 = zf;
                var terr = new Color(0.72f, 0.45f, 0.3f); var glaze = new Color(0.36f, 0.5f, 0.52f); var slab = new Color(0.6f, 0.56f, 0.5f); var coal = new Color(0.12f, 0.1f, 0.09f);
                System.Func<float, float, float> Rn = (a, b) => a + (float)rng.NextDouble() * (b - a);
                // 從牆頂掉下來的碎磚：靠前牆、後牆內側
                for (int i = 0; i < 11; i++)
                {
                    bool front = i < 6;
                    var p = new Vector3(Rn(ix0 + 0.15f, ix1 - 0.15f), 0.08f, front ? iz0 + Rn(0.05f, 0.3f) : iz1 - Rn(0.05f, 0.35f));
                    if (front && p.x > MouthX0 - 0.15f && p.x < MouthX1 + 0.15f) p.x += 0.6f;   // 窯口後面要讓柴進來
                    PetGlade.AddBox(v, c, tr, p, new Vector3(0.22f, 0.07f, 0.11f), Quaternion.Euler(Rn(-20f, 20f), Rn(0f, 180f), Rn(-25f, 25f)), Color.Lerp(b1, b2, (float)rng.NextDouble()) * Rn(0.75f, 0.95f));
                    if (i % 4 == 1) PetGlade.AddBox(v, c, tr, p + new Vector3(Rn(-0.06f, 0.06f), 0.07f, Rn(-0.04f, 0.04f)), new Vector3(0.11f, 0.06f, 0.1f), Quaternion.Euler(Rn(-30f, 30f), Rn(0f, 180f), Rn(-30f, 30f)), Color.Lerp(b1, b2, (float)rng.NextDouble()) * 0.8f);
                }
                // 燒裂的陶片：散在地上（素坯色和一點青釉）
                for (int i = 0; i < 16; i++)
                {
                    var p = new Vector3(Rn(ix0 + 0.1f, ix1 - 0.1f), 0.06f, Rn(iz0 + 0.1f, iz1 - 0.1f));
                    if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(FirePos.x, FirePos.z)) < 0.35f) continue;
                    PetGlade.AddBox(v, c, tr, p, new Vector3(Rn(0.06f, 0.12f), 0.018f, Rn(0.05f, 0.09f)), Quaternion.Euler(Rn(-15f, 15f), Rn(0f, 180f), Rn(-15f, 15f)), i % 4 == 0 ? glaze : terr * Rn(0.8f, 1.05f));
                }
                // 火堆旁一圈燒剩的木炭（小顆）
                for (int i = 0; i < 9; i++)
                {
                    float a = Rn(0f, Mathf.PI * 2f), d = Rn(0.22f, 0.42f);
                    PetGlade.AddBox(v, c, tr, FirePos + new Vector3(Mathf.Cos(a) * d, 0.02f, Mathf.Sin(a) * d), new Vector3(Rn(0.05f, 0.09f), 0.035f, 0.04f), Quaternion.Euler(0f, Rn(0f, 180f), Rn(-10f, 10f)), coal);
                }
                // 後牆偏西：窯具——一疊棚板、幾根支柱，一塊斜靠在牆上（避開西牆的煙道口）
                var corner = new Vector3(ix0 + 0.55f, 0f, iz1 - 0.2f);
                for (int i = 0; i < 4; i++)
                    PetGlade.AddBox(v, c, tr, corner + new Vector3(Rn(-0.02f, 0.02f), 0.06f + i * 0.035f, Rn(-0.02f, 0.02f)), new Vector3(0.38f, 0.03f, 0.32f), Quaternion.Euler(0f, Rn(-8f, 8f), 0f), slab * Rn(0.85f, 1f));
                PetGlade.AddBox(v, c, tr, new Vector3(ix0 + 1.25f, 0.21f, iz1 - 0.06f), new Vector3(0.36f, 0.42f, 0.03f), Quaternion.Euler(14f, 0f, 0f), slab * 0.9f);
                for (int i = 0; i < 3; i++)
                    PetGlade.AddBox(v, c, tr, corner + new Vector3(0.38f + i * 0.09f, 0.11f, Rn(-0.1f, 0.1f)), new Vector3(0.06f, 0.18f, 0.06f), Quaternion.identity, slab * 0.8f);
                PetGlade.AddBox(v, c, tr, corner + new Vector3(0.5f, 0.06f, 0.12f), new Vector3(0.18f, 0.06f, 0.06f), Quaternion.Euler(0f, 30f, 90f), slab * 0.75f);   // 倒下的一根
                // 東南角：一個沒燒成的罐子倒在地上，口裂了一塊（開局位置在東北，別擋住）
                var jar = new Vector3(ix1 - 0.25f, 0.12f, iz0 + 0.25f);
                PetGlade.AddBox(v, c, tr, jar, new Vector3(0.22f, 0.2f, 0.3f), Quaternion.Euler(0f, 35f, 0f), terr * 0.85f);
                PetGlade.AddBox(v, c, tr, jar + new Vector3(-0.11f, 0f, -0.15f), new Vector3(0.15f, 0.14f, 0.06f), Quaternion.Euler(0f, 35f, 0f), terr * 0.7f);
                PetGlade.AddBox(v, c, tr, jar + new Vector3(-0.3f, -0.09f, -0.12f), new Vector3(0.1f, 0.02f, 0.08f), Quaternion.Euler(0f, 70f, 8f), terr * 0.8f);
            }            PetGlade.AddBox(v, c, tr, new Vector3((MouthX0 + MouthX1) / 2f, 0.04f, kz0 - 0.02f), new Vector3(MouthX1 - MouthX0 + 0.06f, 0.08f, 0.12f), Quaternion.identity, new Color(0.5f, 0.46f, 0.42f));   // 窯口的石檻
            PetGlade.MeshObject(root, "KilnInside", v, c, tr, mat);

            // 碰撞：牆都做高（不能從上面爬進去）；煙道只有小球過得去；窯口有鐵柵，誰都進不去。
            PetArt.Solid(root, "KilnWestA", new Vector3(kx0 + w / 2f, 1.5f, (kz0 + FlueZ0) / 2f), new Vector3(w, 3f, FlueZ0 - kz0));
            PetArt.Solid(root, "KilnWestB", new Vector3(kx0 + w / 2f, 1.5f, (FlueZ1 + zf) / 2f), new Vector3(w, 3f, zf - FlueZ1));
            PetArt.Solid(root, "KilnFlueTop", new Vector3(kx0 + w / 2f, (FlueH + 3f) / 2f, (FlueZ0 + FlueZ1) / 2f), new Vector3(w, 3f - FlueH, FlueZ1 - FlueZ0));
            R.FlueGate = PetArt.Solid(root, "FlueGate", new Vector3(kx0 + w / 2f, FlueH / 2f, (FlueZ0 + FlueZ1) / 2f), new Vector3(w, FlueH, FlueZ1 - FlueZ0)).GetComponent<Collider>();
            PetArt.Solid(root, "KilnEast", new Vector3(kx1 - w / 2f, 1.5f, (kz0 + zf) / 2f), new Vector3(w, 3f, zf - kz0));
            PetArt.Solid(root, "KilnFrontL", new Vector3((kx0 + w + MouthX0) / 2f, 1.5f, kz0 + w / 2f), new Vector3(MouthX0 - kx0 - w, 3f, w));
            PetArt.Solid(root, "KilnFrontR", new Vector3((MouthX1 + kx1 - w) / 2f, 1.5f, kz0 + w / 2f), new Vector3(kx1 - w - MouthX1, 3f, w));
            PetArt.Solid(root, "KilnMouth", new Vector3((MouthX0 + MouthX1) / 2f, 1.5f, kz0 + w / 2f), new Vector3(MouthX1 - MouthX0, 3f, w));

            // 窯口前的碎磚堆（大球半埋在裡面）：幾塊大磚一推就滾開，底下留一層碎屑。
            v = new List<Vector3>(); c = new List<Color>(); tr = new List<int>();
            for (int i = 0; i < 26; i++)
            {
                var p = BrickPos + new Vector3(((float)rng.NextDouble() - 0.5f) * 1.3f, 0.02f, ((float)rng.NextDouble() - 0.5f) * 0.7f);
                PetGlade.AddBox(v, c, tr, p, new Vector3(0.12f, 0.04f, 0.08f), Quaternion.Euler(0f, (float)rng.NextDouble() * 180f, 0f), Color.Lerp(b1, b2, (float)rng.NextDouble()) * 0.9f);
            }
            PetGlade.MeshObject(root, "BrickCrumbs", v, c, tr, mat);
            var bricks = new List<Transform>();
            var bmv = new List<Vector3>(); var bmc = new List<Color>(); var bmt = new List<int>();
            PetGlade.AddBox(bmv, bmc, bmt, Vector3.zero, new Vector3(0.3f, 0.14f, 0.16f), Quaternion.identity, b1);
            PetGlade.AddBox(bmv, bmc, bmt, new Vector3(0f, 0.071f, 0f), new Vector3(0.28f, 0.004f, 0.14f), Quaternion.identity, b1 * 1.08f);
            var brickMesh = new Mesh(); brickMesh.SetVertices(bmv); brickMesh.SetColors(bmc); brickMesh.SetTriangles(bmt, 0); brickMesh.RecalculateNormals();
            var heap = new[]
            {
                new Vector3(-0.42f, 0.07f, 0.1f), new Vector3(-0.15f, 0.07f, -0.18f), new Vector3(0.15f, 0.07f, 0.05f), new Vector3(0.42f, 0.07f, -0.1f),
                new Vector3(0.25f, 0.07f, 0.2f), new Vector3(-0.3f, 0.21f, -0.02f), new Vector3(0.05f, 0.21f, 0.08f), new Vector3(0.32f, 0.21f, 0.02f),
                new Vector3(-0.08f, 0.35f, 0.0f), new Vector3(0.18f, 0.35f, 0.06f), new Vector3(0.6f, 0.07f, 0.15f), new Vector3(-0.6f, 0.07f, -0.12f),
            };
            for (int i = 0; i < heap.Length; i++)
            {
                var go = new GameObject("Brick" + i);
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = brickMesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                go.transform.position = BrickPos + heap[i];
                go.transform.rotation = Quaternion.Euler(((float)rng.NextDouble() - 0.5f) * 25f, (float)rng.NextDouble() * 70f - 35f, ((float)rng.NextDouble() - 0.5f) * 25f);
                bricks.Add(go.transform);
            }
            R.Bricks = bricks.ToArray();
            R.BrickFrom = new Vector3[R.Bricks.Length];
            for (int i = 0; i < R.Bricks.Length; i++) R.BrickFrom[i] = R.Bricks[i].position;
            R.BrickCol = PetArt.Solid(root, "BrickPileCol", BrickPos + new Vector3(0f, 0.3f, 0.02f), new Vector3(1.35f, 0.6f, 0.5f)).GetComponent<Collider>();

            // 餘燼：灰燼深處一點紅光
            var emberMat = PetCozy.NewMaterial("Ember");
            if (emberMat != null) emberMat.SetFloat("_EmitBoost", 1.6f);
            var ev = new List<Vector3>(); var ec = new List<Color>(); var et = new List<int>();
            for (int i = 0; i < 7; i++)
                PetGlade.AddBox(ev, ec, et, new Vector3(((float)rng.NextDouble() - 0.5f) * 0.3f, 0.02f, ((float)rng.NextDouble() - 0.5f) * 0.2f), new Vector3(0.07f, 0.04f, 0.05f), Quaternion.Euler(0f, (float)rng.NextDouble() * 180f, 0f), new Color(1f, 0.32f + (float)rng.NextDouble() * 0.2f, 0.08f, 0f));
            R.Ember = PetGlade.MeshObject(root, "Ember", ev, ec, et, emberMat).transform;
            R.Ember.position = FirePos + Vector3.up * 0.03f;
            var el = new GameObject("EmberLight").AddComponent<Light>();
            el.transform.SetParent(R.Ember, false);
            el.transform.localPosition = new Vector3(0f, 0.25f, -0.1f);
            el.type = LightType.Point; el.color = new Color(1f, 0.45f, 0.2f); el.range = 1.6f; el.intensity = 0.5f; el.shadows = LightShadows.None;
            el.cullingMask = ~(1 << PetTrio.SelfLayer);   // 使用者 2026-12-11：餘燼不要把陶土球照成一顆橘球（看起來像已經有火）
            PetTrio.NoSelfLights.Add(el); PetTrio.PushNoSelf();
            R.EmberLight = el;

            // 火（柴推進去之後才出現；風箱踩一下旺一點）
            var fx = new GameObject("FireFx").transform;
            fx.SetParent(root, false);
            fx.position = FirePos;
            var flameMat = PetCozy.NewMaterial("Flame");
            if (flameMat != null) flameMat.SetFloat("_EmitBoost", 2.4f);
            R.Flames = new Transform[6];
            for (int i = 0; i < R.Flames.Length; i++)
            {
                var fl = FlameMesh(fx, i < 3 ? new Color(1f, 0.42f, 0.1f, 0f) : new Color(1f, 0.82f, 0.36f, 0f), flameMat);
                fl.position = FirePos;
                R.Flames[i] = fl;
            }
            // 窯裡的柴（推進去之後）
            var wv = new List<Vector3>(); var wc = new List<Color>(); var wt = new List<int>();
            for (int k = 0; k < 4; k++)
                PetGlade.AddBox(wv, wc, wt, new Vector3((k - 1.5f) * 0.12f, 0.06f + (k % 2) * 0.05f, 0f), new Vector3(0.1f, 0.1f, 0.55f), Quaternion.Euler(0f, (k - 1.5f) * 12f, 0f), k % 2 == 0 ? new Color(0.24f, 0.17f, 0.12f) : new Color(0.3f, 0.21f, 0.14f));
            var logs = PetGlade.MeshObject(fx, "KilnLogs", wv, wc, wt, mat);
            logs.transform.position = FirePos;
            var lg = new GameObject("FireLight").AddComponent<Light>();
            lg.transform.SetParent(fx, false);
            lg.transform.position = MouthPos + new Vector3(0f, 0.9f, -0.25f);
            lg.type = LightType.Point; lg.color = new Color(1f, 0.62f, 0.32f); lg.range = 10f; lg.intensity = 2.8f; lg.shadows = LightShadows.None;
            R.FireLight = lg;
            if (R.MoteMat != null)
            {
                var ps = Motes(fx, "Embers", R.MoteMat, FirePos + Vector3.up * 0.4f, 0.25f, 60);
                var m = ps.main;
                m.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 2.2f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.06f);
                m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.15f, 0.9f), new Color(1f, 0.85f, 0.4f, 0.8f));
                var em = ps.emission; em.rateOverTime = 14f;
                var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f); vel.y = new ParticleSystem.MinMaxCurve(0.5f, 1.0f); vel.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
                var noise = ps.noise; noise.enabled = true; noise.strength = 0.35f; noise.frequency = 0.8f;
                R.Embers = ps;
            }
            R.FireFx = fx;
            fx.gameObject.SetActive(false);

            // 風箱（窯的西南邊）：兩片木板夾著皮革，管子接到窯的西牆；前面地上一塊大踏板。
            v = new List<Vector3>(); c = new List<Color>(); tr = new List<int>();
            var wood1 = new Color(0.5f, 0.36f, 0.25f); var wood2 = new Color(0.62f, 0.46f, 0.32f); var dark = new Color(0.36f, 0.26f, 0.19f); var leather = new Color(0.45f, 0.3f, 0.22f);
            var bel = new Vector3(-0.5f, 0f, 1.95f);
            PetGlade.AddBox(v, c, tr, bel + new Vector3(0f, 0.12f, 0f), new Vector3(0.8f, 0.06f, 0.5f), Quaternion.identity, wood1);              // 底板
            PetGlade.AddBox(v, c, tr, bel + new Vector3(-0.3f, 0.05f, 0f), new Vector3(0.1f, 0.1f, 0.4f), Quaternion.identity, dark);
            PetGlade.AddBox(v, c, tr, bel + new Vector3(0.3f, 0.05f, 0f), new Vector3(0.1f, 0.1f, 0.4f), Quaternion.identity, dark);
            PetGlade.AddBox(v, c, tr, bel + new Vector3(0.36f, 0.2f, 0f), new Vector3(0.12f, 0.14f, 0.16f), Quaternion.identity, dark);         // 出風口
            PetGlade.AddBox(v, c, tr, new Vector3((bel.x + 0.42f + KX0) / 2f, 0.22f, bel.z), new Vector3(KX0 - bel.x - 0.42f, 0.08f, 0.08f), Quaternion.identity, new Color(0.3f, 0.28f, 0.27f));   // 鐵管
            PetGlade.AddBox(v, c, tr, new Vector3(-0.78f, 0.05f, 1.58f), new Vector3(0.06f, 0.06f, 0.36f), Quaternion.identity, dark);         // 踏板的支點
            PetGlade.MeshObject(root, "Bellows", v, c, tr, mat);
            // 上板＋皮革（踩一下就壓下去）
            var topV = new List<Vector3>(); var topC = new List<Color>(); var topT = new List<int>();
            PetGlade.AddBox(topV, topC, topT, new Vector3(-0.4f, 0.0f, 0f), new Vector3(0.8f, 0.05f, 0.5f), Quaternion.identity, wood2);
            PetGlade.AddBox(topV, topC, topT, new Vector3(-0.42f, -0.08f, 0f), new Vector3(0.7f, 0.14f, 0.44f), Quaternion.identity, leather);
            PetGlade.AddBox(topV, topC, topT, new Vector3(-0.85f, 0.02f, 0f), new Vector3(0.14f, 0.04f, 0.1f), Quaternion.identity, dark);   // 把手
            var top = PetGlade.MeshObject(root, "BellowsTop", topV, topC, topT, mat).transform;
            top.position = bel + new Vector3(0.4f, 0.32f, 0f);
            top.rotation = Quaternion.Euler(0f, 0f, -14f);
            R.BellowsTop = top;
            var pv = new List<Vector3>(); var pc = new List<Color>(); var pt = new List<int>();
            PetGlade.AddBox(pv, pc, pt, Vector3.zero, new Vector3(0.78f, 0.07f, 0.62f), Quaternion.identity, wood2);
            for (int k = 0; k < 4; k++) PetGlade.AddBox(pv, pc, pt, new Vector3(-0.3f + k * 0.2f, 0.037f, 0f), new Vector3(0.02f, 0.005f, 0.6f), Quaternion.identity, dark);
            PetGlade.AddBox(pv, pc, pt, new Vector3(0.15f, 0.03f, 0.38f), new Vector3(0.06f, 0.05f, 0.4f), Quaternion.Euler(-35f, 0f, 0f), dark);   // 連到風箱的桿子
            var pedal = PetGlade.MeshObject(root, "Pedal", pv, pc, pt, mat).transform;
            pedal.position = PedalPos + Vector3.up * 0.1f;
            R.Pedal = pedal;
            PetArt.Solid(root, "BellowsCol", bel + new Vector3(0f, 0.3f, 0f), new Vector3(0.9f, 0.6f, 0.55f));
            PetArt.Solid(root, "BellowsPipeCol", new Vector3((bel.x + 0.42f + KX0) / 2f, 0.3f, bel.z), new Vector3(KX0 - bel.x - 0.42f, 0.6f, 0.15f));
            PetArt.Solid(root, "PedalCol", PedalPos + new Vector3(0f, 0.05f, 0f), new Vector3(0.78f, 0.1f, 0.62f));
        }

        /// <summary>推得動的箱子：根在箱子中心，碰撞是一個方塊。</summary>
        private static Pushable MakePushable(Transform root, string name, Vector3 floorPos, Vector3 size, List<Vector3> v, List<Color> c, List<int> t, Material mat)
        {
            var go = PetGlade.MeshObject(root, name, v, c, t, mat);
            go.transform.position = floorPos + Vector3.up * size.y / 2f;
            var col = go.AddComponent<BoxCollider>();
            col.size = size; col.center = Vector3.zero;
            return new Pushable { Name = name, T = go.transform, Col = col, Size = size };
        }

        // ───────── 工坊和住家的東西 ─────────
        private static void BuildProps(Transform root, Material mat, System.Random rng, Refs R)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            var wood1 = new Color(0.5f, 0.36f, 0.25f); var wood2 = new Color(0.62f, 0.46f, 0.32f); var dark = new Color(0.36f, 0.26f, 0.19f);
            var cloth1 = new Color(0.62f, 0.42f, 0.3f); var cloth2 = new Color(0.78f, 0.7f, 0.56f); var rugRed = new Color(0.6f, 0.3f, 0.22f); var rugGold = new Color(0.78f, 0.6f, 0.32f);
            var clay = new Color(0.66f, 0.42f, 0.3f); var greenware = new Color(0.78f, 0.7f, 0.6f); var plaster = new Color(0.74f, 0.72f, 0.67f);

            // ── 平台：放成品的地方（使用者 2026-12-11：工坊不要床）。靠北牆一座成品架，前面幾個塞稻草的包裝木箱 ──
            // 使用者 2026-12-23：房間放大後家具顯得小、空 → 跟玩法無關的家具一起放大（木箱、晾坯架、風箱、活板門要配球的高度，不動）
            int from = 0, kids = root.childCount;
            var shelf = new Vector3(-5.0f, PlatH, 4.3f);
            var pot1 = new Color(0.72f, 0.5f, 0.36f); var pot2 = new Color(0.62f, 0.6f, 0.56f); var straw = new Color(0.78f, 0.68f, 0.42f);
            foreach (float dx in new[] { -0.85f, 0f, 0.85f })
                PetGlade.AddBox(v, c, tr, shelf + new Vector3(dx, 0.75f, 0f), new Vector3(0.06f, 1.5f, 0.4f), Quaternion.identity, dark);
            for (int s = 0; s < 3; s++)
            {
                float y = 0.12f + s * 0.5f;
                PetGlade.AddBox(v, c, tr, shelf + new Vector3(0f, y, 0f), new Vector3(1.8f, 0.04f, 0.42f), Quaternion.identity, wood2);
                for (int k = 0; k < 5; k++)   // 燒好的碗、罐子、瓶子（顏色都褪成灰灰的）
                {
                    float x = -0.7f + k * 0.35f + (s % 2) * 0.08f, hgt = 0.12f + ((k + s) % 3) * 0.06f;
                    var col = ((k + s) % 2 == 0 ? pot1 : pot2) * (0.9f + 0.05f * (k % 3));
                    AddPot(v, c, tr, shelf + new Vector3(x, y + 0.02f, 0f), 0.08f, hgt, col, k + s);
                    if ((k + s) % 3 == 0) AddCyl(v, c, tr, shelf + new Vector3(x, y + 0.02f + hgt, 0f), 0.05f, 0.05f, col * 0.9f, 10, 0.035f);
                }
            }
            PetArt.Solid(root, "GoodsShelfCol", shelf + Vector3.up * 0.75f, new Vector3(1.85f, 1.5f, 0.45f));
            Grow(root, v, 0, kids, shelf, 1.2f); from = v.Count; kids = root.childCount;
            foreach (var (o, yaw) in new[] { (new Vector3(-5.7f, PlatH, 3.3f), 8f), (new Vector3(-3.7f, PlatH, 3.2f), -12f) })
            {
                PetGlade.AddBox(v, c, tr, o + Vector3.up * 0.2f, new Vector3(0.5f, 0.4f, 0.42f), Quaternion.Euler(0f, yaw, 0f), wood1);
                PetGlade.AddBox(v, c, tr, o + Vector3.up * 0.41f, new Vector3(0.44f, 0.04f, 0.36f), Quaternion.Euler(0f, yaw + 20f, 0f), straw);
                PetGlade.AddBox(v, c, tr, o + new Vector3(0.05f, 0.47f, 0f), new Vector3(0.14f, 0.12f, 0.14f), Quaternion.Euler(0f, yaw, 0f), pot1);   // 包到一半的罐子
                PetArt.Solid(root, "PackCrateCol", o + Vector3.up * 0.2f, new Vector3(0.5f, 0.4f, 0.42f), yaw);
            }            var stool = new Vector3(-3.6f, PlatH, 4.2f);
            PetGlade.AddBox(v, c, tr, stool + Vector3.up * 0.42f, new Vector3(0.4f, 0.06f, 0.4f), Quaternion.Euler(0f, 12f, 0f), wood2);
            foreach (var o in new[] { new Vector3(-0.14f, 0f, -0.14f), new Vector3(0.14f, 0f, -0.14f), new Vector3(-0.14f, 0f, 0.14f), new Vector3(0.14f, 0f, 0.14f) })
                PetGlade.AddBox(v, c, tr, stool + Quaternion.Euler(0f, 12f, 0f) * o + Vector3.up * 0.2f, new Vector3(0.05f, 0.4f, 0.05f), Quaternion.Euler(0f, 12f, 0f), dark);
            PetGlade.AddBox(v, c, tr, stool + new Vector3(0.05f, 0.5f, 0.0f), new Vector3(0.06f, 0.1f, 0.06f), Quaternion.identity, new Color(0.9f, 0.86f, 0.74f));
            PetGlade.AddBox(v, c, tr, stool + new Vector3(0.05f, 0.455f, 0.0f), new Vector3(0.12f, 0.02f, 0.12f), Quaternion.identity, new Color(0.5f, 0.46f, 0.4f));
            PetArt.SolidCylinder(root, "StoolCol", stool, 0.25f, 1f);
            for (int s = 0; s < 3; s++)
                PetGlade.AddBox(v, c, tr, new Vector3(-4.75f, PlatH + 0.01f, 3.35f + (s - 1) * 0.001f), new Vector3(1.3f - s * 0.25f, 0.012f + s * 0.002f, 0.6f - s * 0.18f), Quaternion.identity, s == 1 ? rugGold : rugRed);

            Grow(root, v, from, kids, new Vector3(-4.7f, PlatH, 3.6f), 1.15f); from = v.Count; kids = root.childCount;
            // ── 餐桌：兩個杯子（一個倒扣）、水壺；布包著的麵包；一張椅子倒了 ──
            var table = TablePos;
            PetGlade.AddBox(v, c, tr, table + new Vector3(0f, 0.72f, 0f), new Vector3(1.15f, 0.08f, 0.7f), Quaternion.Euler(0f, -4f, 0f), wood2);
            foreach (var o in new[] { new Vector3(-0.48f, 0f, -0.27f), new Vector3(0.48f, 0f, -0.27f), new Vector3(-0.48f, 0f, 0.27f), new Vector3(0.48f, 0f, 0.27f) })
                PetGlade.AddBox(v, c, tr, table + Quaternion.Euler(0f, -4f, 0f) * o + Vector3.up * 0.34f, new Vector3(0.08f, 0.68f, 0.08f), Quaternion.Euler(0f, -4f, 0f), dark);
            // 桌上（使用者 2026-12-11：東西不要多）：麵包放在盤子上、一個杯子
            float ty = 0.76f;
            var cup = new Color(0.86f, 0.82f, 0.74f);
            AddCyl(v, c, tr, table + new Vector3(-0.25f, ty, 0.12f), 0.2f, 0.018f, new Color(0.66f, 0.46f, 0.32f), 14);   // 盤子（陶盤）
            AddCyl(v, c, tr, table + new Vector3(-0.25f, ty + 0.018f, 0.12f), 0.17f, 0.006f, new Color(0.58f, 0.4f, 0.28f), 14);
            AddCyl(v, c, tr, table + new Vector3(0.22f, ty, -0.05f), 0.04f, 0.075f, cup, 10, 0.034f);
            AddCyl(v, c, tr, table + new Vector3(0.22f, ty + 0.07f, -0.05f), 0.03f, 0.006f, new Color(0.35f, 0.24f, 0.14f), 10);   // 杯裡的茶
            PetArt.Solid(root, "TableCol", table + Vector3.up * 0.4f, new Vector3(1.15f, 0.8f, 0.7f), -4f);
            var chairA = table + new Vector3(0.85f, 0f, 0.05f);
            PetGlade.AddBox(v, c, tr, chairA + Vector3.up * 0.42f, new Vector3(0.42f, 0.05f, 0.42f), Quaternion.Euler(0f, 80f, 0f), wood1);
            PetGlade.AddBox(v, c, tr, chairA + new Vector3(0.2f, 0.7f, 0f), new Vector3(0.05f, 0.55f, 0.42f), Quaternion.Euler(0f, 0f, -6f), wood1);
            foreach (var o in new[] { new Vector3(-0.17f, 0f, -0.17f), new Vector3(0.17f, 0f, -0.17f), new Vector3(-0.17f, 0f, 0.17f), new Vector3(0.17f, 0f, 0.17f) })
                PetGlade.AddBox(v, c, tr, chairA + o + Vector3.up * 0.2f, new Vector3(0.05f, 0.4f, 0.05f), Quaternion.identity, dark);
            PetArt.SolidCylinder(root, "ChairCol", chairA, 0.28f, 1f);
            var chairB = table + new Vector3(-0.95f, 0f, 0.35f);
            PetGlade.AddBox(v, c, tr, chairB + new Vector3(0f, 0.22f, 0f), new Vector3(0.42f, 0.05f, 0.42f), Quaternion.Euler(0f, -25f, 82f), wood1);
            PetGlade.AddBox(v, c, tr, chairB + new Vector3(0.05f, 0.05f, -0.3f), new Vector3(0.42f, 0.05f, 0.5f), Quaternion.Euler(0f, -25f, 0f), wood1);

            Grow(root, v, from, kids, table, DecorScale); from = v.Count; kids = root.childCount;
            // ── 轆轤（拉坯的轉盤）：上面一團乾裂的陶土；旁邊矮凳 ──
            var wheel = WheelPos;
            PetGlade.AddBox(v, c, tr, wheel + new Vector3(0f, 0.17f, 0f), new Vector3(0.5f, 0.34f, 0.5f), Quaternion.Euler(0f, 45f, 0f), wood1);
            for (int k = 0; k < 4; k++)
                PetGlade.AddBox(v, c, tr, wheel + new Vector3(0f, 0.42f, 0f), new Vector3(0.62f, 0.05f, 0.26f), Quaternion.Euler(0f, k * 45f, 0f), plaster * 0.9f);
            // 拉到一半的陶土（使用者 2026-12-11：方塊看起來像書 → 改成圓圓一團、往一邊歪、口沒拉開，乾裂了）
            PetClay.Blob(root, "WheelClay", wheel + new Vector3(0f, 0.53f, 0f), new Vector3(0.24f, 0.2f, 0.24f), clay * 0.95f, mat, Quaternion.Euler(6f, 0f, -8f));
            PetClay.Blob(root, "WheelClayTop", wheel + new Vector3(0.02f, 0.63f, 0f), new Vector3(0.15f, 0.08f, 0.15f), clay * 0.9f, mat, Quaternion.Euler(-6f, 0f, 10f));
            PetClay.Blob(root, "WheelClayHollow", wheel + new Vector3(0.02f, 0.665f, 0f), new Vector3(0.07f, 0.02f, 0.07f), clay * 0.55f, mat);   // 頂上壓下去一半的凹口
            PetGlade.AddBox(v, c, tr, wheel + new Vector3(0.03f, 0.53f, 0.115f), new Vector3(0.012f, 0.12f, 0.012f), Quaternion.Euler(0f, 0f, 8f), clay * 0.55f);   // 裂縫
            var seat = wheel + new Vector3(-0.55f, 0f, -0.1f);
            PetGlade.AddBox(v, c, tr, seat + new Vector3(0f, 0.3f, 0f), new Vector3(0.36f, 0.05f, 0.3f), Quaternion.identity, wood2);
            PetGlade.AddBox(v, c, tr, seat + new Vector3(0f, 0.14f, 0f), new Vector3(0.3f, 0.28f, 0.24f), Quaternion.identity, dark);
            PetArt.SolidCylinder(root, "WheelCol", wheel, 0.4f, 0.65f);
            PetArt.Solid(root, "WheelSeatCol", seat + Vector3.up * 0.17f, new Vector3(0.36f, 0.34f, 0.3f));

            Grow(root, v, from, kids, wheel, DecorScale); from = v.Count; kids = root.childCount;
            // ── 書桌（使用者 2026-12-11：原本的揉土台換成書桌，往窯那側挪，離麵包桌遠一點，拿完麵包時提示不會貼臉）：上面幾疊書錯落堆著 ──
            {
                var desk = DeskPos;
                var dq = Quaternion.Euler(0f, 6f, 0f);
                PetGlade.AddBox(v, c, tr, desk + new Vector3(0f, 0.74f, 0f), new Vector3(1.1f, 0.08f, 0.6f), dq, wood2);
                foreach (var o in new[] { new Vector3(-0.48f, 0f, -0.24f), new Vector3(0.48f, 0f, -0.24f), new Vector3(-0.48f, 0f, 0.24f), new Vector3(0.48f, 0f, 0.24f) })
                    PetGlade.AddBox(v, c, tr, desk + dq * o + Vector3.up * 0.35f, new Vector3(0.08f, 0.7f, 0.08f), dq, dark);
                PetGlade.AddBox(v, c, tr, desk + new Vector3(0f, 0.2f, 0f), new Vector3(1.0f, 0.04f, 0.5f), dq, wood1);   // 下層板
                var bookC = new[] { new Color(0.45f, 0.22f, 0.18f), new Color(0.22f, 0.32f, 0.42f), new Color(0.32f, 0.4f, 0.26f), new Color(0.52f, 0.42f, 0.24f), new Color(0.36f, 0.24f, 0.36f) };
                var page = new Color(0.9f, 0.86f, 0.76f);
                void Book(Vector3 p, float w, float d, float th, float yaw, int ci, float tilt = 0f)
                {
                    var q = dq * Quaternion.Euler(0f, yaw, tilt);
                    PetGlade.AddBox(v, c, tr, p, new Vector3(w, th, d), q, bookC[ci % bookC.Length]);
                    PetGlade.AddBox(v, c, tr, p + q * new Vector3(0.006f, 0f, 0f), new Vector3(w - 0.012f, th * 0.75f, d + 0.002f), q, page);
                }
                float top = 0.78f;
                // 左邊一疊高的（五本，越上面越歪）
                float y = top;
                for (int k = 0; k < 5; k++) { float th = 0.035f + (k % 2) * 0.01f; Book(desk + dq * new Vector3(-0.32f + k * 0.012f, 0f, -0.05f) + Vector3.up * (y + th / 2f), 0.26f - k * 0.015f, 0.18f, th, -8f + k * 9f, k); y += th; }
                // 中間兩本，一本攤開
                Book(desk + dq * new Vector3(0.02f, 0f, 0.1f) + Vector3.up * (top + 0.02f), 0.24f, 0.17f, 0.04f, 20f, 3);
                {   // 攤開的書：兩片書頁微微翹起
                    var ob = desk + dq * new Vector3(0.08f, 0f, -0.14f) + Vector3.up * (top + 0.012f);
                    var oq = dq * Quaternion.Euler(0f, -15f, 0f);
                    PetGlade.AddBox(v, c, tr, ob, new Vector3(0.34f, 0.012f, 0.22f), oq, bookC[1] * 0.9f);
                    PetGlade.AddBox(v, c, tr, ob + oq * new Vector3(-0.08f, 0.012f, 0f), new Vector3(0.155f, 0.012f, 0.2f), oq * Quaternion.Euler(0f, 0f, -5f), page);
                    PetGlade.AddBox(v, c, tr, ob + oq * new Vector3(0.08f, 0.012f, 0f), new Vector3(0.155f, 0.012f, 0.2f), oq * Quaternion.Euler(0f, 0f, 5f), page * 0.97f);
                }
                // 右邊一疊矮的，最上面一本斜靠著
                y = top;
                for (int k = 0; k < 3; k++) { Book(desk + dq * new Vector3(0.36f, 0f, 0.02f) + Vector3.up * (y + 0.02f), 0.22f, 0.16f, 0.04f, 30f - k * 14f, k + 2); y += 0.04f; }
                Book(desk + dq * new Vector3(0.44f, 0f, 0.12f) + Vector3.up * (y + 0.07f), 0.2f, 0.15f, 0.035f, 5f, 4, 62f);
                // 下層板上也塞了幾本
                for (int k = 0; k < 4; k++) Book(desk + dq * new Vector3(-0.3f + k * 0.2f, 0f, 0.02f) + Vector3.up * 0.24f, 0.2f, 0.15f, 0.04f, k * 23f, k + 1);
                PetArt.Solid(root, "DeskCol", desk + Vector3.up * 0.4f, new Vector3(1.1f, 0.8f, 0.6f), 6f);
            }
            Grow(root, v, from, kids, DeskPos, DecorScale); from = v.Count; kids = root.childCount;
            // 陶土堆
            var pile = new Vector3(-2.3f, 0f, -1.75f);
            for (int k = 0; k < 6; k++)
                PetGlade.AddBox(v, c, tr, pile + new Vector3(((float)rng.NextDouble() - 0.5f) * 0.35f, 0.07f + (k / 3) * 0.1f, ((float)rng.NextDouble() - 0.5f) * 0.3f), new Vector3(0.24f, 0.13f, 0.2f), Quaternion.Euler(0f, (float)rng.NextDouble() * 90f, ((float)rng.NextDouble() - 0.5f) * 15f), clay * (0.85f + (float)rng.NextDouble() * 0.15f));
            PetArt.SolidCylinder(root, "ClayPileCol", pile, 0.28f, 0.28f);

            Grow(root, v, from, kids, pile, 1.5f);
            // ── 晾坯架（東牆邊，很高）：兩層木板，排著還沒燒過的陶坯；中間那顆卡在最上層 ──
            float rx = MidShelf.x, rz0 = -2.65f, rz1 = -0.85f;
            foreach (float z in new[] { rz0, (rz0 + rz1) / 2f, rz1 })
                foreach (float dx in new[] { -0.2f, 0.2f })
                    PetGlade.AddBox(v, c, tr, new Vector3(rx + dx, 0.6f, z), new Vector3(0.06f, 1.2f, 0.06f), Quaternion.identity, dark);
            foreach (float y in new[] { 0.36f, MidShelf.y - 0.02f, 1.14f })
                PetGlade.AddBox(v, c, tr, new Vector3(rx, y, (rz0 + rz1) / 2f), new Vector3(0.46f, 0.04f, rz1 - rz0 + 0.08f), Quaternion.identity, wood2);
            for (int k = 0; k < 7; k++)
            {
                float z = rz0 + 0.15f + k * 0.24f;
                if (Mathf.Abs(z - MidShelf.z) < 0.22f) continue;   // 最上層空出中球的位置
                float s = 0.12f + (k % 3) * 0.025f;
                AddPot(v, c, tr, new Vector3(rx, MidShelf.y, z), s * 0.52f, s, greenware * (0.95f + (k % 2) * 0.05f), k);
                AddPot(v, c, tr, new Vector3(rx + 0.02f, 0.38f, z + 0.05f), s * 0.48f, s * 0.95f, greenware * 0.92f, k + 1);
            }
            for (int k = 0; k < 4; k++)   // 最上面一層：圓圓的陶坯（形狀跟主角很像）
                PetClay.Blob(root, "RackBall", new Vector3(rx, 1.225f, rz0 + 0.3f + k * 0.4f), new Vector3(0.15f, 0.14f, 0.15f), greenware, mat);
            PetArt.Solid(root, "RackCol", new Vector3(rx, 0.6f, (rz0 + rz1) / 2f), new Vector3(0.46f, 1.2f, rz1 - rz0 + 0.1f));

            from = v.Count; kids = root.childCount;
            // ── 東北角：柴堆、水缸、牆上的外套；釉缸（西南角）；工具牆（北牆）──
            for (int r = 0; r < 4; r++)
                for (int k = 0; k < 5 - r; k++)
                    PetGlade.AddBox(v, c, tr, new Vector3(3.62f + k * 0.13f + r * 0.065f, 0.07f + r * 0.12f, 4.3f), new Vector3(0.12f, 0.12f, 0.45f), Quaternion.Euler(0f, 0f, k * 25f), (k + r) % 2 == 0 ? wood1 : wood2);
            PetArt.Solid(root, "WoodpileCol", new Vector3(3.9f, 0.3f, 4.3f), new Vector3(0.75f, 0.6f, 0.5f));
            var vat = new Vector3(3.9f, 0f, 3.2f);
            PetGlade.AddBox(v, c, tr, vat + Vector3.up * 0.33f, new Vector3(0.62f, 0.66f, 0.62f), Quaternion.Euler(0f, 20f, 0f), new Color(0.5f, 0.38f, 0.3f));
            PetGlade.AddBox(v, c, tr, vat + Vector3.up * 0.33f, new Vector3(0.66f, 0.56f, 0.5f), Quaternion.Euler(0f, 65f, 0f), new Color(0.48f, 0.36f, 0.28f));
            PetGlade.AddBox(v, c, tr, vat + Vector3.up * 0.67f, new Vector3(0.5f, 0.04f, 0.5f), Quaternion.Euler(0f, 20f, 0f), new Color(0.32f, 0.42f, 0.5f));   // 水面
            PetArt.SolidCylinder(root, "VatCol", vat, 0.36f, 0.75f);
            Grow(root, v, from, kids, new Vector3(4.15f, 0f, 3.9f), DecorScale);
            var coatP = new Vector3(3.8f, 0f, Z1 - WallT / 2f - 0.08f);   // 窯擴大了，外套挪到柴堆上方
            PetGlade.AddBox(v, c, tr, coatP + new Vector3(0f, 1.85f, 0.04f), new Vector3(0.7f, 0.05f, 0.05f), Quaternion.identity, dark);
            PetGlade.AddBox(v, c, tr, coatP + new Vector3(-0.12f, 1.35f, 0f), new Vector3(0.5f, 0.9f, 0.12f), Quaternion.Euler(0f, 0f, 3f), new Color(0.46f, 0.42f, 0.36f));
            for (int k = 0; k < 5; k++)   // 沾到的陶土
                PetGlade.AddBox(v, c, tr, coatP + new Vector3(-0.3f + (float)rng.NextDouble() * 0.36f, 1.0f + (float)rng.NextDouble() * 0.6f, -0.065f), new Vector3(0.06f, 0.05f, 0.01f), Quaternion.Euler(0f, 0f, (float)rng.NextDouble() * 90f), clay * 1.1f);
            PetGlade.AddBox(v, c, tr, coatP + new Vector3(0.25f, 1.72f, -0.05f), new Vector3(0.34f, 0.04f, 0.3f), Quaternion.Euler(8f, 0f, 0f), new Color(0.48f, 0.38f, 0.26f));
            PetGlade.AddBox(v, c, tr, coatP + new Vector3(0.25f, 1.8f, -0.03f), new Vector3(0.2f, 0.14f, 0.2f), Quaternion.Euler(8f, 0f, 0f), new Color(0.48f, 0.38f, 0.26f));
            var glaze = new Color(0.56f, 0.54f, 0.51f);
            from = v.Count; kids = root.childCount;
            for (int k = 0; k < 4; k++)
            {
                var p = new Vector3(-5.95f + (k % 2) * 0.12f, 0f, -2.85f + k * 0.5f);
                float s = 0.36f + (k % 3) * 0.05f;
                AddPot(v, c, tr, p, s * 0.42f, s, glaze * (0.92f + k * 0.03f), 0, 16);   // 乾掉的灰粉
                PetArt.SolidCylinder(root, "GlazeCol", p, s * 0.45f, s + 0.1f);
            }
            Grow(root, v, from, kids, new Vector3(-6.1f, 0f, -2.1f), DecorScale);
            var tw = new Vector3(-1.1f, 0f, Z1 - WallT / 2f - 0.03f);
            PetGlade.AddBox(v, c, tr, tw + new Vector3(0f, 1.45f, 0f), new Vector3(0.85f, 0.7f, 0.04f), Quaternion.identity, wood1);
            PetGlade.AddBox(v, c, tr, tw + new Vector3(-0.28f, 1.45f, -0.03f), new Vector3(0.05f, 0.4f, 0.02f), Quaternion.Euler(0f, 0f, 4f), wood2);                         // 木拍子
            PetGlade.AddBox(v, c, tr, tw + new Vector3(-0.28f, 1.24f, -0.03f), new Vector3(0.12f, 0.14f, 0.02f), Quaternion.Euler(0f, 0f, 4f), wood2);
            PetGlade.AddBox(v, c, tr, tw + new Vector3(-0.05f, 1.5f, -0.03f), new Vector3(0.16f, 0.1f, 0.01f), Quaternion.identity, new Color(0.55f, 0.55f, 0.55f));           // 刮刀
            PetGlade.AddBox(v, c, tr, tw + new Vector3(0.15f, 1.55f, -0.03f), new Vector3(0.01f, 0.32f, 0.01f), Quaternion.identity, new Color(0.35f, 0.35f, 0.35f));           // 線鋸
            PetGlade.AddBox(v, c, tr, tw + new Vector3(0.15f, 1.72f, -0.03f), new Vector3(0.06f, 0.03f, 0.03f), Quaternion.identity, dark);
            PetGlade.AddBox(v, c, tr, tw + new Vector3(0.15f, 1.38f, -0.03f), new Vector3(0.06f, 0.03f, 0.03f), Quaternion.identity, dark);
            PetGlade.AddBox(v, c, tr, tw + new Vector3(0.32f, 1.42f, -0.03f), new Vector3(0.04f, 0.26f, 0.02f), Quaternion.Euler(0f, 0f, -8f), wood2);                          // 修坯刀
            // 掃把（西牆邊）、碎陶片
            PetGlade.AddBox(v, c, tr, new Vector3(-5.98f, 0.7f, 0.95f), new Vector3(0.04f, 1.3f, 0.04f), Quaternion.Euler(10f, 0f, 0f), wood2);
            PetGlade.AddBox(v, c, tr, new Vector3(-5.98f, 0.12f, 0.83f), new Vector3(0.24f, 0.24f, 0.08f), Quaternion.Euler(10f, 90f, 0f), new Color(0.72f, 0.62f, 0.36f));
            for (int i = 0; i < 16; i++)
            {
                var p = new Vector3(-3.0f + (float)rng.NextDouble() * 6.6f, 0.025f, -4.6f + (float)rng.NextDouble() * 4.0f);
                if (PetPhys.FlatDist(p, TrapPos) < 0.6f) continue;
                PetGlade.AddBox(v, c, tr, p, new Vector3(0.1f, 0.03f, 0.07f), Quaternion.Euler(((float)rng.NextDouble() - 0.5f) * 30f, (float)rng.NextDouble() * 180f, 0f), i % 3 == 0 ? greenware * 0.9f : clay * 0.95f);
            }
            // 地上那根斷樑
            PetGlade.AddBox(v, c, tr, new Vector3(-4.6f, 0.09f, 0.95f), new Vector3(0.18f, 0.16f, 2.0f), Quaternion.Euler(0f, 74f, 0f), wood1);
            PetGlade.MeshObject(root, "RuinProps", v, c, tr, mat);

            // ── 活板門（地窖）──
            var hv = new List<Vector3>(); var hc = new List<Color>(); var ht = new List<int>();
            PetGlade.AddBox(hv, hc, ht, new Vector3(0f, 0f, 0.38f), new Vector3(0.76f, 0.05f, 0.76f), Quaternion.identity, wood1);
            for (int k = 0; k < 4; k++) PetGlade.AddBox(hv, hc, ht, new Vector3(-0.285f + k * 0.19f, 0.027f, 0.38f), new Vector3(0.01f, 0.003f, 0.74f), Quaternion.identity, dark);
            PetGlade.AddBox(hv, hc, ht, new Vector3(0f, 0.03f, 0.18f), new Vector3(0.6f, 0.012f, 0.06f), Quaternion.identity, new Color(0.3f, 0.28f, 0.26f));
            PetGlade.AddBox(hv, hc, ht, new Vector3(0f, 0.035f, 0.66f), new Vector3(0.1f, 0.03f, 0.05f), Quaternion.identity, new Color(0.3f, 0.28f, 0.26f));   // 拉環
            R.Hatch = PetGlade.MeshObject(root, "Hatch", hv, hc, ht, mat).transform;
            R.Hatch.position = TrapPos + new Vector3(0f, 0.04f, -0.38f);   // 樞紐在南邊
            var holeV = new List<Vector3>(); var holeC = new List<Color>(); var holeT = new List<int>();
            PetGlade.AddBox(holeV, holeC, holeT, Vector3.zero, new Vector3(0.72f, 0.01f, 0.72f), Quaternion.identity, new Color(0.02f, 0.02f, 0.02f));
            PetGlade.AddBox(holeV, holeC, holeT, new Vector3(0f, 0.012f, 0.2f), new Vector3(0.4f, 0.01f, 0.06f), Quaternion.identity, new Color(0.25f, 0.18f, 0.12f));   // 梯子頂
            R.HatchHole = PetGlade.MeshObject(root, "HatchHole", holeV, holeC, holeT, mat).transform;
            R.HatchHole.position = TrapPos + Vector3.up * 0.025f;
            R.HatchHole.gameObject.SetActive(false);

            // ── 推得動的：空木箱、一綑柴 ──
            var cv = new List<Vector3>(); var cc = new List<Color>(); var ct = new List<int>();
            float cs = CrateSize;
            PetGlade.AddBox(cv, cc, ct, Vector3.zero, Vector3.one * cs, Quaternion.identity, new Color(0.6f, 0.45f, 0.31f));
            foreach (float y in new[] { -0.3f, 0.3f })
                PetGlade.AddBox(cv, cc, ct, new Vector3(0f, y * cs, 0f), new Vector3(cs * 1.03f, cs * 0.14f, cs * 1.03f), Quaternion.identity, new Color(0.42f, 0.31f, 0.22f));
            PetGlade.AddBox(cv, cc, ct, Vector3.zero, new Vector3(cs * 1.02f, cs * 0.1f, cs * 0.1f), Quaternion.Euler(0f, 0f, 45f), new Color(0.42f, 0.31f, 0.22f));
            R.Crate = MakePushable(root, "Crate", CrateStart, Vector3.one * cs, cv, cc, ct, mat);
            R.Pushables.Add(R.Crate);
            var bv = new List<Vector3>(); var bc = new List<Color>(); var bt = new List<int>();
            var bs = BundleSize;
            for (int k = 0; k < 7; k++)
            {
                float a = k * 0.9f;
                var o = new Vector3(0f, Mathf.Sin(a) * 0.07f, Mathf.Cos(a) * 0.08f) * (k == 0 ? 0f : 1f);
                PetGlade.AddBox(bv, bc, bt, o, new Vector3(bs.x * (0.92f + (k % 3) * 0.04f), 0.1f, 0.1f), Quaternion.Euler(k * 13f, 0f, 0f), k % 2 == 0 ? wood1 : wood2);
            }
            foreach (float x in new[] { -0.18f, 0.18f }) PetGlade.AddBox(bv, bc, bt, new Vector3(x, 0f, 0f), new Vector3(0.03f, bs.y * 1.02f, bs.z * 1.02f), Quaternion.identity, new Color(0.7f, 0.6f, 0.4f));   // 麻繩
            R.Bundle = MakePushable(root, "FirewoodBundle", BundleStart, bs, bv, bc, bt, mat);
            R.Pushables.Add(R.Bundle);

            // ── 麵包 ──
            // 圓圓一條（使用者 2026-12-11：方塊看起來像盒子／書）：麵包體＋烤得比較深的頂＋三道割紋
            R.Bread = new GameObject("Bread").transform; R.Bread.SetParent(root, false);
            var crumbC = new Color(0.86f, 0.62f, 0.32f);
            PetClay.Blob(R.Bread, "Loaf", new Vector3(0f, 0.01f, 0f), new Vector3(0.3f, 0.12f, 0.17f), crumbC, mat);
            PetClay.Blob(R.Bread, "Crust", new Vector3(0f, 0.04f, 0f), new Vector3(0.26f, 0.08f, 0.14f), new Color(0.68f, 0.42f, 0.2f), mat);
            for (int k = -1; k <= 1; k++)
                PetClay.Blob(R.Bread, "Score", new Vector3(k * 0.07f, 0.078f, 0f), new Vector3(0.018f, 0.012f, 0.09f), new Color(0.92f, 0.74f, 0.46f), mat, Quaternion.Euler(0f, 25f, 0f));
            R.Bread.position = BreadPos + Vector3.up * 0.03f;
            R.Bread.rotation = Quaternion.Euler(0f, 20f, 0f);
        }

        // ───────── 地窖（使用者 2026-12-11 重新規劃）：三段——梯子下的儲藏區、滴水的走道、大缸窄縫和毛球的窩。
        // 全黑，只有身上的火和活板門透下來的一點月光。毛球怕黑，只跟著光走。
        public const float CellarX0 = -4.5f, CellarX1 = 4.5f, CellarZ0 = -1.8f, CellarZ1 = 1.8f;
        // 滴水的角落：轉角一灘不規則的水坑＋兩小灘（使用者 2026-12-11：不要方的，要像真的水坑）
        // x, z = 中心（地窖座標），y, w = 半徑
        private static readonly Vector4[] Puddles = { new Vector4(-0.1f, -1.5f, 0.55f, 0.36f), new Vector4(0.28f, -1.22f, 0.14f, 0.1f), new Vector4(-0.62f, -1.62f, 0.13f, 0.09f) };
        private static float PuddleShape(float th, int k) { float s = 1.3f + k * 2.1f; return 1f + 0.16f * Mathf.Sin(3f * th + s) + 0.09f * Mathf.Sin(5f * th + 2f * s) + 0.05f * Mathf.Sin(8f * th + 3f * s); }
        public static Vector3 MoonSpot => CellarO + new Vector3(-3.7f, 0f, 0.9f);
        public const float MoonSpotR = 1.15f;
        /// <summary>隔間牆南段塌矮的那截：長度（從南牆量）、高度。墊一個箱子就翻得過去。</summary>
        public const float LowWallLen = 0.65f, LowWallH = 0.56f, EPlatW = 0.62f, EPlatH = 0.3f;
        public static Vector3 CellarCrateStart => CellarO + new Vector3(2.22f, 0f, 0.02f);   // 靠著隔間牆，洞口南邊一點；往南推到矮牆邊就能墊腳
        public static Vector3 BirdBench => CellarO + new Vector3(-2.33f, 0f, 1.15f);   // 小陶鳥擺在素坯架最下層
        /// <summary>腳下是水（陶土會變軟）：站在地上、在水灘範圍裡。木箱上面不算。</summary>
        public static bool InWater(Vector3 p)
        {
            var l = p - CellarO;
            if (!InCellar(p) || p.y > 0.15f) return false;
            for (int k = 0; k < Puddles.Length; k++)
            {
                var q = Puddles[k];
                float dx = (l.x - q.x) / q.z, dz = (l.z - q.y) / q.w;
                if (Mathf.Sqrt(dx * dx + dz * dz) < PuddleShape(Mathf.Atan2(dz, dx), k) * 0.9f) return true;
            }
            return false;
        }

        private static void BuildCellar(Transform root, Material wallMat, Material mat, System.Random rng, Refs R)
        {
            var o = CellarO;
            System.Func<float, float, float> Rn = (a, b) => a + (float)rng.NextDouble() * (b - a);
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            var e1 = new Color(0.4f, 0.3f, 0.24f); var e2 = new Color(0.34f, 0.25f, 0.2f); var floor = new Color(0.3f, 0.24f, 0.2f);
            float x0 = CellarX0, x1 = CellarX1, z0 = CellarZ0, z1 = CellarZ1;
            PetGlade.AddBox(v, c, tr, o + new Vector3(0f, -0.1f, 0f), new Vector3(x1 - x0 + 0.6f, 0.2f, z1 - z0 + 0.6f), Quaternion.identity, floor);
            for (int i = 0; i < 60; i++)
                PetGlade.AddBox(v, c, tr, o + new Vector3(Rn(x0, x1), 0.005f, Rn(z0, z1)), new Vector3(0.3f, 0.01f, 0.22f), Quaternion.Euler(0f, Rn(0f, 180f), 0f), floor * Rn(0.85f, 1.1f));
            // 牆頂不切齊（使用者 2026-12-11：要有活人感、錯落堆疊）。遠的兩面高、只在頂上缺幾塊；近的西牆、南牆矮，起伏大，兩牆交接的角落高度接得上
            float lenX = x1 - x0 + 0.6f, lenZ = z1 - z0;
            BrickWall(v, c, tr, rng, o.x + x0 - 0.3f, o.x + x1 + 0.3f, o.z + z1, o.z + z1 + 0.3f, 0f, 1.62f, RaggedTop(u => 1.42f + 0.1f * Mathf.Sin(u * 1.9f + 0.4f) + 0.06f * Mathf.Sin(u * 5.3f)), e1, e2);
            BrickWall(v, c, tr, rng, o.x + x1, o.x + x1 + 0.3f, o.z + z0, o.z + z1, 0f, 1.62f, RaggedTop(u => Mathf.Lerp(0.5f, 1.42f + 0.08f * Mathf.Sin(u * 2.3f), Mathf.SmoothStep(0f, 1f, u / 1.1f))), e1, e2);
            BrickWall(v, c, tr, rng, o.x + x0 - 0.3f, o.x + x0, o.z + z0, o.z + z1, 0f, 1.62f, RaggedTop(u => Mathf.Lerp(0.42f, Mathf.Lerp(0.85f + 0.22f * Mathf.Sin(u * 2.1f + 1.2f), 1.42f, Mathf.SmoothStep(0f, 1f, (u - lenZ + 0.8f) / 0.8f)), Mathf.SmoothStep(0f, 1f, u / 1.0f))), e1, e2);
            BrickWall(v, c, tr, rng, o.x + x0 - 0.3f, o.x + x1 + 0.3f, o.z + z0 - 0.3f, o.z + z0, 0f, 0.95f, RaggedTop(u => 0.3f + 0.42f * Mathf.Exp(-Mathf.Pow((u - (GapPos.x - CellarO.x - x0 + 0.3f)) / 0.55f, 2f)) + 0.13f * Mathf.Sin(u * 1.35f + 0.8f) + 0.08f * Mathf.Sin(u * 3.9f + 2f) + (u < 0.8f ? 0.12f * (0.8f - u) / 0.8f : 0f) + (u > lenX - 0.8f ? 0.2f * (u - lenX + 0.8f) / 0.8f : 0f)), e1, e2);
            Opaque(c); PetGlade.MeshObject(root, "CellarWalls", v, c, tr, wallMat);
            PetArt.Solid(root, "CellarFloor", o + new Vector3(0f, -0.1f, 0f), new Vector3(x1 - x0 + 0.6f, 0.2f, z1 - z0 + 0.6f));
            PetArt.Solid(root, "CellarN", o + new Vector3(0f, 1.5f, z1 + 0.15f), new Vector3(x1 - x0 + 0.6f, 3f, 0.3f));
            PetArt.Solid(root, "CellarS", o + new Vector3(0f, 1.5f, z0 - 0.15f), new Vector3(x1 - x0 + 0.6f, 3f, 0.3f));
            PetArt.Solid(root, "CellarE", o + new Vector3(x1 + 0.15f, 1.5f, 0f), new Vector3(0.3f, 3f, z1 - z0));
            PetArt.Solid(root, "CellarW", o + new Vector3(x0 - 0.15f, 1.5f, 0f), new Vector3(0.3f, 3f, z1 - z0));

            v = new List<Vector3>(); c = new List<Color>(); tr = new List<int>();
            var wood = new Color(0.42f, 0.3f, 0.21f); var jar = new Color(0.55f, 0.36f, 0.26f); var jar2 = new Color(0.48f, 0.31f, 0.23f);
            var green = new Color(0.66f, 0.55f, 0.44f);   // 還沒燒的素坯（顏色淡）
            var parts = new GameObject("CellarClay").transform; parts.SetParent(root, false);

            // ── 1. 梯子下的儲藏區 ──
            // 豎梯：直直貼著西牆，梯頂兩根側柱彎過牆頭勾住（爬上去就是出口）
            float ladX = x0 + 0.08f, lz = 1.3f, ltop = 1.75f;
            foreach (float dz in new[] { -0.2f, 0.2f })
            {
                PetGlade.AddBox(v, c, tr, o + new Vector3(ladX, ltop / 2f, lz + dz), new Vector3(0.05f, ltop, 0.05f), Quaternion.identity, wood * 1.05f);
                PetGlade.AddBox(v, c, tr, o + new Vector3(ladX - 0.17f, ltop - 0.02f, lz + dz), new Vector3(0.3f, 0.05f, 0.05f), Quaternion.identity, wood);   // 勾在牆頭上
            }
            for (int k = 0; k < 6; k++)
                PetGlade.AddBox(v, c, tr, o + new Vector3(ladX + 0.01f, 0.24f + k * 0.27f, lz), new Vector3(0.04f, 0.035f, 0.44f), Quaternion.identity, wood * (k % 2 == 0 ? 0.95f : 1f));
            PetArt.Solid(root, "LadderCol", o + new Vector3(x0 + 0.08f, 0.9f, 1.3f), new Vector3(0.14f, 1.8f, 0.5f));
            // 活板門透下來的月光：地上一小塊冷光（回去的路，也是毛球最後敢待的地方）
            var moon = new GameObject("CellarMoon").AddComponent<Light>();
            moon.transform.SetParent(root, false);
            moon.transform.position = MoonSpot + new Vector3(0f, 2.2f, 0f);
            moon.type = LightType.Point; moon.color = new Color(0.62f, 0.72f, 1f); moon.intensity = 1.1f; moon.range = 2.6f; moon.shadows = LightShadows.None;
            // 北牆：兩層架子，擺滿還沒燒的素坯
            for (int s = 0; s < 2; s++)
            {
                float sx0 = -3.65f + s * 0.9f;
                for (int tier = 0; tier < 3; tier++)
                    PetGlade.AddBox(v, c, tr, o + new Vector3(sx0 + 0.42f, 0.25f + tier * 0.38f, 1.55f), new Vector3(0.88f, 0.04f, 0.4f), Quaternion.identity, wood * 0.95f);
                foreach (float lx in new[] { 0.02f, 0.82f })
                    PetGlade.AddBox(v, c, tr, o + new Vector3(sx0 + lx, 0.52f, 1.55f), new Vector3(0.04f, 1.04f, 0.4f), Quaternion.identity, wood * 0.85f);
                for (int tier = 0; tier < 3; tier++)
                    for (int k = 0; k < 3; k++)
                    {
                        if (s == 1 && tier == 0 && k == 1) continue;   // 小陶鳥的位置
                        if (rng.NextDouble() < 0.12) continue;
                        var p = o + new Vector3(sx0 + 0.16f + k * 0.26f, 0.27f + tier * 0.38f, 1.55f + Rn(-0.05f, 0.05f));
                        Greenware(parts, mat, p, (s * 9 + tier * 3 + k * 2 + rng.Next(3)) % 6, green * Rn(0.93f, 1.04f), (float)rng.NextDouble());
                    }
                PetArt.Solid(root, "ShelfCol" + s, o + new Vector3(sx0 + 0.42f, 0.55f, 1.55f), new Vector3(0.9f, 1.1f, 0.42f));
            }
            // 南邊角落：一大堆乾稻草（有高度，堆得鬆鬆的），旁邊散了一地草屑
            var strawC = new Color(0.8f, 0.68f, 0.4f);
            var hay = o + new Vector3(-3.45f, 0f, -1.1f);
            // 草堆：裡面一團暗的芯（填縫），外面一根一根稻草沿著土丘表面亂插、亂躺 → 鬆鬆的、毛毛的輪廓
            PetClay.Blob(parts, "HayCore", hay + new Vector3(0f, 0.12f, 0f), new Vector3(0.92f, 0.36f, 0.7f), strawC * 0.62f, mat);
            for (int i = 0; i < 700; i++)
            {
                float th = Rn(0f, Mathf.PI * 2f), rr = Mathf.Sqrt(Rn(0f, 1f));
                float px = Mathf.Cos(th) * rr * 0.55f, pz = Mathf.Sin(th) * rr * 0.42f;
                float dome = 0.44f * Mathf.Sqrt(Mathf.Max(0f, 1f - rr * rr)) * (0.85f + 0.15f * Mathf.Sin(th * 3f + 1f));   // 土丘高度，頂上有點不平
                float len = Rn(0.14f, 0.3f);
                var q = Quaternion.Euler(Rn(-35f, 35f) + (1f - rr) * Rn(-40f, 40f), Rn(0f, 180f), Rn(-35f, 35f));
                var sc = strawC * Rn(0.72f, 1.12f); sc = Color.Lerp(sc, new Color(0.62f, 0.52f, 0.3f), Rn(0f, 0.3f));
                PetGlade.AddBox(v, c, tr, hay + new Vector3(px, dome + Rn(-0.03f, 0.02f), pz), new Vector3(len, 0.009f, 0.009f), q, sc);
            }
            for (int i = 0; i < 40; i++)   // 掉在地上的草屑
            {
                float th = Rn(0f, Mathf.PI * 2f), rr = Rn(0.95f, 1.5f);
                PetGlade.AddBox(v, c, tr, hay + new Vector3(Mathf.Cos(th) * rr * 0.55f, 0.012f, Mathf.Sin(th) * rr * 0.42f), new Vector3(Rn(0.12f, 0.26f), 0.012f, 0.014f), Quaternion.Euler(0f, Rn(0f, 180f), Rn(-4f, 4f)), strawC * Rn(0.7f, 1.05f));
            }            PetArt.Solid(root, "HayCol", hay + new Vector3(0f, 0.24f, 0f), new Vector3(1.0f, 0.48f, 0.76f));            // 南牆邊：一堆南瓜（下面一排、上面再疊幾顆），一顆滾進稻草堆
            void Pumpkin(Vector3 bottom, float s, float yaw)
            {
                var pc = new Color(0.8f, 0.46f, 0.18f) * Rn(0.88f, 1.05f);
                var q = Quaternion.Euler(0f, yaw, 0f);
                for (int i = 0; i < 4; i++)   // 四瓣：四顆扁扁的橢球繞一圈，接縫就是瓣紋
                {
                    var off = Quaternion.Euler(0f, yaw + i * 45f, 0f) * new Vector3(0.06f * s, 0f, 0f);
                    PetClay.Blob(parts, "Pumpkin", bottom + Vector3.up * 0.12f * s + off * 0.3f, new Vector3(0.34f * s, 0.24f * s, 0.2f * s), pc * (i % 2 == 0 ? 1f : 0.93f), mat, Quaternion.Euler(0f, yaw + i * 45f, 0f));
                }
                PetClay.Blob(parts, "PumpkinStem", bottom + Vector3.up * 0.25f * s, new Vector3(0.05f, 0.08f, 0.05f) * s, new Color(0.38f, 0.33f, 0.18f), mat, q * Quaternion.Euler(12f, 0f, 8f));
            }
            // 堆成一小座：下面四顆、中間兩顆、頂上一顆，靠著南牆
            Pumpkin(o + new Vector3(-2.62f, 0f, -1.55f), 1f, 10f);
            Pumpkin(o + new Vector3(-2.28f, 0f, -1.6f), 1.08f, 40f);
            Pumpkin(o + new Vector3(-1.93f, 0f, -1.56f), 0.98f, 75f);
            Pumpkin(o + new Vector3(-2.3f, 0f, -1.28f), 0.92f, 120f);
            Pumpkin(o + new Vector3(-2.45f, 0.22f, -1.56f), 0.9f, 25f);
            Pumpkin(o + new Vector3(-2.1f, 0.23f, -1.55f), 0.88f, 60f);
            Pumpkin(o + new Vector3(-2.28f, 0.43f, -1.57f), 0.78f, 5f);            PetArt.Solid(root, "PumpkinCol", o + new Vector3(-2.28f, 0.6f, -1.48f), new Vector3(1.0f, 1.2f, 0.6f));   // 做高一點：南瓜堆不能爬（爬上去會懸空）            // 素坯架最下層：一隻做到一半的小陶鳥（翅膀還是一團土），月光剛好照得到
            var birdC = new Color(0.82f, 0.56f, 0.4f);
            var bird = o + new Vector3(-2.33f, 0.27f, 1.47f);
            var birdRot = Quaternion.Euler(0f, 200f, 0f);
            PetClay.Blob(parts, "BirdBody", bird + new Vector3(0f, 0.07f, 0f), new Vector3(0.16f, 0.13f, 0.22f), birdC, mat, birdRot);
            PetClay.Blob(parts, "BirdHead", bird + birdRot * new Vector3(0f, 0.16f, 0.09f), new Vector3(0.1f, 0.1f, 0.1f), birdC, mat);
            PetClay.Blob(parts, "BirdBeak", bird + birdRot * new Vector3(0f, 0.16f, 0.15f), new Vector3(0.03f, 0.03f, 0.06f), birdC * 0.8f, mat, birdRot);
            PetClay.Blob(parts, "BirdWingLump", bird + birdRot * new Vector3(0.11f, 0.05f, -0.02f), new Vector3(0.08f, 0.05f, 0.1f), birdC * 0.95f, mat);

            // ── 2. 中段：從北牆往前倒下來的高櫃、一排疊起來的木箱，擋出一條 S 形的路；轉角滴水積了一灘 ──
            // 木箱：外框四根角柱，四面和頂上釘橫木條，條與條之間有縫
            void Crate(Vector3 bottom, Vector3 size, float yaw, float roll, Color col)
            {
                var q = Quaternion.Euler(0f, yaw, roll);
                Vector3 P(Vector3 local) => bottom + q * local;
                float hx = size.x / 2f, hz = size.z / 2f, hy = size.y;
                PetGlade.AddBox(v, c, tr, P(new Vector3(0f, hy / 2f, 0f)), new Vector3(size.x - 0.04f, hy - 0.02f, size.z - 0.04f), q, col * 0.45f);   // 縫裡看到的暗處
                int n = 3; float sh = hy / n;
                for (int i = 0; i < n; i++)
                {
                    float y = sh * (i + 0.5f); var cc = col * Rn(0.88f, 1.05f);
                    PetGlade.AddBox(v, c, tr, P(new Vector3(0f, y, hz - 0.012f)), new Vector3(size.x - 0.06f, sh * 0.78f, 0.024f), q, cc);
                    PetGlade.AddBox(v, c, tr, P(new Vector3(0f, y, -hz + 0.012f)), new Vector3(size.x - 0.06f, sh * 0.78f, 0.024f), q, cc * 0.97f);
                    PetGlade.AddBox(v, c, tr, P(new Vector3(hx - 0.012f, y, 0f)), new Vector3(0.024f, sh * 0.78f, size.z - 0.06f), q, cc * 0.94f);
                    PetGlade.AddBox(v, c, tr, P(new Vector3(-hx + 0.012f, y, 0f)), new Vector3(0.024f, sh * 0.78f, size.z - 0.06f), q, cc * 0.92f);
                }
                for (int i = 0; i < 3; i++)
                    PetGlade.AddBox(v, c, tr, P(new Vector3(-hx + size.x * (i + 0.5f) / 3f, hy - 0.012f, 0f)), new Vector3(size.x / 3f * 0.8f, 0.024f, size.z - 0.02f), q, col * Rn(0.95f, 1.1f));
                foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
                    PetGlade.AddBox(v, c, tr, P(new Vector3(sx * (hx - 0.025f), hy / 2f, sz * (hz - 0.025f))), new Vector3(0.05f, hy, 0.05f), q, col * 0.75f);
            }
            // 高櫃：原本靠北牆站著，往前倒、正面朝下趴在地上 → 看得到背板的直條木板、兩側板、頂上的線板；
            // 一扇門被壓得脫落，斜斜地翹在旁邊；櫃子裡的碗罐從底下摔出來
            var cab = o + new Vector3(-1.05f, 0f, 0.35f);
            var cabC = new Color(0.4f, 0.28f, 0.2f);
            var cq = Quaternion.Euler(0f, 3f, 0f);
            Vector3 CP(float x, float y, float z) => cab + cq * new Vector3(x, y, z);
            PetGlade.AddBox(v, c, tr, CP(0f, 0.22f, 0f), new Vector3(0.84f, 0.4f, 1.96f), cq, cabC * 0.5f);
            for (int i = 0; i < 4; i++)   // 背板：四條直的木板，條間有細縫
                PetGlade.AddBox(v, c, tr, CP(-0.315f + i * 0.21f, 0.44f, 0f), new Vector3(0.2f, 0.025f, 1.94f), cq, cabC * Rn(0.9f, 1.08f));
            foreach (float sx in new[] { -0.44f, 0.44f })   // 側板
                PetGlade.AddBox(v, c, tr, CP(sx, 0.225f, 0f), new Vector3(0.03f, 0.45f, 2.0f), cq, cabC * 0.88f);
            PetGlade.AddBox(v, c, tr, CP(0f, 0.23f, -1.02f), new Vector3(0.96f, 0.5f, 0.07f), cq, cabC * 1.05f);   // 頂上的線板（倒下後朝南）
            PetGlade.AddBox(v, c, tr, CP(0f, 0.2f, -1.07f), new Vector3(0.92f, 0.36f, 0.03f), cq, cabC * 0.8f);
            PetGlade.AddBox(v, c, tr, CP(0f, 0.2f, 1.0f), new Vector3(0.9f, 0.4f, 0.05f), cq, cabC * 0.7f);         // 底座（倒下後朝北，靠牆那頭）
            var door = CP(0.62f, 0.12f, -0.2f);
            PetGlade.AddBox(v, c, tr, door, new Vector3(0.42f, 0.025f, 0.92f), Quaternion.Euler(0f, 18f, 16f), cabC * 0.95f);
            PetGlade.AddBox(v, c, tr, door + new Vector3(0.0f, 0.03f, 0.0f), new Vector3(0.3f, 0.012f, 0.76f), Quaternion.Euler(0f, 18f, 16f), cabC * 0.78f);   // 門板的框
            PetGlade.AddBox(v, c, tr, CP(0.7f, 0.08f, -0.55f), new Vector3(0.04f, 0.16f, 0.04f), Quaternion.Euler(0f, 18f, 16f), cabC * 0.7f);   // 撐住門的那截斷木
            for (int i = 0; i < 9; i++)   // 從底下摔出來的碗罐碎片
            {
                bool west = i % 3 == 0;
                PetGlade.AddBox(v, c, tr, CP(west ? Rn(-0.62f, -0.5f) : Rn(0.5f, 0.85f), 0.015f, Rn(-0.95f, 0.8f)), new Vector3(Rn(0.05f, 0.11f), 0.02f, Rn(0.04f, 0.09f)), Quaternion.Euler(Rn(-15f, 15f), Rn(0f, 180f), 0f), (i % 2 == 0 ? jar : green) * Rn(0.85f, 1f));
            }
            PetClay.Blob(parts, "RolledBowl", CP(0.82f, 0.06f, 0.55f), new Vector3(0.2f, 0.09f, 0.2f), green, mat, Quaternion.Euler(70f, 30f, 0f));   // 一個沒破、滾出來的碗
            PetArt.Solid(root, "FallenCabinet", cab + new Vector3(0f, 0.25f, 0.2f), new Vector3(0.92f, 0.5f, 2.4f), 3f);   // 一路接到北牆：後面的縫被東西塞住了
            // 木箱：靠南牆往北排成一列（儲物），下層四個、上面疊幾個；最北那個塌了，稻草漏出來
            var crateC = new Color(0.5f, 0.37f, 0.25f);
            float[] cz = { -1.5f, -0.97f, -0.44f, 0.08f };
            for (int i = 0; i < 4; i++)
                Crate(o + new Vector3(0.62f + Rn(-0.03f, 0.03f), 0f, cz[i]), new Vector3(0.6f, 0.5f, 0.5f), Rn(-4f, 4f), 0f, crateC * Rn(0.9f, 1.05f));
            Crate(o + new Vector3(0.61f, 0.5f, -1.48f), new Vector3(0.52f, 0.42f, 0.46f), Rn(-8f, 8f), 0f, crateC * 0.95f);
            Crate(o + new Vector3(0.64f, 0.5f, -0.94f), new Vector3(0.5f, 0.4f, 0.44f), Rn(-10f, 10f), 0f, crateC * 1.02f);
            Crate(o + new Vector3(0.63f, 0.92f, -1.46f), new Vector3(0.4f, 0.32f, 0.38f), 12f, 0f, crateC * 1.08f);
            Crate(o + new Vector3(0.67f, 0.5f, -0.4f), new Vector3(0.48f, 0.38f, 0.44f), -6f, -9f, crateC * 0.92f);   // 歪歪的、快滑下來
            var straw = new Color(0.66f, 0.57f, 0.36f);
            for (int i = 0; i < 6; i++)
                PetGlade.AddBox(v, c, tr, o + new Vector3(0.62f + Rn(-0.3f, 0.3f), 0.015f, 0.42f + Rn(0f, 0.22f)), new Vector3(Rn(0.15f, 0.28f), 0.02f, Rn(0.08f, 0.16f)), Quaternion.Euler(0f, Rn(0f, 180f), 0f), straw * Rn(0.85f, 1.05f));
            PetArt.Solid(root, "CrateWall", o + new Vector3(0.62f, 0.5f, -0.72f), new Vector3(0.64f, 1f, 2.2f));
            // 倒下的掃把（竹柄＋一束草）
            var broomQ = Quaternion.Euler(0f, 35f, 0f);
            PetGlade.AddBox(v, c, tr, o + new Vector3(0.05f, 0.025f, 1.25f), new Vector3(0.9f, 0.03f, 0.03f), broomQ, new Color(0.62f, 0.5f, 0.3f));
            PetClay.Blob(parts, "BroomHead", o + new Vector3(0.05f, 0f, 1.25f) + broomQ * new Vector3(0.52f, 0.04f, 0f), new Vector3(0.22f, 0.06f, 0.16f), straw * 0.95f, mat, broomQ);

            // 轉角滴水：積了一灘不規則的水坑（邊緣一圈濕地，顏色比較深）。南牆是切開的矮牆，所以不畫牆上的水痕
            var water = new Color(0.11f, 0.15f, 0.2f);   // 深一點的藍灰：在暗處是一塊比地板更暗、更冷的形狀
            for (int k = 0; k < Puddles.Length; k++)
            {
                var q = Puddles[k];
                Puddle(v, c, tr, o + new Vector3(q.x, 0.007f, q.y), q.z * 1.2f, q.w * 1.25f, k, floor * 0.62f);
                Puddle(v, c, tr, o + new Vector3(q.x, 0.013f, q.y), q.z, q.w, k, water);
            }
            for (int i = 0; i < 4; i++)   // 水面上幾道細細的反光（alpha < 1 = 自己微微發亮）
                PetGlade.AddBox(v, c, tr, o + new Vector3(-0.1f + Rn(-0.3f, 0.3f), 0.016f, -1.5f + Rn(-0.15f, 0.15f)), new Vector3(Rn(0.12f, 0.26f), 0.004f, 0.012f), Quaternion.Euler(0f, Rn(-20f, 20f), 0f), new Color(0.45f, 0.55f, 0.7f, 0.75f));
            Opaque(c); PetGlade.MeshObject(root, "CellarProps", v, c, tr, mat);

            // ── 3. 磚砌的隔間牆：底下塌了一個小洞，只有最小的那顆鑽得過；牆後是毛球躲著的角落 ──
            v = new List<Vector3>(); c = new List<Color>(); tr = new List<int>();
            var gap = GapPos;
            float gz = gap.z - o.z, gx = gap.x - o.x, ga = gz - z0;   // ga：洞在牆上的位置（沿著牆量）
            BrickWall(v, c, tr, rng, o.x + gx - 0.15f, o.x + gx + 0.15f, o.z + z0, o.z + z1, 0f, 1.62f,
                (u, y) =>
                {
                    // 牆頂高高低低；兩頭一階一階接到外牆（南邊接矮牆、北邊接高牆），不要突然一個落差
                    float mid = 1.0f + 0.12f * Mathf.Sin(u * 3.3f) + 0.07f * Mathf.Sin(u * 7.9f + 1f);
                    // 南段塌矮了（第二條路：推箱子墊腳翻過去）；往北一階一階升高到洞口那段
                    float northH = 1.45f;
                    // 可以站的那段（使用者 2026-12-11：臉會卡進凸起的磚）：磚頂只能比碰撞面低、不能高；碰撞箱結束之後才開始往上升
                    if (u < LowWallLen + 0.03f) return y > LowWallH - 0.06f - Jag(u) * 0.08f;
                    float top = Mathf.Lerp(LowWallH, mid, Mathf.SmoothStep(0f, 1f, (u - LowWallLen - 0.03f) / 0.5f));
                    top = Mathf.Lerp(top, northH, Mathf.SmoothStep(0f, 1f, (u - (z1 - z0) + 0.7f) / 0.7f));
                    if (y > top + (Jag(u) - 0.5f) * 0.24f) return true;
                    float half = 0.21f + 0.05f * Mathf.Sin(y * 23f);   // 洞口邊緣參差
                    return Mathf.Abs(u - ga) < half && y < 0.46f + 0.06f * Mathf.Cos(u * 19f);
                }, e1, e2);
            for (int i = 0; i < 12; i++)   // 洞口兩邊掉下來的磚
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float zz = gz + (i % 4 < 2 ? 1f : -1f) * Rn(0.3f, 0.8f);
                PetGlade.AddBox(v, c, tr, o + new Vector3(gx + side * Rn(0.32f, 0.65f), 0.05f, zz), new Vector3(0.24f, 0.1f, 0.12f), Quaternion.Euler(Rn(-10f, 10f), Rn(0f, 180f), Rn(-12f, 12f)), Color.Lerp(e1, e2, Rn(0f, 1f)));
            }
            float lowZ = z0 + LowWallLen;
            PetArt.Solid(root, "LowWallLip", o + new Vector3(gx - 0.19f, LowWallH + 0.5f, (z0 + lowZ) / 2f), new Vector3(0.06f, 1.0f, LowWallLen));   // 沒有箱子墊腳時，從牆頭往西跳不下去（遊戲邏輯開關它）
            PetArt.Solid(root, "CellarBlocksLow", o + new Vector3(gx, LowWallH / 2f, (z0 + lowZ) / 2f), new Vector3(0.32f, LowWallH, LowWallLen));
            PetArt.Solid(root, "CellarBlocksS", o + new Vector3(gx, 0.6f, (lowZ + gz - 0.19f) / 2f), new Vector3(0.32f, 1.2f, gz - 0.19f - lowZ));
            // 牆另一邊：塌下來的磚堆成一坡（靠牆高、往外低，表面高低不平）→ 一階一階踩上去就翻得回去
            // 碰撞分兩排：靠牆那排高、外面那排低；每排再切三段，高度各差一點
            float px0 = gx + 0.16f;
            float[] segH0 = { 0.36f, 0.4f, 0.34f }, segH1 = { 0.2f, 0.17f, 0.23f };
            float segL = (lowZ - z0) / 3f;
            for (int sgi = 0; sgi < 3; sgi++)
            {
                float za = z0 + sgi * segL;
                PetArt.Solid(root, "EastHeapHi", o + new Vector3(px0 + 0.13f, segH0[sgi] / 2f, za + segL / 2f), new Vector3(0.26f, segH0[sgi], segL));
                PetArt.Solid(root, "EastHeapLo", o + new Vector3(px0 + 0.4f, segH1[sgi] / 2f, za + segL / 2f), new Vector3(0.28f, segH1[sgi], segL));
                // 磚：照那一段的高度亂疊，最上面一層歪歪斜斜
                foreach (var (cx, hh, w) in new[] { (px0 + 0.13f, segH0[sgi], 0.26f), (px0 + 0.4f, segH1[sgi], 0.28f) })
                {
                    int rows = Mathf.Max(1, Mathf.RoundToInt(hh / 0.11f));
                    for (int r = 0; r < rows; r++)
                        for (int n = 0; n < 2; n++)
                        {
                            bool top = r == rows - 1;
                            float y = 0.055f + r * 0.11f;
                            if (top) y = hh - 0.05f;
                            // 磚長邊沿 x、只微微轉一點（使用者 2026-12-11：亂轉的磚會插進隔間牆／南牆裡）
                            float bz = Mathf.Clamp(za + segL * (n + 0.5f) / 2f + Rn(-0.03f, 0.03f), z0 + 0.09f, 99f);
                            var bp = o + new Vector3(cx + Rn(-0.02f, 0.02f), y, bz);
                            PetGlade.AddBox(v, c, tr, bp, new Vector3(w - 0.03f, 0.1f, 0.12f), Quaternion.Euler(top ? Rn(-5f, 5f) : Rn(-2f, 2f), Rn(-7f, 7f), top ? Rn(-6f, 6f) : Rn(-2f, 2f)), Color.Lerp(e1, e2, Rn(0f, 1f)) * (top ? 1.05f : 0.95f));
                        }
                }
            }
            for (int i = 0; i < 9; i++)   // 坡腳散開的碎磚
                PetGlade.AddBox(v, c, tr, o + new Vector3(px0 + Rn(0.58f, 0.95f), 0.04f + (i % 3 == 0 ? 0.06f : 0f), Rn(z0 + 0.1f, lowZ + 0.15f)), new Vector3(Rn(0.12f, 0.25f), 0.08f, Rn(0.08f, 0.12f)), Quaternion.Euler(Rn(-10f, 10f), Rn(0f, 180f), Rn(-12f, 12f)), Color.Lerp(e1, e2, Rn(0f, 1f)));            PetArt.Solid(root, "CellarBlocksN", o + new Vector3(gx, 0.6f, (gz + 0.19f + z1) / 2f), new Vector3(0.32f, 1.2f, z1 - gz - 0.19f));
            R.GapGate = PetArt.Solid(root, "GapGate", gap + new Vector3(0f, 0.6f, 0f), new Vector3(0.32f, 1.2f, 0.38f)).GetComponent<Collider>();
            Opaque(c); PetGlade.MeshObject(root, "CellarPartition", v, c, tr, wallMat);
            v = new List<Vector3>(); c = new List<Color>(); tr = new List<int>();
            // 牆後的小間（使用者 2026-12-11：只留矮木架，其他換成幾個小箱子疊在北牆邊）            // 東牆邊的矮木架：兩層，放小罐子、一卷麻繩
            var lowShelf = o + new Vector3(4.28f, 0f, -0.55f);
            foreach (float tier in new[] { 0.22f, 0.5f })
                PetGlade.AddBox(v, c, tr, lowShelf + new Vector3(0f, tier, 0f), new Vector3(0.36f, 0.035f, 0.9f), Quaternion.identity, wood * 0.95f);
            foreach (float dz in new[] { -0.43f, 0.43f })
                PetGlade.AddBox(v, c, tr, lowShelf + new Vector3(0f, 0.27f, dz), new Vector3(0.36f, 0.54f, 0.035f), Quaternion.identity, wood * 0.82f);
            for (int k = 0; k < 4; k++)
                PetClay.Blob(parts, "SmallJar", lowShelf + new Vector3(Rn(-0.05f, 0.05f), 0.24f + 0.08f, -0.3f + k * 0.2f), new Vector3(0.12f, 0.15f, 0.12f), (k % 2 == 0 ? jar : jar2) * Rn(0.9f, 1.05f), mat);
            for (int k = 0; k < 2; k++)
                PetClay.Blob(parts, "SmallJar", lowShelf + new Vector3(0f, 0.52f + 0.07f, -0.2f + k * 0.35f), new Vector3(0.11f, 0.13f, 0.11f), jar2 * Rn(0.9f, 1.05f), mat);
            PetClay.Blob(parts, "Rope", lowShelf + new Vector3(0f, 0.56f, 0.28f), new Vector3(0.2f, 0.07f, 0.2f), new Color(0.6f, 0.5f, 0.34f), mat);
            PetArt.Solid(root, "LowShelfCol", lowShelf + new Vector3(0f, 0.3f, 0f), new Vector3(0.38f, 0.6f, 0.92f));
            var smallBox = new Color(0.52f, 0.39f, 0.26f);
            Crate(o + new Vector3(3.3f, 0f, 1.45f), new Vector3(0.42f, 0.34f, 0.36f), 8f, 0f, smallBox);
            Crate(o + new Vector3(3.74f, 0f, 1.5f), new Vector3(0.38f, 0.3f, 0.34f), -5f, 0f, smallBox * 0.92f);
            Crate(o + new Vector3(3.5f, 0.34f, 1.48f), new Vector3(0.34f, 0.28f, 0.3f), 18f, 0f, smallBox * 1.05f);
            Crate(o + new Vector3(3.08f, 0f, 1.05f), new Vector3(0.3f, 0.24f, 0.28f), 32f, 0f, smallBox * 0.88f);
            PetArt.Solid(root, "SmallCratesCol", o + new Vector3(3.5f, 0.32f, 1.47f), new Vector3(0.92f, 0.64f, 0.42f));
            PetArt.Solid(root, "SmallCrateCol2", o + new Vector3(3.08f, 0.12f, 1.05f), new Vector3(0.34f, 0.24f, 0.32f), 32f);
            for (int k = 0; k < 4; k++)
                PetGlade.AddBox(v, c, tr, MofuNook + new Vector3(0.2f - k * 0.15f, 0.02f, -0.1f + k * 0.12f), new Vector3(0.38f, 0.03f, 0.3f), Quaternion.Euler(0f, k * 40f, 0f), new Color(0.62f, 0.55f, 0.36f) * (0.9f + k * 0.05f));
            for (int i = 0; i < 6; i++)   // 碎陶片
                PetGlade.AddBox(v, c, tr, o + new Vector3(Rn(2.7f, 4.3f), 0.02f, Rn(-1.6f, 0f)), new Vector3(Rn(0.06f, 0.12f), 0.02f, Rn(0.05f, 0.1f)), Quaternion.Euler(0f, Rn(0f, 180f), 0f), jar * Rn(0.8f, 1f));
            Opaque(c); PetGlade.MeshObject(root, "CellarProps", v, c, tr, mat);
            // 推得動的空木箱（地窖這個）：推到矮牆邊墊腳
            {
                var cv = new List<Vector3>(); var cc = new List<Color>(); var ct = new List<int>();
                float cs = CrateSize, hh = cs / 2f; var col = new Color(0.56f, 0.42f, 0.28f);
                PetGlade.AddBox(cv, cc, ct, Vector3.zero, Vector3.one * (cs - 0.03f), Quaternion.identity, col * 0.45f);
                for (int i = 0; i < 3; i++)
                {
                    float y = -hh + cs * (i + 0.5f) / 3f, sh = cs / 3f * 0.78f;
                    PetGlade.AddBox(cv, cc, ct, new Vector3(0f, y, hh - 0.01f), new Vector3(cs - 0.05f, sh, 0.02f), Quaternion.identity, col);
                    PetGlade.AddBox(cv, cc, ct, new Vector3(0f, y, -hh + 0.01f), new Vector3(cs - 0.05f, sh, 0.02f), Quaternion.identity, col * 0.96f);
                    PetGlade.AddBox(cv, cc, ct, new Vector3(hh - 0.01f, y, 0f), new Vector3(0.02f, sh, cs - 0.05f), Quaternion.identity, col * 0.93f);
                    PetGlade.AddBox(cv, cc, ct, new Vector3(-hh + 0.01f, y, 0f), new Vector3(0.02f, sh, cs - 0.05f), Quaternion.identity, col * 0.9f);
                    PetGlade.AddBox(cv, cc, ct, new Vector3(-hh + cs * (i + 0.5f) / 3f, hh - 0.01f, 0f), new Vector3(cs / 3f * 0.8f, 0.02f, cs - 0.02f), Quaternion.identity, col * 1.05f);
                }
                foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
                    PetGlade.AddBox(cv, cc, ct, new Vector3(sx * (hh - 0.02f), 0f, sz * (hh - 0.02f)), new Vector3(0.045f, cs, 0.045f), Quaternion.identity, col * 0.72f);
                Opaque(cc);
                R.CellarCrate = MakePushable(root, "CellarCrate", CellarCrateStart, Vector3.one * cs, cv, cc, ct, mat);
                R.Pushables.Add(R.CellarCrate);
            }
            // 南瓜、小陶鳥、罐子那些 Blob：顏色乘亮度時 alpha 也被乘小了，一樣補回 1
            foreach (var mf in parts.GetComponentsInChildren<MeshFilter>())
            {
                var m = mf.sharedMesh; if (m == null) continue;
                var cols = m.colors; for (int i = 0; i < cols.Length; i++) cols[i].a = 1f; m.colors = cols;
            }
        }
        /// <summary>還沒燒的素坯：幾種常見的器形，用幾顆 Blob 拼（瓶身＋瓶頸＋口沿、碗、杯、蓋罐、疊盤、長頸瓶）。</summary>
        private static void Greenware(Transform parts, Material mat, Vector3 p, int kind, Color g, float r)
        {
            var inner = g * 0.62f;   // 器物裡面（看得出是空的）
            float s = 0.9f + r * 0.25f;
            switch (kind)
            {
                case 0:   // 圓肚瓶
                    PetClay.Blob(parts, "Vase", p + Vector3.up * 0.09f * s, new Vector3(0.17f, 0.17f, 0.17f) * s, g, mat);
                    PetClay.Blob(parts, "VaseNeck", p + Vector3.up * 0.2f * s, new Vector3(0.07f, 0.09f, 0.07f) * s, g, mat);
                    PetClay.Blob(parts, "VaseLip", p + Vector3.up * 0.25f * s, new Vector3(0.1f, 0.025f, 0.1f) * s, g * 0.97f, mat);
                    break;
                case 1:   // 碗（口朝上，裡面暗一點）
                    PetClay.Blob(parts, "Bowl", p + Vector3.up * 0.04f, new Vector3(0.22f, 0.08f, 0.22f) * s, g, mat);
                    PetClay.Blob(parts, "BowlIn", p + Vector3.up * 0.075f, new Vector3(0.17f, 0.012f, 0.17f) * s, inner, mat);
                    break;
                case 2:   // 兩個直身杯
                    for (int i = 0; i < 2; i++)
                    {
                        var q = p + new Vector3(-0.05f + i * 0.1f, 0f, i * 0.03f);
                        PetClay.Blob(parts, "Cup", q + Vector3.up * 0.055f, new Vector3(0.075f, 0.11f, 0.075f), g, mat);
                        PetClay.Blob(parts, "CupIn", q + Vector3.up * 0.105f, new Vector3(0.055f, 0.01f, 0.055f), inner, mat);
                    }
                    break;
                case 3:   // 帶蓋的罐子
                    PetClay.Blob(parts, "Jar", p + Vector3.up * 0.08f * s, new Vector3(0.18f, 0.16f, 0.18f) * s, g, mat);
                    PetClay.Blob(parts, "JarLid", p + Vector3.up * 0.16f * s, new Vector3(0.13f, 0.03f, 0.13f) * s, g * 0.96f, mat);
                    PetClay.Blob(parts, "JarKnob", p + Vector3.up * 0.185f * s, new Vector3(0.035f, 0.03f, 0.035f) * s, g * 0.96f, mat);
                    break;
                case 4:   // 一疊盤子
                    for (int i = 0; i < 3; i++)
                        PetClay.Blob(parts, "Plate", p + new Vector3(r * 0.01f * i, 0.012f + i * 0.022f, 0f), new Vector3(0.22f, 0.02f, 0.22f), g * (0.97f + i * 0.02f), mat);
                    break;
                default:  // 長頸瓶（瘦高）
                    PetClay.Blob(parts, "Bottle", p + Vector3.up * 0.07f * s, new Vector3(0.12f, 0.14f, 0.12f) * s, g, mat);
                    PetClay.Blob(parts, "BottleNeck", p + Vector3.up * 0.19f * s, new Vector3(0.045f, 0.14f, 0.045f) * s, g, mat);
                    PetClay.Blob(parts, "BottleLip", p + Vector3.up * 0.26f * s, new Vector3(0.065f, 0.02f, 0.065f) * s, g * 0.97f, mat);
                    break;
            }
        }
        /// <summary>牆頂錯落：每一塊磚依它在牆上的位置決定牆頂高度（平滑起伏＋每塊自己差一點），超過就不砌 → 一階一階、偶爾缺一塊。</summary>
        private static float Jag(float u) { float h = Mathf.Sin(u * 127.1f + 311.7f) * 43758.5453f; return h - Mathf.Floor(h); }
        private static System.Func<float, float, bool> RaggedTop(System.Func<float, float> top) => (u, y) => y > top(u) + (Jag(u) - 0.5f) * 0.2f;

        /// <summary>CozyToon 把 vertex alpha 當自發光（1 - a）：顏色 * 0.6 會連 alpha 一起變 0.6 → 東西發白。地窖裡全部補回不透明，只留刻意的反光（alpha 0.75）。</summary>
        private static void Opaque(List<Color> c) { for (int i = 0; i < c.Count; i++) if (Mathf.Abs(c[i].a - 0.75f) > 0.001f) { var x = c[i]; x.a = 1f; c[i] = x; } }
        /// <summary>不規則的一灘（扇形網格，邊緣半徑用幾個正弦疊出來）。</summary>
        private static void Puddle(List<Vector3> v, List<Color> c, List<int> tr, Vector3 center, float rx, float rz, int k, Color col)
        {
            const int N = 32;
            int c0 = v.Count;
            v.Add(center); c.Add(col);
            for (int i = 0; i < N; i++)
            {
                float th = i * Mathf.PI * 2f / N, r = PuddleShape(th, k);
                v.Add(center + new Vector3(Mathf.Cos(th) * rx * r, 0f, Mathf.Sin(th) * rz * r)); c.Add(col);
            }
            for (int i = 0; i < N; i++)
            {
                int a = c0 + 1 + i, b = c0 + 1 + (i + 1) % N;
                tr.Add(c0); tr.Add(b); tr.Add(a);   // 從上往下看是順時針＝正面朝上（兩面都畫的話法線會互相抵消，水面變成一片灰白）
            }
        }        // ───────── 月光：從屋頂破洞、北牆的窗透進來 ─────────
        // 主光有影子，所以地上的光斑是真的；看得到的光柱＝破洞的形狀沿著光的方向投到地上（方洞就是方的光），邊緣柔和淡出。
        private static void BuildMoonlight(Transform root, Refs R)
        {
            var sh = Shader.Find("PetProto/CozyBeam");
            Material beamMat = null;
            if (sh != null) { beamMat = new Material(sh) { name = "MoonShaft" }; beamMat.SetColor("_Color", new Color(0.7f, 0.8f, 1f, 0.045f)); }
            void Shaft(Vector3[] opening, int dust)
            {
                var hits = new Vector3[opening.Length];
                for (int i = 0; i < opening.Length; i++) hits[i] = MoonHit(opening[i]) + Vector3.up * 0.01f;
                if (beamMat != null)
                {
                    var go = new GameObject("MoonShaft");
                    go.transform.SetParent(root, false);
                    go.AddComponent<MeshFilter>().sharedMesh = PrismMesh(opening, hits);
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = beamMat;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                if (R.MoteMat == null || dust <= 0) return;
                Vector3 top = Vector3.zero, bottom = Vector3.zero;
                foreach (var p in opening) top += p / opening.Length;
                foreach (var p in hits) bottom += p / hits.Length;
                var ps = Motes(root, "MoonDust", R.MoteMat, Vector3.Lerp(top, bottom, 0.5f), 0.35f, dust, new Vector3(1f, 2.2f, 1f));
                var m = ps.main;
                m.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.045f);
                m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.85f, 0.9f, 1f, 0.7f), new Color(1f, 1f, 1f, 0.45f));
                var em = ps.emission; em.rateOverTime = dust / 8f;
                var noise = ps.noise; noise.enabled = true; noise.strength = 0.1f; noise.frequency = 0.3f; noise.scrollSpeed = 0.1f;
                var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(-0.03f, 0.03f); vel.y = new ParticleSystem.MinMaxCurve(-0.04f, 0.02f); vel.z = new ParticleSystem.MinMaxCurve(-0.03f, 0.03f);
                ps.Simulate(8f, true, true); ps.Play();
            }
            foreach (var o in RoofHoles)
                Shaft(new[] { new Vector3(o.xMin, RoofY, o.yMin), new Vector3(o.xMax, RoofY, o.yMin), new Vector3(o.xMax, RoofY, o.yMax), new Vector3(o.xMin, RoofY, o.yMax) }, 50);
            float zw = Z1 - WallT / 2f;
            Shaft(new[] { new Vector3(WinX0, WinSill, zw), new Vector3(WinX1, WinSill, zw), new Vector3(WinX1, WinTop, zw), new Vector3(WinX0, WinTop, zw) }, 18);
        }

        /// <summary>光柱：開口的每一條邊沿著光的方向拉到地上，變成幾片斜面（uv.x＝橫向 0..1 用來讓邊緣淡出，uv.y＝0 地面 1 開口）；中間再加兩片對角面，看起來比較有體積。</summary>
        private static Mesh PrismMesh(Vector3[] top, Vector3[] bottom)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            void Quad(Vector3 b0, Vector3 b1, Vector3 t1, Vector3 t0)
            {
                int i0 = v.Count;
                var nn = Vector3.Cross(b1 - b0, t0 - b0).normalized;
                v.Add(b0); v.Add(b1); v.Add(t1); v.Add(t0);
                for (int k = 0; k < 4; k++) n.Add(nn);
                uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(1f, 0f)); uv.Add(new Vector2(1f, 1f)); uv.Add(new Vector2(0f, 1f));
                t.Add(i0); t.Add(i0 + 2); t.Add(i0 + 1); t.Add(i0); t.Add(i0 + 3); t.Add(i0 + 2);
            }
            int m = top.Length;
            for (int i = 0; i < m; i++) { int j = (i + 1) % m; Quad(bottom[i], bottom[j], top[j], top[i]); }
            if (m == 4) { Quad(bottom[0], bottom[2], top[2], top[0]); Quad(bottom[1], bottom[3], top[3], top[1]); }
            var mesh = new Mesh { name = "Shaft" };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>一團飄在空中的小光點（加亮的圓點）。</summary>
        public static ParticleSystem Motes(Transform parent, string name, Material mat, Vector3 pos, float radius, int max, Vector3? scale = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.maxParticles = max; main.simulationSpace = ParticleSystemSimulationSpace.World; main.playOnAwake = true; main.startSpeed = 0f;
            var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = radius; sh.scale = scale ?? Vector3.one;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat; r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            ps.Play();
            return ps;
        }

        /// <summary>一團火苗：上下兩個尖的六角錐（單位大小，每幀縮放），頂點色 alpha 0＝自己發光。</summary>
        private static Transform FlameMesh(Transform parent, Color col, Material mat)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            var bottom = Vector3.zero; var top = Vector3.up;
            for (int k = 0; k < 6; k++)
            {
                float a0 = k / 6f * Mathf.PI * 2f, a1 = (k + 1) / 6f * Mathf.PI * 2f;
                var p0 = new Vector3(Mathf.Cos(a0) * 0.5f, 0.32f, Mathf.Sin(a0) * 0.5f);
                var p1 = new Vector3(Mathf.Cos(a1) * 0.5f, 0.32f, Mathf.Sin(a1) * 0.5f);
                int i0 = v.Count;
                v.Add(bottom); v.Add(p1); v.Add(p0);
                v.Add(p0); v.Add(p1); v.Add(top);
                for (int q = 0; q < 6; q++) c.Add(col);
                t.Add(i0); t.Add(i0 + 1); t.Add(i0 + 2); t.Add(i0 + 3); t.Add(i0 + 4); t.Add(i0 + 5);
            }
            var go = PetGlade.MeshObject(parent, "Flame", v, c, t, mat);
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        /// <summary>石頭（月光下原本的灰色會偏青綠，調暖一點）。</summary>
        private static Transform Rock(string name, Transform root, Vector3 p, float s, float yaw)
        {
            var t = PetCozy.Spawn(name, root, p, s, yaw, true);
            if (t != null)
                foreach (var r in t.GetComponentsInChildren<Renderer>())
                    foreach (var m in r.sharedMaterials)
                        if (m != null && m.HasProperty("_Tint")) m.SetColor("_Tint", new Color(1f, 0.88f, 0.78f));
            return t;
        }

        // ───────── 草：只長在牆根、石板縫、破洞底下（廢墟裡長出來的）─────────
        private static void BuildGrass(Transform root, System.Random rng)
        {
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var cols = new List<Color>(); var tris = new List<int>();
            var gBase = new Color(0.3f, 0.4f, 0.2f); var gTip = new Color(0.56f, 0.66f, 0.32f);
            var lit = new List<Vector3>();
            foreach (var o in RoofHoles) lit.Add(MoonHit(new Vector3(o.center.x, RoofY, o.center.y)));
            for (int tries = 0, tufts = 0; tries < 8000 && tufts < 260; tries++)
            {
                var p = new Vector3(X0 - 0.4f + (float)rng.NextDouble() * (X1 - X0 + 0.8f), 0f, Z0 - 0.4f + (float)rng.NextDouble() * (Z1 - Z0 + 0.8f));
                if (FloorIn(p.x, p.z) < 0.05f) continue;
                float inner = RectIn(p.x, p.z, X0 + 0.3f, X1 - 0.3f, Z0 + 0.3f, Z1 - 0.3f);
                bool outsideWall = RectIn(p.x, p.z, X0 - 0.3f, X1 + 0.3f, Z0 - 0.3f, Z1 + 0.3f) < 0.6f && inner < -0.2f;   // 牆外那一圈岩基
                bool wallFoot = inner > 0f && inner < 0.45f;
                bool underHole = false; foreach (var l in lit) if (PetPhys.FlatDist(p, l) < 0.7f) underHole = true;
                bool onPlat = p.x < PlatX1 + 0.1f && p.z > PlatZ0 - 0.1f;
                bool inKiln = p.x > KX0 - 0.1f && p.x < KX1 + 0.1f && p.z > KZ0 - 0.4f;
                if (onPlat || inKiln || PetPhys.FlatDist(p, PedalPos) < 0.5f || PetPhys.FlatDist(p, TrapPos) < 0.55f) continue;
                if (!(outsideWall || wallFoot || underHole) && rng.NextDouble() > 0.03) continue;
                p.y = Height(p.x, p.z);
                tufts++;
                int blades = 5 + rng.Next(5);
                for (int b = 0; b < blades; b++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                    var side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.017f;
                    var off = new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * 0.3f;
                    float hgt = 0.06f + (float)rng.NextDouble() * 0.11f;   // 使用者的第三人稱：低處看不能擋住單球（直徑 0.28）
                    var bend = new Vector3(side.z, 0f, -side.x) * (1.2f + 2.4f * (float)rng.NextDouble());
                    int i0 = verts.Count;
                    verts.Add(p + off - side); verts.Add(p + off + side); verts.Add(p + off + Vector3.up * hgt + bend);
                    uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(1f, 0f)); uvs.Add(new Vector2(0.5f, 1f));
                    cols.Add(gBase); cols.Add(gBase); cols.Add(Color.Lerp(gTip, gBase, (float)rng.NextDouble() * 0.4f));
                    tris.Add(i0); tris.Add(i0 + 2); tris.Add(i0 + 1);
                }
            }
            var mesh = new Mesh { name = "RuinGrass", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetColors(cols); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject("Grass");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            var sh = Shader.Find("PetProto/CozyGrass");
            mr.sharedMaterial = sh != null ? new Material(sh) { name = "CozyGrass" } : PetArt.GrassMat(gBase, gTip);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
