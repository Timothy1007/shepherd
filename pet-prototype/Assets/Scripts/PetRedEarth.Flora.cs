using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    // 赤土高原：岩壁模型的擺放、樹、石頭、灌木，和蓋網格用的小工具（各區共用）。
    public static partial class PetRedEarth
    {
        // ── Blender 做的紅砂岩模型（使用者 2026-12-13：山體太醜 → 一件一件做的分層砂岩；原始腳本 tools/blender/red_earth/build_rocks.py）──
        // 地形還是負責高低和碰撞，岩壁模型沿著山脊、南邊和西邊的崖排一排，把地形拉出來的「軟軟的布」蓋住。
        private static void RockModels(Transform root)
        {
            if (PetCozy.Load("RedCliff0") == null) return;
            var rr = new System.Random(5);
            // 壁畫谷西邊的山脊：岩壁沿著山脊線一段接一段
            for (int s = 0; !WestV42 && s + 1 < MuralRidgeLine.Length; s++)   // V4.2 灰盒拆掉了這道山脊
                CliffRow(root, MuralRidgeLine[s], MuralRidgeLine[s + 1], 3.6f, new Vector3(1.15f, 1.0f, 1.2f), 3.4f, rr, s == 0, z => MuralRidgeTop(z) / 9f);
            // 南邊的崖（乾河道出口留開）。V4.2 灰盒的南界是斜的：沿崖腳往南 2.7 m 一段一段擺（跟原版崖腳 −20.5、岩壁 −23.2 一樣的距離）。
            if (WestV42)
            {
                var edge = V42SouthEdge;
                for (int i = 0; i + 1 < edge.Length; i++)
                {
                    var a = new Vector2(Mathf.Max(edge[i].x, -WestReach + 1f), 0f); a.y = SouthLimit(a.x) - 2.7f;
                    var b = new Vector2(Mathf.Min(edge[i + 1].x, 23.5f), 0f); b.y = SouthLimit(b.x) - 2.7f;
                    if (b.x - a.x < 1f) continue;
                    if (a.x < 6.5f && b.x > 15.5f) { CliffRow(root, a, new Vector2(6.5f, SouthLimit(6.5f) - 2.7f), 6.2f, new Vector3(1.25f, 0.36f, 1.0f), 2.2f, rr, true); a = new Vector2(15.5f, SouthLimit(15.5f) - 2.7f); }
                    CliffRow(root, a, b, 6.2f, new Vector3(1.25f, 0.36f, 1.0f), 2.2f, rr, true);
                }
            }
            else
            {
                CliffRow(root, new Vector2(-27f, -23.2f), new Vector2(6.5f, -23.2f), 6.2f, new Vector3(1.25f, 0.36f, 1.0f), 2.2f, rr, true);
                CliffRow(root, new Vector2(15.5f, -23.2f), new Vector2(23.5f, -23.2f), 6.2f, new Vector3(1.25f, 0.36f, 1.0f), 2.2f, rr, true);
            }
            // 西邊的崖（北邊接大山）
            var westRow = new Vector2(-28.8f + WestShift.x, 0f);
            CliffRow(root, new Vector2(westRow.x, WestV42 ? SouthLimit(westRow.x) - 2f : -21f), new Vector2(westRow.x, 5f), 6.2f, new Vector3(1.25f, 0.78f, 1.0f), 2.6f, rr, true);
            // 平原上的岩柱（地標，不多）。灰盒：西邊那根跟高台一起搬；東邊那根原本在草地中間、鏡頭最近時會擋住角色，搬到南崖上。
            var spires = WestV42
                ? new[] { (-38f, -22f, 1.0f, 20f), (-24.9f - V42WestShift, -12.5f, 0.8f, 70f) }
                : new[] { (-15.5f, -19.5f, 1.0f, 20f), (PetGame.VistaPreview ? -24.9f : -23f, -12.5f, 0.8f, 70f) };
            foreach (var (x, z, s, yaw) in spires)
            {
                var p = OnGround(new Vector3(x, 0f, z), -0.3f);
                var t = PetCozy.Spawn(x < -20f + (WestV42 ? -20f : 0f) ? "RedSpire1" : "RedSpire0", root, p, s, yaw);
                if (!PetGame.PaintedPreview) PetArt.SolidCylinder(root, "SpireCol", p, 1.1f * s, 5f * s);
            }
        }
        /// <summary>沿著 a→b 每隔 step 放一段岩壁（模型的長邊順著線），高度、角度一點點亂。底部貼著兩側比較低的地面。</summary>
        private static void CliffRow(Transform root, Vector2 a, Vector2 b, float step, Vector3 scl, float side, System.Random rr, bool includeStart, System.Func<float, float> yScaleAt = null)
        {
            var d = b - a; float len = d.magnitude; var dir = d / len; var perp = new Vector2(-dir.y, dir.x);
            float yaw = Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg;
            for (float u = includeStart ? 0f : step; u <= len + 0.01f; u += step)
            {
                var q = a + dir * u;
                float y = Mathf.Min(Height(q.x + perp.x * side, q.y + perp.y * side), Height(q.x - perp.x * side, q.y - perp.y * side)) - 0.25f;
                float k = 0.92f + (float)rr.NextDouble() * 0.2f;
                var t = PetCozy.Spawn("RedCliff" + rr.Next(3), root, new Vector3(q.x, y, q.y), 1f, yaw + ((float)rr.NextDouble() - 0.5f) * 14f + (rr.NextDouble() < 0.5 ? 180f : 0f));
                if (t != null) t.localScale = new Vector3(scl.x * (0.95f + (float)rr.NextDouble() * 0.1f), (yScaleAt != null ? yScaleAt(q.y) : scl.y) * k, scl.z);
            }
        }

        // ───────── 植物、石頭 ─────────
        private static void Acacia(List<Vector3> v, List<Color> c, List<int> tr, Transform root, Vector3 p, float s, float yaw, System.Random rng)
        {
            int first=v.Count, index=tr.Count;
            var bark = Hex(0x4A3326); var leaf1 = Hex(0x5E6B2E); var leaf2 = Hex(0x7A8540); var under = Hex(0x3F4A22);
            var q = Quaternion.Euler(0f, yaw, 0f);
            float trunkH = 2.2f * s;
            var lean = q * new Vector3(0.5f, 0f, 0.15f) * s;
            var top = p + Vector3.up * trunkH + lean;
            Limb(v, c, tr, p, top, 0.17f * s, 0.11f * s, bark);
            // 主幹往上分成三到四根枝，撐起一片平平的樹冠
            float crownY = trunkH + 1.6f * s;
            int nb = 3 + rng.Next(2);
            var crownC = p + Vector3.up * crownY + lean * 1.3f;
            for (int i = 0; i < nb; i++)
            {
                float a = yaw * Mathf.Deg2Rad + i * Mathf.PI * 2f / nb + (float)rng.NextDouble() * 0.6f;
                var tip = crownC + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 1.5f * s + Vector3.down * 0.15f * s;
                Limb(v, c, tr, top, tip, 0.1f * s, 0.05f * s, bark);
            }
            // 平頂的樹冠：幾片扁扁的橢圓疊在一起，底面顏色比較深
            for (int i = 0; i < 5; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, d = i == 0 ? 0f : (0.9f + (float)rng.NextDouble() * 0.9f) * s;
                var cc = crownC + new Vector3(Mathf.Cos(a) * d, 0.1f * s + (float)rng.NextDouble() * 0.25f * s, Mathf.Sin(a) * d);
                float rr = (i == 0 ? 2.1f : 1.3f + (float)rng.NextDouble() * 0.5f) * s;
                Ellipsoid(v, c, tr, cc, new Vector3(rr, 0.42f * s, rr * 0.85f), Color.Lerp(leaf1, leaf2, (float)rng.NextDouble()), 4, 9, under);
            }
            // Shared sunlit crown tufts, independent of the placement RNG.
            for (int j=0; j<7; ++j)
            {
                float a = j*2.4f + yaw*Mathf.Deg2Rad;
                var offset = new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*(j*.235f*s);
                var high = crownC + offset + Vector3.up*((.75f-j*.044f)*s);
                Ellipsoid(v,c,tr,high,new Vector3(.92f,.42f,.81f)*s,
                    Color.Lerp(leaf2,Hex(0xAFB458),.8f-j*.10f),3,8,leaf1);
            }
            // Keep RNG consumption and collision consistent across both art passes.
            if (PetGame.PaintedPreview) {
                v.RemoveRange(first,v.Count-first);
                c.RemoveRange(first,c.Count-first);
                tr.RemoveRange(index,tr.Count-index);
            }
            PetArt.SolidCylinder(root, "AcaciaTrunk", p, 0.22f * s, trunkH);
        }

        private static void Baobab(List<Vector3> v, List<Color> c, List<int> tr, Transform root, Vector3 p, float s, System.Random rng)
        {
            int first = v.Count, index = tr.Count;
            var bark1 = Hex(0x8D7466); var bark2 = Hex(0x9E8676);
            // 像瓶子一樣的胖樹幹
            float h = 5.2f * s;
            Cyl(v, c, tr, p + Vector3.down * 0.2f, 1.25f * s, h * 0.45f, bark1, 12, 1.45f * s);
            Cyl(v, c, tr, p + Vector3.up * h * 0.45f, 1.45f * s, h * 0.35f, bark2, 12, 1.1f * s);
            Cyl(v, c, tr, p + Vector3.up * h * 0.8f, 1.1f * s, h * 0.2f, bark1, 12, 0.7f * s);
            // 頂上短短的枝，像樹根長在天上
            var top = p + Vector3.up * h;
            for (int i = 0; i < 7; i++)
            {
                float a = i * 0.9f + (float)rng.NextDouble() * 0.5f;
                var tip = top + new Vector3(Mathf.Cos(a) * 1.6f * s, (0.8f + (float)rng.NextDouble() * 0.7f) * s, Mathf.Sin(a) * 1.6f * s);
                Limb(v, c, tr, top - Vector3.up * 0.2f, tip, 0.22f * s, 0.07f * s, bark2);
                Ellipsoid(v, c, tr, tip + Vector3.up * 0.15f * s, new Vector3(0.7f, 0.35f, 0.7f) * s, Hex(0x6F7A36), 3, 7);
            }
            if (PetGame.PaintedPreview)
            {
                v.RemoveRange(first, v.Count - first);
                c.RemoveRange(first, c.Count - first);
                tr.RemoveRange(index, tr.Count - index);
            }
            PetArt.SolidCylinder(root, "BaobabTrunk", p, 1.3f * s, h);
        }

        private static void Mound(List<Vector3> v, List<Color> c, List<int> tr, Transform root, Vector3 p, float s, System.Random rng)
        {
            var m1 = Hex(0xB5532F); var m2 = Hex(0xC9683A); var m3 = Hex(0x9C4428);
            // 一根主塔＋幾根小尖塔，表面一圈一圈的
            Spire(v, c, tr, p, 0.75f * s, 2.8f * s, m1, m3, rng);
            for (int i = 0; i < 3; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                var q = OnGround(p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.6f * s, -0.05f);
                Spire(v, c, tr, q, (0.3f + (float)rng.NextDouble() * 0.2f) * s, (1.0f + (float)rng.NextDouble() * 1.0f) * s, m2, m3, rng);
            }
            PetArt.SolidCylinder(root, "MoundCol", p, 0.8f * s, 2.5f * s);
        }

        private static void Spire(List<Vector3> v, List<Color> c, List<int> tr, Vector3 p, float r, float h, Color a, Color b, System.Random rng)
        {
            int rings = 5;
            for (int i = 0; i < rings; i++)
            {
                float t0 = i / (float)rings, t1 = (i + 1) / (float)rings;
                float r0 = r * (1f - t0 * 0.8f), r1 = r * (1f - t1 * 0.8f);
                var off = new Vector3(((float)rng.NextDouble() - 0.5f) * 0.08f, 0f, ((float)rng.NextDouble() - 0.5f) * 0.08f) * r;
                Cyl(v, c, tr, p + Vector3.up * h * t0 + off * i, r0, h * (t1 - t0), Color.Lerp(a, b, (i % 2) * 0.5f + (float)rng.NextDouble() * 0.2f), 8, r1);
            }
            Cyl(v, c, tr, p + Vector3.up * h, r * 0.2f, r * 0.35f, a, 6, 0.01f);
        }

        private static void Kopje(List<Vector3> v, List<Color> c, List<int> tr, Transform root, Vector3 p, float s, System.Random rng)
        {
            var r1 = Hex(0xA5502F); var r2 = Hex(0xC06A42); var r3 = Hex(0x8A3F26);
            int n = 3 + rng.Next(3);
            for (int i = 0; i < n; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, d = i == 0 ? 0f : (0.6f + (float)rng.NextDouble() * 0.9f) * s;
                var size = new Vector3(1.2f + (float)rng.NextDouble(), 0.8f + (float)rng.NextDouble() * 0.9f, 1.0f + (float)rng.NextDouble()) * s * (i == 0 ? 1.3f : 0.8f);
                var q = OnGround(p + new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d), size.y * 0.35f);
                var rot = Quaternion.Euler(((float)rng.NextDouble() - 0.5f) * 14f, (float)rng.NextDouble() * 180f, ((float)rng.NextDouble() - 0.5f) * 14f);
                var bt = PetCozy.Load("RedBoulder0") != null ? PetCozy.Spawn("RedBoulder" + rng.Next(4), root, q - Vector3.up * size.y * 0.5f, 1f, rot.eulerAngles.y) : null;   // Blender 做的分層大石頭
                if (bt != null) bt.localScale = new Vector3(size.x * 0.95f, size.y * 1.55f, size.z * 0.95f);
                else Ellipsoid(v, c, tr, q, size * 0.55f, Color.Lerp(r1, r2, (float)rng.NextDouble()), 5, 7, r3, rot);
                if (i == 0) PetArt.Solid(root, "KopjeCol", q, size * 0.95f, rot.eulerAngles.y);
            }
        }

        private static void Rock(List<Vector3> v, List<Color> c, List<int> tr, Vector3 p, float s, System.Random rng, bool pebble = false)
        {
            var col = pebble ? Color.Lerp(Hex(0xA89484), Hex(0xC8B4A2), (float)rng.NextDouble()) : Color.Lerp(Hex(0x8A3F26), Hex(0xB65A38), (float)rng.NextDouble());
            var rot = Quaternion.Euler((float)rng.NextDouble() * 30f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 30f);
            Ellipsoid(v, c, tr, p + Vector3.up * s * 0.3f, new Vector3(s, s * 0.6f, s * 0.85f), col, 3, 6, col * 0.8f, rot);
        }

        private static void Shrub(List<Vector3> v, List<Color> c, List<int> tr, Vector3 p, float s, System.Random rng)
        {
            // 乾乾的荊棘灌木：一叢細枝，頂上一點點灰綠
            var twig = Hex(0x5C4030); var tip = Color.Lerp(Hex(0x7E7A48), Hex(0x9A8E58), (float)rng.NextDouble());
            int n = 6 + rng.Next(4);
            for (int i = 0; i < n; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                var end = p + new Vector3(Mathf.Cos(a) * 0.45f, 0.5f + (float)rng.NextDouble() * 0.5f, Mathf.Sin(a) * 0.45f) * s * 1.6f;
                Limb(v, c, tr, p, end, 0.025f, 0.012f, twig);
                if (rng.NextDouble() < 0.6) Ellipsoid(v, c, tr, end, Vector3.one * 0.12f * s * 1.6f, tip, 2, 5);
            }
        }

        // ───────── 小工具：圓柱、橢圓球、樹枝 ─────────
        private static void Cyl(List<Vector3> v, List<Color> c, List<int> tr, Vector3 bottom, float r, float h, Color col, int sides = 10, float rTop = -1f)
        {
            if (rTop < 0f) rTop = r;
            int i0 = v.Count;
            for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v.Add(bottom + d * r); v.Add(bottom + d * rTop + Vector3.up * h);
                c.Add(col * 0.88f); c.Add(col);
            }
            for (int i = 0; i < sides; i++)
            {
                int a = i0 + i * 2;
                tr.Add(a); tr.Add(a + 1); tr.Add(a + 2);
                tr.Add(a + 2); tr.Add(a + 1); tr.Add(a + 3);
            }
            // 頂蓋
            int ct = v.Count; v.Add(bottom + Vector3.up * h); c.Add(col);
            for (int i = 0; i < sides; i++) { tr.Add(ct); tr.Add(i0 + (i + 1) * 2 + 1); tr.Add(i0 + i * 2 + 1); }
        }

        internal static void Ellipsoid(List<Vector3> v, List<Color> c, List<int> tr, Vector3 center, Vector3 radii, Color col, int lat, int lon, Color? bottom = null, Quaternion? rot = null)
        {
            var q = rot ?? Quaternion.identity;
            var low = bottom ?? col * 0.82f;
            int i0 = v.Count;
            for (int i = 0; i <= lat; i++)
            {
                float t = i / (float)lat, phi = Mathf.Lerp(-Mathf.PI / 2f, Mathf.PI / 2f, t);
                for (int j = 0; j <= lon; j++)
                {
                    float th = j * Mathf.PI * 2f / lon;
                    var d = new Vector3(Mathf.Cos(phi) * Mathf.Cos(th) * radii.x, Mathf.Sin(phi) * radii.y, Mathf.Cos(phi) * Mathf.Sin(th) * radii.z);
                    v.Add(center + q * d);
                    c.Add(Color.Lerp(low, col, Mathf.SmoothStep(0f, 1f, t * 1.3f)));
                }
            }
            for (int i = 0; i < lat; i++)
                for (int j = 0; j < lon; j++)
                {
                    int a = i0 + i * (lon + 1) + j, b = a + lon + 1;
                    tr.Add(a); tr.Add(b); tr.Add(a + 1);
                    tr.Add(a + 1); tr.Add(b); tr.Add(b + 1);
                }
        }

        private static void Limb(List<Vector3> v, List<Color> c, List<int> tr, Vector3 a, Vector3 b, float r0, float r1, Color col)
        {
            var d = b - a; float len = d.magnitude;
            if (len < 1e-4f) return;
            var q = Quaternion.FromToRotation(Vector3.up, d / len);
            const int sides = 6;
            int i0 = v.Count;
            for (int i = 0; i <= sides; i++)
            {
                float ang = i * Mathf.PI * 2f / sides;
                var o = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                v.Add(a + q * (o * r0)); v.Add(b + q * (o * r1));
                c.Add(col * 0.85f); c.Add(col);
            }
            for (int i = 0; i < sides; i++)
            {
                int k = i0 + i * 2;
                tr.Add(k); tr.Add(k + 1); tr.Add(k + 2);
                tr.Add(k + 2); tr.Add(k + 1); tr.Add(k + 3);
            }
        }
    }
}
