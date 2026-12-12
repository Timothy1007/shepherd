using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 赤土高原的第一個顏色謎題（原型，使用者 2026-12-12）：褪色的壁畫。
    /// 球滾過顏料坑會沾上顏色（疊著的時候只有最下面那顆碰得到），碰水洗掉。
    /// 走到壁畫的圈圈前按 E 用身體蓋章：顏色＝這一組身上的顏色混在一起，大小＝最下面那顆的大小，蓋完顏料用掉。
    /// 四個圈圈都對了，壁畫上畫的橋就出現在水上，通到小島上的灰色珠子。
    /// </summary>
    public sealed class PetMural
    {
        // ── 位置（南邊對著鏡頭）──
        public static readonly Vector2 ZoneC = new Vector2(0.5f, -13.5f);
        public const float FlatR = 6.5f, ClearR = 7.5f;
        public static readonly Vector3 WallC = new Vector3(0f, 0f, -8.9f);
        public const float WallW = 7.2f, WallH = 2.6f, WallD = 1.2f;
        public static float FaceZ => WallC.z - WallD * 0.5f;
        public static readonly Vector3 IslandC = new Vector3(2f, 0f, -17.6f);
        public const float IslandR = 1.5f, MoatR = 3.0f;

        public enum Mix { None, Red, Yellow, Blue, Orange, Green, Purple, Mud }

        public struct Slot { public float X, Y; public int Size, MinCount; public Mix Want; }
        public static readonly Slot[] Slots =
        {
            new Slot { X = -2.9f, Y = 0.42f, Size = 0, MinCount = 1, Want = Mix.Red },
            new Slot { X = -1.5f, Y = 0.34f, Size = 1, MinCount = 1, Want = Mix.Yellow },
            new Slot { X = -0.2f, Y = 0.27f, Size = 2, MinCount = 1, Want = Mix.Blue },
            new Slot { X = 1.5f, Y = 0.95f, Size = 0, MinCount = 2, Want = Mix.Orange },   // 疊起來才蓋得到、才混得出橙色
        };
        public struct Pit { public Vector3 P; public float R; public PetTrio.Pigment Paint; }
        public static readonly Pit[] Pits =
        {
            new Pit { P = new Vector3(-3.6f, 0f, -12.0f), R = 0.8f, Paint = PetTrio.Pigment.Red },
            new Pit { P = new Vector3(-0.6f, 0f, -12.6f), R = 0.8f, Paint = PetTrio.Pigment.Yellow },
            new Pit { P = new Vector3(2.4f, 0f, -11.8f), R = 0.8f, Paint = PetTrio.Pigment.Blue },
        };
        /// <summary>壁畫旁邊的歌者（長影族・圓潤型；模型還沒做，先借守群者縮小）。</summary>
        public static readonly Vector3 SingerPos = new Vector3(-6.2f, 0f, -14.9f);
        public static readonly Vector3 PuddleC = new Vector3(-2.6f, 0f, -15.0f);
        public const float PuddleR = 1.0f;

        public static float Dist(Vector3 p) => Vector2.Distance(new Vector2(p.x, p.z), ZoneC);
        public static Vector3 SlotWorld(int i) => new Vector3(WallC.x + Slots[i].X, Floor + Slots[i].Y, FaceZ - 0.03f);
        public static Vector3 SlotStand(int i) => new Vector3(WallC.x + Slots[i].X, Floor, FaceZ - 0.4f);
        public static float Floor => PetRedEarth.Height(ZoneC.x, ZoneC.y);
        public static float SlotR(int i) => PetTrio.Radius(Slots[i].Size) * 1.15f;
        public static Vector3 BeadPos => new Vector3(IslandC.x, Floor + 0.5f, IslandC.z);

        public static Color MixColor(Mix m) => m switch
        {
            Mix.Red => PetTrio.PigmentColor(PetTrio.Pigment.Red),
            Mix.Yellow => PetTrio.PigmentColor(PetTrio.Pigment.Yellow),
            Mix.Blue => PetTrio.PigmentColor(PetTrio.Pigment.Blue),
            Mix.Orange => new Color(0.96f, 0.5f, 0.14f),
            Mix.Green => new Color(0.36f, 0.66f, 0.26f),
            Mix.Purple => new Color(0.56f, 0.3f, 0.72f),
            Mix.Mud => new Color(0.42f, 0.33f, 0.28f),
            _ => new Color(0.85f, 0.78f, 0.66f),
        };
        /// <summary>顏料的混法（用一般人直覺的顏料混色，不是光學混色）。</summary>
        public static Mix Combine(bool r, bool y, bool b)
        {
            int n = (r ? 1 : 0) + (y ? 1 : 0) + (b ? 1 : 0);
            if (n == 0) return Mix.None;
            if (n == 3) return Mix.Mud;
            if (n == 1) return r ? Mix.Red : y ? Mix.Yellow : Mix.Blue;
            if (r && y) return Mix.Orange;
            if (y && b) return Mix.Green;
            return Mix.Purple;
        }

        // ───────── 蓋場景 ─────────
        private static Color Hex(int h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);
        private static Color Faded(Color c) { var g = (c.r + c.g + c.b) / 3f; return Color.Lerp(new Color(g, g, g), c, 0.35f) * 0.95f + new Color(0.05f, 0.04f, 0.03f); }

        public static void Build(Transform map, Material mat)
        {
            var root = new GameObject("Mural").transform; root.SetParent(map, false);
            float fy = Floor;
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            var rng = new System.Random(7);

            // ── 岩壁：紅砂岩，一層一層，上面有一點不平 ──
            var wc = new Vector3(WallC.x, fy, WallC.z);
            for (int k = 0; k < 5; k++)
            {
                float y0 = k * WallH / 5f, hh = WallH / 5f + 0.02f;
                float inset = (k % 2) * 0.05f;
                var col = k % 2 == 0 ? Hex(0xA4523A) : Hex(0x8E4632);
                PetGlade.AddBox(v, c, tr, wc + new Vector3(0f, y0 + hh * 0.5f, inset), new Vector3(WallW - k * 0.12f, hh, WallD - inset * 2f), Quaternion.identity, col);
            }
            for (int i = 0; i < 7; i++)   // 上緣的碎石塊
            {
                float x = -WallW * 0.45f + i * WallW * 0.15f + (float)rng.NextDouble() * 0.3f;
                PetGlade.AddBox(v, c, tr, wc + new Vector3(x, WallH + 0.12f, (float)rng.NextDouble() * 0.3f - 0.15f), new Vector3(0.6f + (float)rng.NextDouble() * 0.5f, 0.3f, 0.7f), Quaternion.Euler(0f, (float)rng.NextDouble() * 30f - 15f, (float)rng.NextDouble() * 10f - 5f), Hex(0x9A4C34));
            }
            PetArt.Solid(root, "MuralWall", wc + Vector3.up * WallH * 0.5f, new Vector3(WallW, WallH, WallD));
            // ── 灰泥底：褪色的米黃 ──
            float fz = FaceZ - 0.02f;
            PetGlade.AddBox(v, c, tr, new Vector3(WallC.x - 0.4f, fy + 1.05f, FaceZ), new Vector3(5.6f, 1.75f, 0.02f), Quaternion.identity, Hex(0xD8C2A0));   // 灰泥前面在 FaceZ-0.01，線畫和圈圈都在它前面
            // ── 線畫（褪色）：底下的水波、一座拱橋、兩端各一個長耳朵的人 ──
            var line = Hex(0x6E5646);
            for (int i = 0; i < 26; i++)   // 水波：鋸齒線
            {
                float x = -3.1f + i * 0.2f, y = 0.32f + ((i % 2 == 0) ? 0f : 0.07f);
                float x2 = x + 0.2f, y2 = 0.32f + ((i % 2 == 0) ? 0.07f : 0f);
                Seg(v, c, tr, new Vector3(WallC.x + x, fy + y - 0.12f, fz - 0.025f), new Vector3(WallC.x + x2, fy + y2 - 0.12f, fz - 0.025f), 0.03f, Faded(Hex(0x4A6C9A)));
            }
            Vector3 Arch(float t) => new Vector3(WallC.x + Mathf.Lerp(-2.9f, 1.5f, t), fy + 0.45f + Mathf.Sin(t * Mathf.PI) * 0.75f + (t > 0.85f ? (t - 0.85f) * 3.3f : 0f), fz - 0.025f);
            for (int i = 0; i < 18; i++) Seg(v, c, tr, Arch(i / 18f), Arch((i + 1) / 18f), 0.035f, line);
            for (int i = 0; i < 18; i++) Seg(v, c, tr, Arch(i / 18f) + Vector3.down * 0.16f, Arch((i + 1) / 18f) + Vector3.down * 0.16f, 0.025f, line);
            Figure(v, c, tr, new Vector3(WallC.x - 3.35f, fy + 0.3f, fz - 0.025f), line, 1f);
            Figure(v, c, tr, new Vector3(WallC.x + 2.35f, fy + 0.3f, fz - 0.025f), line, -1f);
            // ── 圈圈：褪色的目標顏色當提示（外圈＋淡淡的底）──
            for (int i = 0; i < Slots.Length; i++)
            {
                var sc = SlotWorld(i); float r = SlotR(i);
                var hint = Faded(MixColor(Slots[i].Want));
                for (int k = 0; k < 20; k++)
                {
                    float a0 = k / 20f * Mathf.PI * 2f, a1 = (k + 1) / 20f * Mathf.PI * 2f;
                    Seg(v, c, tr, sc + new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f) * r, sc + new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f) * r, 0.035f, line);
                }
                DiskXY(v, c, tr, sc + Vector3.back * 0.005f, r * 0.92f, Hex(0xB8AA98));   // 褪成灰的底
                // 圈圈邊上還留著一小塊原本的顏色（「看得出原來是什麼色」）
                if (Slots[i].Want == Mix.Orange)
                {
                    Chip(v, c, tr, sc, r, 215f, MixColor(Mix.Red));
                    Chip(v, c, tr, sc, r, 325f, MixColor(Mix.Yellow));
                    Chip(v, c, tr, sc, r, 270f, MixColor(Mix.Orange), 0.7f);
                    // 圈圈旁邊的小圖：大的紅色在下、中的黃色疊在上面
                    var ic0 = sc + new Vector3(r + 0.38f, -0.42f, -0.006f);
                    float rb = PetTrio.Radius(0) * 0.55f, rm = PetTrio.Radius(1) * 0.55f;
                    DiskXY(v, c, tr, ic0, rb, MixColor(Mix.Red));
                    DiskXY(v, c, tr, ic0 + new Vector3(0f, rb + rm - 0.01f, -0.002f), rm, MixColor(Mix.Yellow));
                    Seg(v, c, tr, ic0 + new Vector3(-0.2f, -rb - 0.04f, 0f), ic0 + new Vector3(0.2f, -rb - 0.04f, 0f), 0.025f, line);
                }
                else Chip(v, c, tr, sc, r, 250f, MixColor(Slots[i].Want));
            }

            // ── 歌者：站在壁畫西邊，看著壁畫 ──
            var sp = new Vector3(SingerPos.x, fy, SingerPos.z);
            PetCozy.Spawn("LongShadowGuard", root, sp, 0.85f, 170f);   // yaw 0 臉朝 +Z；170＝大致朝南，對著鏡頭
            PetArt.SolidCylinder(root, "SingerCol", sp, 0.5f, 2.2f);
            // ── 顏料坑：凹下去的濕泥，旁邊堆著顏料的來源 ──
            foreach (var pit in Pits)
            {
                var p = new Vector3(pit.P.x, fy, pit.P.z); var col = PetTrio.PigmentColor(pit.Paint);
                DiskUp(v, c, tr, p + Vector3.up * 0.015f, pit.R + 0.18f, Color.Lerp(col, Hex(0x6A4030), 0.55f), 14, rng);
                DiskUp(v, c, tr, p + Vector3.up * 0.03f, pit.R, col * 0.92f, 14, rng);
                Source(v, c, tr, p, pit, rng);
                for (int k = 0; k < 5; k++)   // 小泥球
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                    var q = p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (pit.R + 0.25f + (float)rng.NextDouble() * 0.2f);
                    PetGlade.AddBox(v, c, tr, q + Vector3.up * 0.06f, Vector3.one * (0.1f + (float)rng.NextDouble() * 0.08f), Quaternion.Euler(0f, a * 50f, 20f), col);
                }
            }
            // ── 洗掉顏色的水窪（淺）──
            DiskUp(v, c, tr, new Vector3(PuddleC.x, fy + 0.012f, PuddleC.z), PuddleR + 0.2f, Hex(0x7A5444), 16, rng);
            DiskUp(v, c, tr, new Vector3(PuddleC.x, fy + 0.025f, PuddleC.z), PuddleR, Hex(0x8FB6C8), 16, rng);

            // ── 孤岩和四周的地裂（赤土乾裂出來的深溝，掉不下去：邊上有看不見的牆）──
            var ic = new Vector3(IslandC.x, fy, IslandC.z);
            const float deep = 2.4f;
            Wall(v, c, tr, ic, MoatR, 0.02f, -deep, true, rng);          // 外側的崖壁（往內看）
            Wall(v, c, tr, ic, IslandR, 0.14f, -deep, false, rng);        // 孤岩的側面（往外看）
            RingFlat(v, c, tr, ic + Vector3.up * -deep, IslandR, MoatR, Hex(0x2A1812));   // 溝底很暗
            RingFlat(v, c, tr, ic + Vector3.up * 0.03f, MoatR - 0.08f, MoatR + 0.35f, Hex(0x9A4A32), rng);   // 外緣的裂口
            for (int k = 0; k < 3; k++)   // 孤岩頂：疊起來的扁石
            {
                float r = IslandR + 0.05f - k * 0.25f;
                DiskUp(v, c, tr, ic + Vector3.up * (0.04f + k * 0.035f), r, k % 2 == 0 ? Hex(0xB06A48) : Hex(0x9A5A3E), 18, null, 0.06f);
            }
            PetGlade.AddBox(v, c, tr, ic + Vector3.up * 0.25f, new Vector3(0.36f, 0.22f, 0.36f), Quaternion.Euler(0f, 20f, 0f), Hex(0x8A7060));   // 放珠子的小台
            const int ringN = 22;
            for (int k = 0; k < ringN; k++)
            {
                float a = (k + 0.5f) / ringN * 360f;
                if (Mathf.Abs(Mathf.DeltaAngle(a, 90f)) < 14f) continue;   // 北邊留給橋
                var p = ic + Quaternion.Euler(0f, -a, 0f) * Vector3.right * (MoatR + 0.05f);
                PetArt.Solid(root, "MoatWall", p + Vector3.up * 0.8f, new Vector3(0.25f, 1.6f, 2f * Mathf.PI * MoatR / ringN + 0.1f), -a);
            }
            for (int k = 0; k < ringN; k++)   // 孤岩邊上也圍一圈（橋的地方留開）
            {
                float a = (k + 0.5f) / ringN * 360f;
                if (Mathf.Abs(Mathf.DeltaAngle(a, 90f)) < 22f) continue;
                var p = ic + Quaternion.Euler(0f, -a, 0f) * Vector3.right * (IslandR + 0.02f);
                PetArt.Solid(root, "IslandEdge", p + Vector3.up * 0.8f, new Vector3(0.2f, 1.6f, 2f * Mathf.PI * IslandR / ringN + 0.08f), -a);
            }
            PetArt.Solid(root, "MoatGate", ic + new Vector3(0f, 0.8f, MoatR + 0.05f), new Vector3(1.4f, 1.6f, 0.25f));
            PetGlade.MeshObject(root, "MuralStatic", v, ForceOpaque(c), tr, mat).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            v.Clear(); c.Clear(); tr.Clear();

            // ── 會變的部分：每個圈圈的顏色、橋、珠子 ──
            for (int i = 0; i < Slots.Length; i++)
            {
                DiskXY(v, c, tr, SlotWorld(i) + Vector3.back * 0.012f, SlotR(i) * 0.9f, Color.white);
                var go = PetGlade.MeshObject(root, "MuralFill" + i, v, ForceOpaque(c), tr, PetCozy.NewMaterial("MuralFill" + i));
                go.SetActive(false);
                v.Clear(); c.Clear(); tr.Clear();
            }
            // 橋：從島往北跨過水（木板＋兩邊的繩欄），長出來的時候從島那頭往外伸
            var bridge = new GameObject("MuralBridge").transform; bridge.SetParent(root, false);
            bridge.position = ic + new Vector3(0f, 0f, IslandR - 0.2f);
            float len = MoatR - IslandR + 0.7f;
            for (int k = 0; k < 7; k++)
            {
                float z = (k + 0.5f) / 7f * len;
                var col = k % 2 == 0 ? Hex(0xE08A3A) : Hex(0xD06A2C);   // 畫出來的橋：壁畫上的橙色
                PetGlade.AddBox(v, c, tr, new Vector3(0f, 0.06f + Mathf.Sin(z / len * Mathf.PI) * 0.1f, z), new Vector3(1.1f, 0.07f, len / 7f - 0.04f), Quaternion.identity, col);
            }
            foreach (var sx in new[] { -0.6f, 0.6f })
            {
                for (int k = 0; k <= 3; k++) PetGlade.AddBox(v, c, tr, new Vector3(sx, 0.25f, k / 3f * len), new Vector3(0.07f, 0.45f, 0.07f), Quaternion.identity, Hex(0x7A5A3E));
                PetGlade.AddBox(v, c, tr, new Vector3(sx, 0.42f, len * 0.5f), new Vector3(0.05f, 0.05f, len + 0.1f), Quaternion.identity, Hex(0xC9A877));
            }
            PetGlade.MeshObject(bridge, "BridgeMesh", v, ForceOpaque(c), tr, mat);
            // 溝是真的挖空的：橋面要有碰撞才走得過去（兩邊欄杆也擋一下）
            var deck = PetArt.Solid(bridge, "BridgeDeck", bridge.position + new Vector3(0f, -0.1f, len * 0.5f), new Vector3(1.1f, 0.3f, len + 0.4f));
            PetArt.Solid(bridge, "BridgeRailL", bridge.position + new Vector3(-0.62f, 0.4f, len * 0.5f), new Vector3(0.08f, 0.8f, len));
            PetArt.Solid(bridge, "BridgeRailR", bridge.position + new Vector3(0.62f, 0.4f, len * 0.5f), new Vector3(0.08f, 0.8f, len));
            v.Clear(); c.Clear(); tr.Clear();
            bridge.gameObject.SetActive(false);
            // 珠子：灰灰的（顏色還沒回來）
            var bead = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bead.name = "MuralBead"; bead.transform.SetParent(root, false);
            bead.transform.position = BeadPos; bead.transform.localScale = Vector3.one * 0.18f;
            Object.DestroyImmediate(bead.GetComponent<Collider>());
            var bm = PetCozy.NewMaterial("MuralBead");
            if (bm != null) { bm.SetColor("_Tint", new Color(0.62f, 0.6f, 0.6f)); bead.GetComponent<MeshRenderer>().sharedMaterial = bm; }
        }

        /// <summary>顏料是從哪裡來的：紅坑旁邊是挖開的紅土堆、黃坑旁邊是黃花叢、藍坑旁邊是藍色的礦石。</summary>
        private static void Source(List<Vector3> v, List<Color> c, List<int> tr, Vector3 p, Pit pit, System.Random rng)
        {
            var back = p + new Vector3(0.35f, 0f, pit.R + 0.35f);
            switch (pit.Paint)
            {
                case PetTrio.Pigment.Red:
                    for (int k = 0; k < 4; k++) PetGlade.AddBox(v, c, tr, back + new Vector3(k * 0.22f - 0.3f, 0.12f + (k % 2) * 0.08f, (float)rng.NextDouble() * 0.2f), new Vector3(0.34f, 0.26f + (k % 2) * 0.16f, 0.3f), Quaternion.Euler(0f, k * 25f, 8f), Hex(0xB8402A));
                    break;
                case PetTrio.Pigment.Yellow:
                    for (int k = 0; k < 9; k++)
                    {
                        var q = back + new Vector3((float)rng.NextDouble() * 0.9f - 0.45f, 0f, (float)rng.NextDouble() * 0.4f - 0.2f);
                        PetGlade.AddBox(v, c, tr, q + Vector3.up * 0.12f, new Vector3(0.025f, 0.24f, 0.025f), Quaternion.identity, Hex(0x6E7A30));
                        PetGlade.AddBox(v, c, tr, q + Vector3.up * 0.27f, new Vector3(0.11f, 0.06f, 0.11f), Quaternion.Euler(0f, k * 30f, 0f), Hex(0xF2C41E));
                    }
                    break;
                case PetTrio.Pigment.Blue:
                    for (int k = 0; k < 3; k++) PetGlade.AddBox(v, c, tr, back + new Vector3(k * 0.3f - 0.3f, 0.14f + k * 0.04f, 0f), new Vector3(0.22f, 0.3f + k * 0.08f, 0.22f), Quaternion.Euler(12f, k * 40f, 10f), Hex(0x3C6CC8));
                    break;
            }
        }

        /// <summary>圈圈邊上殘留的一小塊顏色（月牙形）。</summary>
        private static void Chip(List<Vector3> v, List<Color> c, List<int> tr, Vector3 sc, float r, float deg, Color col, float size = 1f)
        {
            var d = Quaternion.Euler(0f, 0f, deg) * Vector3.right;
            DiskXY(v, c, tr, sc + d * r * 0.62f + Vector3.back * 0.008f, r * 0.34f * size, col);
            DiskXY(v, c, tr, sc + d * r * 0.42f + Vector3.back * 0.008f, r * 0.22f * size, col);
        }

        private static List<Color> ForceOpaque(List<Color> c) { for (int i = 0; i < c.Count; i++) { var k = c[i]; k.a = 1f; c[i] = k; } return c; }

        private static void Seg(List<Vector3> v, List<Color> c, List<int> tr, Vector3 a, Vector3 b, float w, Color col)
        {
            var d = b - a; if (d.sqrMagnitude < 1e-6f) return;
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            PetGlade.AddBox(v, c, tr, (a + b) * 0.5f, new Vector3(d.magnitude + w * 0.6f, w, 0.012f), Quaternion.Euler(0f, 0f, ang), col);
        }
        private static void Figure(List<Vector3> v, List<Color> c, List<int> tr, Vector3 foot, Color col, float face)
        {
            // 簡單的長影族：長長的身體、長脖子、兩片大耳朵，手伸向橋
            Seg(v, c, tr, foot, foot + new Vector3(0.05f * face, 0.55f, 0f), 0.05f, col);
            Seg(v, c, tr, foot + new Vector3(0.05f * face, 0.55f, 0f), foot + new Vector3(0.12f * face, 1.05f, 0f), 0.035f, col);
            DiskXY(v, c, tr, foot + new Vector3(0.14f * face, 1.12f, -0.004f), 0.08f, col);
            Seg(v, c, tr, foot + new Vector3(0.1f * face, 1.18f, 0f), foot + new Vector3(-0.25f * face, 1.38f, 0f), 0.06f, Color.Lerp(col, Hex(0xC9703A), 0.4f));
            Seg(v, c, tr, foot + new Vector3(0.18f * face, 1.18f, 0f), foot + new Vector3(0.5f * face, 1.36f, 0f), 0.06f, Color.Lerp(col, Hex(0xC9703A), 0.4f));
            Seg(v, c, tr, foot + new Vector3(0.06f * face, 0.85f, 0f), foot + new Vector3(0.42f * face, 0.6f, 0f), 0.03f, col);
        }
        private static void DiskXY(List<Vector3> v, List<Color> c, List<int> tr, Vector3 ctr, float r, Color col)
        {
            int i0 = v.Count; v.Add(ctr); c.Add(col);
            const int n = 18;
            for (int k = 0; k < n; k++) { float a = k / (float)n * Mathf.PI * 2f; v.Add(ctr + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * r); c.Add(col); }
            for (int k = 0; k < n; k++) { tr.Add(i0); tr.Add(i0 + 1 + (k + 1) % n); tr.Add(i0 + 1 + k); }   // 面向 -Z（鏡頭那邊）
        }
        private static void DiskUp(List<Vector3> v, List<Color> c, List<int> tr, Vector3 ctr, float r, Color col, int n, System.Random rng, float thick = 0f)
        {
            int i0 = v.Count; v.Add(ctr); c.Add(col);
            var rim = new float[n];
            for (int k = 0; k < n; k++) rim[k] = r * (rng != null ? 0.88f + (float)rng.NextDouble() * 0.2f : 1f);
            for (int k = 0; k < n; k++) { float a = k / (float)n * Mathf.PI * 2f; v.Add(ctr + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * rim[k]); c.Add(col); }
            for (int k = 0; k < n; k++) { tr.Add(i0); tr.Add(i0 + 1 + (k + 1) % n); tr.Add(i0 + 1 + k); }
            if (thick <= 0f) return;
            int j0 = v.Count; var side = col * 0.8f;
            for (int k = 0; k < n; k++) { float a = k / (float)n * Mathf.PI * 2f; var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * rim[k]; v.Add(ctr + o); c.Add(side); v.Add(ctr + o + Vector3.down * thick); c.Add(side); }
            for (int k = 0; k < n; k++) { int a = j0 + k * 2, b = j0 + ((k + 1) % n) * 2; tr.Add(a); tr.Add(b); tr.Add(b + 1); tr.Add(a); tr.Add(b + 1); tr.Add(a + 1); }
        }
        private static void Wall(List<Vector3> v, List<Color> c, List<int> tr, Vector3 ctr, float r, float top, float bottom, bool inward, System.Random rng)
        {
            const int n = 40, rows = 6;
            int i0 = v.Count;
            for (int y = 0; y <= rows; y++)
            {
                float h = Mathf.Lerp(top, bottom, y / (float)rows);
                var col = y % 2 == 0 ? Hex(0x8E4632) : Hex(0xA4523A);
                col = Color.Lerp(col, Hex(0x2A1812), y / (float)rows * 0.8f);
                for (int k = 0; k < n; k++)
                {
                    float a = k / (float)n * Mathf.PI * 2f;
                    float jit = 1f + (Mathf.PerlinNoise(k * 0.7f, y * 0.9f + r) - 0.5f) * 0.12f;
                    v.Add(ctr + new Vector3(Mathf.Cos(a) * r * jit, h, Mathf.Sin(a) * r * jit)); c.Add(col);
                }
            }
            for (int y = 0; y < rows; y++)
                for (int k = 0; k < n; k++)
                {
                    int a = i0 + y * n + k, b = i0 + y * n + (k + 1) % n, a2 = a + n, b2 = b + n;
                    if (inward) { tr.Add(a); tr.Add(a2); tr.Add(b); tr.Add(b); tr.Add(a2); tr.Add(b2); }
                    else { tr.Add(a); tr.Add(b); tr.Add(a2); tr.Add(b); tr.Add(b2); tr.Add(a2); }
                }
        }
        private static void RingFlat(List<Vector3> v, List<Color> c, List<int> tr, Vector3 ctr, float r0, float r1, Color col, System.Random rng = null)
        {
            const int n = 40; int i0 = v.Count;
            for (int k = 0; k < n; k++)
            {
                float a = k / (float)n * Mathf.PI * 2f; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float o = rng != null ? (float)rng.NextDouble() * 0.15f : 0f;
                v.Add(ctr + d * r0); c.Add(col); v.Add(ctr + d * (r1 + o)); c.Add(col);
            }
            for (int k = 0; k < n; k++) { int a = i0 + k * 2, b = i0 + ((k + 1) % n) * 2; tr.Add(a); tr.Add(b + 1); tr.Add(b); tr.Add(a); tr.Add(a + 1); tr.Add(b + 1); }
        }
        private static void RingUp(List<Vector3> v, List<Color> c, List<int> tr, Vector3 ctr, float r, float w, Color col)
        {
            const int n = 28; int i0 = v.Count;
            for (int k = 0; k < n; k++) { float a = k / (float)n * Mathf.PI * 2f; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); v.Add(ctr + d * (r - w)); c.Add(col); v.Add(ctr + d * (r + w)); c.Add(col); }
            for (int k = 0; k < n; k++) { int a = i0 + k * 2, b = i0 + ((k + 1) % n) * 2; tr.Add(a); tr.Add(b + 1); tr.Add(b); tr.Add(a); tr.Add(a + 1); tr.Add(b + 1); }
        }

        // ───────── 遊戲中 ─────────
        public readonly Mix[] Stamped = new Mix[Slots.Length];
        public bool Solved { get; private set; }
        public bool BeadTaken { get; private set; }
        private Renderer[] fills; private Transform bridge; private Collider gate; private GameObject bead;
        private float bridgeT = -1f;

        public static PetMural Attach(Transform map)
        {
            var r = map != null ? map.Find("Mural") : null;
            if (r == null) return null;
            var m = new PetMural { fills = new Renderer[Slots.Length] };
            for (int i = 0; i < Slots.Length; i++) { var f = r.Find("MuralFill" + i); if (f != null) m.fills[i] = f.GetComponent<Renderer>(); }
            m.bridge = r.Find("MuralBridge");
            var g = r.Find("MoatGate"); if (g != null) m.gate = g.GetComponent<Collider>();
            var b = r.Find("MuralBead"); if (b != null) m.bead = b.gameObject;
            return m;
        }

        /// <summary>這一組身上的顏色混起來。</summary>
        public static Mix GroupMix(PetTrio trio, PetTrio.Group g)
        {
            bool r = false, y = false, b = false;
            foreach (var i in g.M) { var p = trio.PaintOf(i); r |= p == PetTrio.Pigment.Red; y |= p == PetTrio.Pigment.Yellow; b |= p == PetTrio.Pigment.Blue; }
            return Combine(r, y, b);
        }

        /// <summary>蓋章。回傳要說的話（null＝蓋對了）。</summary>
        public string Stamp(int i, PetTrio trio)
        {
            var g = trio.Active; var s = Slots[i];
            var mix = GroupMix(trio, g);
            if (mix == Mix.None) return "身上沒有顏色……去顏料坑滾一下。";
            if (g.M.Count < s.MinCount) return "太高了，搆不到……（要疊起來）";
            if (PetTrio.Bottom(g) != s.Size) return s.Size < PetTrio.Bottom(g) ? "這個圈圈比較大……" : "這個圈圈比較小……";
            Stamped[i] = mix;
            foreach (var k in g.M) trio.SetPaint(k, PetTrio.Pigment.None);   // 顏料印到牆上了
            if (fills[i] != null)
            {
                fills[i].gameObject.SetActive(true);
                fills[i].sharedMaterial.SetColor("_Tint", MixColor(mix));
            }
            if (mix != s.Want) return "顏色好像不對……（再蓋一次可以蓋掉）";
            bool all = true;
            for (int k = 0; k < Slots.Length; k++) all &= Stamped[k] == Slots[k].Want;
            if (all && !Solved) { Solved = true; bridgeT = 0f; if (bridge != null) bridge.gameObject.SetActive(true); if (gate != null) gate.enabled = false; }
            return null;
        }

        public void TakeBead() { BeadTaken = true; if (bead != null) bead.SetActive(false); }

        public void Step(float dt)
        {
            if (bridgeT >= 0f && bridgeT < 1f && bridge != null)
            {
                bridgeT = Mathf.Min(1f, bridgeT + dt / 1.6f);
                float k = Mathf.SmoothStep(0f, 1f, bridgeT);
                bridge.localScale = new Vector3(1f, Mathf.Max(0.05f, k), Mathf.Max(0.02f, k));
            }
            if (bead != null && bead.activeSelf) bead.transform.position = BeadPos + Vector3.up * (Mathf.Sin(Time.realtimeSinceStartup * 2f) * 0.04f);
        }
    }
}
