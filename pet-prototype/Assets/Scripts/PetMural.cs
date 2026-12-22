using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 赤土高原的第一個顏色謎題（原型，使用者 2026-12-12）：褪色的壁畫。
    /// 球滾過顏料坑會沾上顏色（疊著的時候只有最下面那顆碰得到），碰水洗掉。
    /// 走到壁畫的圈圈前按 E 用身體蓋章：顏色＝這一組身上的顏色混在一起，大小＝最下面那顆的大小，蓋完顏料用掉。
    /// 四個圈圈都對了，向歌者領取灰色珠子。
    /// </summary>
    public sealed class PetMural
    {
        // 西南面朝向高原鏡頭。玩法、渲染與碰撞共用這組座標。
        public static Vector2 ZoneC => PetRedEarth.WestV42 ? PetRedEarth.V42ZoneC : new Vector2(1.2f, -13.6f);   // V4.2 灰盒搬到長崖上的壁畫谷底
        // V4.3 灰盒：轉過最後一個彎、進到半徑 7 m 才推近，走出 9 m 才復位（往坡道或折返都不會一進一出）
        public static float FlatR => PetRedEarth.WestV43 ? 7f : 6.5f;
        public static float ClearR => PetRedEarth.WestV43 ? 9f : 7.5f;
        /// <summary>壁畫中心（靠著谷北岩台）。壁畫在自己的座標裡是「畫面朝 -Z」，轉 WallYaw 以後朝西南。</summary>
        public static Vector3 WallC => PetRedEarth.WestV42 ? PetRedEarth.V42WallC : new Vector3(3.4f, 0f, -11.4f);
        /// <summary>V4.3 灰盒整組繞廣場中心轉 −30°，正面朝西南偏南（配合谷裡鏡頭從 45° 轉到 15°）。</summary>
        public static float WallYaw => PetRedEarth.WestV43 ? 15f : 45f;
        public const float WallW = 7.2f, WallH = 2.6f, WallD = 1.2f;
        public const float FaceL = -WallD * 0.5f;
        public static Quaternion WallRot => Quaternion.Euler(0f, WallYaw, 0f);
        /// <summary>畫面朝外的方向（世界座標）。</summary>
        public static Vector3 WallOut => WallRot * Vector3.back;
        public static Vector3 ToWorld(Vector3 l) => new Vector3(WallC.x, 0f, WallC.z) + WallRot * l;
        public static Vector3 ToLocal(Vector3 w) => Quaternion.Inverse(WallRot) * (w - new Vector3(WallC.x, 0f, WallC.z));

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
        /// <summary>顏料坑散在谷裡不同的地方，各有各的來源：紅＝山脊腳下挖開的紅土、黃＝南邊的黃花叢、藍＝東南角的藍礦石。</summary>
        public static Pit[] Pits => PetRedEarth.WestV42 ? V42Pits : BasePits;
        private static readonly Pit[] V42Pits =
        {
            new Pit { P = PetRedEarth.V42PitRed, R = 0.8f, Paint = PetTrio.Pigment.Red },
            new Pit { P = PetRedEarth.V42PitYellow, R = 0.8f, Paint = PetTrio.Pigment.Yellow },
            new Pit { P = PetRedEarth.V42PitBlue, R = 0.8f, Paint = PetTrio.Pigment.Blue },
        };
        private static readonly Pit[] BasePits =
        {
            new Pit { P = new Vector3(-1.75f, 0f, -11.85f), R = 0.8f, Paint = PetTrio.Pigment.Red },
            new Pit { P = new Vector3(-1.15f, 0f, -16.8f), R = 0.8f, Paint = PetTrio.Pigment.Yellow },
            new Pit { P = new Vector3(2.85f, 0f, -16.85f), R = 0.8f, Paint = PetTrio.Pigment.Blue },
        };
        // Ground interaction point just beyond the leftmost stamp.
        public static Vector3 SingerPos => ToWorld(new Vector3(-4.1f, Floor, -1.12f));
        public static Vector3 SingerFeet => ToWorld(new Vector3(-2.28f, PetGame.PaintedPreview ? 3.32f : Floor + WallH + .28f, -.32f));
        /// <summary>洗掉顏色的小水窪：河岸旁的泉水。</summary>
        public static Vector3 PuddleC => PetRedEarth.WestV42 ? PetRedEarth.V42Puddle : new Vector3(4.61f, 0f, -15.67f);
        public const float PuddleR = .76f;
        public static Vector3 Hearth => PetRedEarth.WestV42 ? PetRedEarth.V42Hearth : new Vector3(-.14f, 0, -14.63f);

        public static float Dist(Vector3 p) => Vector2.Distance(new Vector2(p.x, p.z), ZoneC);
        static Vector3 SlotLocal(int i) => new Vector3(Slots[i].X, Floor + Slots[i].Y, FaceL - (PetGame.PaintedPreview ? .14f : .03f));
        public static Vector3 SlotWorld(int i) => ToWorld(SlotLocal(i));
        public static Vector3 SlotStand(int i) => ToWorld(new Vector3(Slots[i].X, Floor, FaceL - 0.4f));
        public static float Floor => PetRedEarth.Height(ZoneC.x, ZoneC.y);
        public static float SlotR(int i) => PetTrio.Radius(Slots[i].Size) * 1.15f;
        /// <summary>壁畫前面、顏料坑、水窪、歌者腳下：不長草、不放東西。</summary>
        public static bool Busy(Vector3 p)
        {
            var l = ToLocal(p);
            if (Mathf.Abs(l.x) < WallW * 0.5f + 1f && l.z > FaceL - 2.6f && l.z < -FaceL + 0.6f) return true;
            foreach (var pit in Pits) if (PetPhys.FlatDist(p, pit.P) < pit.R + 0.45f) return true;
            // 只比平面距離，不用 SingerPos（它會算一次地形高度；種草時每一棵都問一次，進高原會多卡零點幾秒）。
            var singerFlat = ToWorld(new Vector3(-4.1f, 0f, -1.12f));
            return PetPhys.FlatDist(p, Hearth) < 1.1f || PetPhys.FlatDist(p, PuddleC) < PuddleR + 0.45f || PetPhys.FlatDist(p, singerFlat) < 1.2f;
        }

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

            // ── 岩壁（先在壁畫自己的座標裡蓋，畫面朝 -Z，最後整塊轉到世界）──
            var wc = new Vector3(0f, fy, 0f);
            ValleyArt.BuildCliff(root, v, c, tr);
            // ── 灰泥底：褪色的米黃 ──
            int plaster = c.Count;
            float fz = FaceL - 0.02f;
            PetGlade.AddBox(v, c, tr, new Vector3(-0.4f, fy + 1.05f, FaceL), new Vector3(5.6f, 1.75f, 0.02f), Quaternion.identity, Hex(0xD8C2A0));
            // ── 線畫（褪色）：底下的水波、一座拱橋、兩端各一個長耳朵的人 ──
            var line = Hex(0x6E5646);
            for (int i = 0; i < 26; i++)   // 水波：鋸齒線
            {
                float x = -3.1f + i * 0.2f, y = 0.32f + ((i % 2 == 0) ? 0f : 0.07f);
                float x2 = x + 0.2f, y2 = 0.32f + ((i % 2 == 0) ? 0.07f : 0f);
                Seg(v, c, tr, new Vector3(x, fy + y - 0.12f, fz - 0.025f), new Vector3(x2, fy + y2 - 0.12f, fz - 0.025f), 0.03f, Faded(Hex(0x4A6C9A)));
            }
            Vector3 Arch(float t) => new Vector3(Mathf.Lerp(-2.9f, 1.5f, t), fy + 0.45f + Mathf.Sin(t * Mathf.PI) * 0.75f + (t > 0.85f ? (t - 0.85f) * 3.3f : 0f), fz - 0.025f);
            for (int i = 0; i < 18; i++) Seg(v, c, tr, Arch(i / 18f), Arch((i + 1) / 18f), 0.035f, line);
            for (int i = 0; i < 18; i++) Seg(v, c, tr, Arch(i / 18f) + Vector3.down * 0.16f, Arch((i + 1) / 18f) + Vector3.down * 0.16f, 0.025f, line);
            Figure(v, c, tr, new Vector3(-3.35f, fy + 0.3f, fz - 0.025f), line, 1f);
            Figure(v, c, tr, new Vector3(2.35f, fy + 0.3f, fz - 0.025f), line, -1f);
            // A sun and a broken ochre border tie the old bridge to the plateau study.
            var sun = new Vector3(-.65f, fy+1.61f, fz-.03f);
            var rust = Hex(0xAF5234);
            DiskXY(v,c,tr,sun,.155f,rust);
            for(int ray=0;ray<12;ray++)
            {
                float angle=ray*Mathf.PI/6f;
                var dir=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);
                Seg(v,c,tr,sun+dir*.19f,sun+dir*.26f,.032f,rust);
            }
            for(int j=-12;j<=12;j++)
            {
                if(Mathf.Abs(j)<2) continue;
                var mid=new Vector3(-.65f+j*.194f,fy+1.79f,fz-.01f);
                PetGlade.AddBox(v,c,tr,mid,new Vector3(.063f,.063f,.009f),Quaternion.Euler(0,0,45),rust);
            }
            // Replace the illustration, retaining the interactive slots and collision.
            if (PetGame.PaintedPreview) { v.Clear(); c.Clear(); tr.Clear(); plaster=0; }
            // ── 圈圈：褪色的目標顏色當提示（外圈＋淡淡的底）──
            for (int i = 0; i < Slots.Length; i++)
            {
                var sc = SlotLocal(i); float r = SlotR(i);
                var hint = Faded(MixColor(Slots[i].Want));
                for (int k = 0; k < 20; k++)
                {
                    float a0 = k / 20f * Mathf.PI * 2f, a1 = (k + 1) / 20f * Mathf.PI * 2f;
                    Seg(v, c, tr, sc + new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f) * r, sc + new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f) * r, 0.035f, line);
                }
                DiskXY(v, c, tr, sc + Vector3.back * 0.005f, r * 0.92f, Hex(0xB8AA98));   // 褪成灰的底
                if (Slots[i].Want == Mix.Orange)
                {
                    Chip(v, c, tr, sc, r, 215f, MixColor(Mix.Red));
                    Chip(v, c, tr, sc, r, 325f, MixColor(Mix.Yellow));
                    Chip(v, c, tr, sc, r, 270f, MixColor(Mix.Orange), 0.7f);
                    var ic0 = sc + new Vector3(r + 0.38f, -0.42f, -0.006f);
                    float rb = PetTrio.Radius(0) * 0.55f, rm = PetTrio.Radius(1) * 0.55f;
                    DiskXY(v, c, tr, ic0, rb, MixColor(Mix.Red));
                    DiskXY(v, c, tr, ic0 + new Vector3(0f, rb + rm - 0.01f, -0.002f), rm, MixColor(Mix.Yellow));
                    Seg(v, c, tr, ic0 + new Vector3(-0.2f, -rb - 0.04f, 0f), ic0 + new Vector3(0.2f, -rb - 0.04f, 0f), 0.025f, line);
                }
                else Chip(v, c, tr, sc, r, 250f, MixColor(Slots[i].Want));
            }
            int paintEnd=c.Count;
            for (int i = 0; i < v.Count; i++) v[i] = ToWorld(v[i]);   // 轉到岩台、畫面朝西南
            PetArt.Solid(root, "MuralWall", ToWorld(wc + Vector3.up * WallH * 0.5f), new Vector3(WallW, WallH, WallD), WallYaw);

            var singer = PetCozy.Spawn(PetRedEarth.WestV44 ? "Sunruff" : "WindSinger", root, SingerFeet, 1f,
                WallYaw + (PetRedEarth.WestV44 ? 207f : 180f));
            if (singer != null) singer.gameObject.AddComponent<WindSinger>();
            // ── 顏料坑：不規則的一小灘濕顏料，外面一圈被踩濕的深色泥，旁邊是顏料的來源 ──
            foreach (var pit in Pits)
            {
                var p = new Vector3(pit.P.x, fy, pit.P.z); var col = PetTrio.PigmentColor(pit.Paint);
                DiskUp(v, c, tr, p + Vector3.up * 0.012f, pit.R + 0.28f, Color.Lerp(col, Hex(0x5A3426), 0.72f), 11, rng);
                DiskUp(v, c, tr, p + Vector3.up * 0.022f, pit.R * 0.95f, Color.Lerp(col, Hex(0x5A3426), 0.35f), 9, rng);
                DiskUp(v, c, tr, p + new Vector3(0.12f, 0.03f, -0.08f), pit.R * 0.62f, col * 0.95f, 8, rng);
                Source(v, c, tr, p, pit, rng);
                var source = p + new Vector3(.35f, 0, pit.R + .35f);
                if (pit.Paint == PetTrio.Pigment.Red)
                    PetArt.Solid(root, "Ochre bank", source + new Vector3(.03f,.2f,.1f), new Vector3(.99f,.41f,.4f));
                else if (pit.Paint == PetTrio.Pigment.Blue)
                    PetArt.Solid(root, "Azurite", source + Vector3.up*.21f, new Vector3(.84f,.43f,.25f));
                else
                    PetArt.Solid(root, "Flower bed", source + Vector3.up*.09f, new Vector3(.82f,.18f,.33f));
                for (int k = 0; k < 4; k++)   // 濺出來的小點
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                    var q = p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (pit.R + 0.35f + (float)rng.NextDouble() * 0.35f);
                    DiskUp(v, c, tr, q + Vector3.up * 0.018f, 0.08f + (float)rng.NextDouble() * 0.07f, col * 0.9f, 6, rng);
                }
            }
            // ── 洗掉顏色的水窪：河岸旁的泉水，旁邊長著蘆葦 ──
            DiskUp(v, c, tr, new Vector3(PuddleC.x, fy + 0.012f, PuddleC.z), PuddleR + 0.3f, Hex(0x6A4434), 13, rng);
            DiskUp(v, c, tr, new Vector3(PuddleC.x, fy + 0.025f, PuddleC.z), PuddleR, Hex(0x6E8E98), 12, rng);
            Reeds(v, c, tr, new Vector3(PuddleC.x - 0.7f, fy, PuddleC.z + 0.6f), 7, rng);
            Reeds(v, c, tr, new Vector3(PuddleC.x + 0.5f, fy, PuddleC.z - 0.85f), 4, rng);
            // CozyToon uses 1-alpha as fill light. Keep hints legible under moving shadows.
            ForceOpaque(c);
            for (int i=plaster; i<c.Count; ++i)
            {
                var tint=c[i];
                tint.a=i<paintEnd ? .78f : .70f;
                c[i]=tint;
            }
            PetGlade.MeshObject(root, "MuralStatic", v, c, tr, mat).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            v.Clear(); c.Clear(); tr.Clear();

            // ── 會變的部分：每個圈圈的顏色 ──
            for (int i = 0; i < Slots.Length; i++)
            {
                DiskXY(v, c, tr, SlotLocal(i) + Vector3.back * 0.012f, SlotR(i) * 0.9f, Color.white);
                for (int k = 0; k < v.Count; k++) v[k] = ToWorld(v[k]);
                var go = PetGlade.MeshObject(root, "MuralFill" + i, v, ForceOpaque(c), tr, PetCozy.NewMaterial("MuralFill" + i));
                go.SetActive(false);
                v.Clear(); c.Clear(); tr.Clear();
            }
        }

        /// <summary>一叢黃花（細莖＋小花頭）。</summary>
        public static void Flowers(List<Vector3> v, List<Color> c, List<int> tr, Vector3 p, int n, System.Random rng, float spread = 0.45f)
        {
            for (int k = 0; k < n; k++)
            {
                var q = p + new Vector3((float)rng.NextDouble() * 2f - 1f, 0f, (float)rng.NextDouble() * 2f - 1f) * spread;
                q.y = PetRedEarth.Height(q.x, q.z);
                float h = 0.18f + (float)rng.NextDouble() * 0.12f;
                PetGlade.AddBox(v, c, tr, q + Vector3.up * h * 0.5f, new Vector3(0.025f, h, 0.025f), Quaternion.identity, Hex(0x6E7A30));
                PetGlade.AddBox(v, c, tr, q + Vector3.up * (h + 0.03f), new Vector3(0.11f, 0.06f, 0.11f), Quaternion.Euler(0f, k * 30f, 0f), k % 4 == 0 ? Hex(0xE8A020) : Hex(0xF2C41E));
            }
        }
        /// <summary>水邊的蘆葦。</summary>
        public static void Reeds(List<Vector3> v, List<Color> c, List<int> tr, Vector3 p, int n, System.Random rng)
        {
            for (int k = 0; k < n; k++)
            {
                var q = p + new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * 0.6f;
                float h = 0.45f + (float)rng.NextDouble() * 0.35f;
                var rot = Quaternion.Euler(((float)rng.NextDouble() - 0.5f) * 16f, 0f, ((float)rng.NextDouble() - 0.5f) * 16f);
                PetGlade.AddBox(v, c, tr, q + rot * (Vector3.up * h * 0.5f), new Vector3(0.03f, h, 0.03f), rot, Color.Lerp(Hex(0x6E8A3A), Hex(0x8E9A4A), (float)rng.NextDouble()));
                if (k % 2 == 0) PetGlade.AddBox(v, c, tr, q + rot * (Vector3.up * (h + 0.06f)), new Vector3(0.05f, 0.14f, 0.05f), rot, Hex(0x7A5636));
            }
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
        /// <summary>解完以後，歌者把灰色的珠子交給你（使用者 2026-12-13：獎勵不要放在小島上、不用跨橋）。</summary>
        public bool BeadTaken { get; private set; }
        private Renderer[] fills;

        public static PetMural Attach(Transform map)
        {
            var r = map != null ? map.Find("Mural") : null;
            if (r == null) return null;
            var m = new PetMural { fills = new Renderer[Slots.Length] };
            for (int i = 0; i < Slots.Length; i++) { var f = r.Find("MuralFill" + i); if (f != null) m.fills[i] = f.GetComponent<Renderer>(); }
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
            if (all) Solved = true;
            return null;
        }

        public void TakeBead() { BeadTaken = true; }

        public void Step(float dt) { }
    }
}
