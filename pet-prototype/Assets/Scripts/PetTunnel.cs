using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 工坊 → 赤土高原的山洞通道（使用者 2026-12-12）：一段走得過去的山洞＋一段很矮的管道。
    /// 側面視角看起來像「剖面」（像看螞蟻窩）：靠鏡頭那一側的岩壁切掉，只留上下兩條岩層，中間那條縫就是通道。
    /// 工坊那頭和高原那頭用同一個函式蓋，管道的樣子一模一樣，在管道中間切換場景時看不出來。
    /// </summary>
    public static class PetTunnel
    {
        public struct Seg { public Vector3 A, B; public float W, H; public bool CapA, CapB; }

        static readonly Color RockA = new Color(0.36f, 0.24f, 0.19f), RockB = new Color(0.45f, 0.3f, 0.22f), RockC = new Color(0.29f, 0.2f, 0.17f), Pale = new Color(0.55f, 0.4f, 0.3f);
        static readonly Color Floor1 = new Color(0.4f, 0.3f, 0.24f), Floor2 = new Color(0.47f, 0.35f, 0.27f);

        /// <param name="camSide">從通道指向鏡頭的水平方向（這一側切開）。</param>
        /// <param name="roofLimit">某個位置的岩層最多畫到多高（世界座標；高原那頭不能凸出山的表面）。</param>
        public static void Build(Transform root, Seg[] segs, Vector3 camSide, System.Func<Vector3, float> roofLimit, float slabUp = 3.2f, float slabDown = 2.6f)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            var rng = new System.Random(31);
            camSide.y = 0f; camSide.Normalize();
            foreach (var s in segs)
            {
                var d = s.B - s.A; d.y = 0f; float len = d.magnitude; var dir = d / len;
                // camSide 不一定剛好垂直：取跟 dir 垂直、朝鏡頭的那個
                var side = Vector3.Cross(Vector3.up, dir); if (Vector3.Dot(side, camSide) < 0f) side = -side;
                var rot = Quaternion.LookRotation(dir);
                float y0 = s.A.y, hw = s.W / 2f;
                var mid = (s.A + s.B) / 2f;
                // 地板（碰撞＋外觀）
                PetArt.Solid(root, "TunnelFloor", new Vector3(mid.x, y0 - 0.2f, mid.z), new Vector3(s.W + 1.2f, 0.4f, len + 0.2f), rot.eulerAngles.y);
                // 兩邊擋住（靠鏡頭那邊只有碰撞，看不到）
                PetArt.Solid(root, "TunnelWallFar", mid - side * (hw + 0.2f) + Vector3.up * 1.2f, new Vector3(0.4f, 2.4f + s.H, len + 0.2f), rot.eulerAngles.y);
                PetArt.Solid(root, "TunnelWallNear", mid + side * (hw + 0.2f) + Vector3.up * 1.2f, new Vector3(0.4f, 2.4f + s.H, len + 0.2f), rot.eulerAngles.y);
                int n = Mathf.Max(1, Mathf.CeilToInt(len / 0.42f));
                for (int i = 0; i < n; i++)
                {
                    float u0 = i * len / n, u1 = (i + 1) * len / n, um = (u0 + u1) / 2f, ul = u1 - u0 + 0.03f;
                    var p = s.A + dir * um; p.y = y0;
                    float lim = roofLimit != null ? roofLimit(p + side * (hw + 0.3f)) - 0.35f : float.MaxValue;
                    // 地板：一塊一塊踩實的土，顏色深淺交錯
                    PetGlade.AddBox(v, c, tr, p + Vector3.down * 0.06f + Vector3.up * (float)rng.NextDouble() * 0.015f, new Vector3(s.W + 0.3f, 0.12f, ul), rot, Color.Lerp(Floor1, Floor2, (float)rng.NextDouble()));
                    // 遠側岩壁：一層一層的岩層，每層前後凹凸一點
                    for (float y = 0f; y < s.H + 0.25f; y += 0.22f)
                    {
                        float jig = ((float)rng.NextDouble() - 0.5f) * 0.08f;
                        PetGlade.AddBox(v, c, tr, p - side * (hw + 0.12f + jig) + Vector3.up * (y + 0.11f), new Vector3(0.24f, 0.23f, ul), rot, Strata(y0 + y, rng));
                    }
                    // 天花板（看得到底面）
                    PetGlade.AddBox(v, c, tr, p + Vector3.up * (s.H + 0.12f) + side * 0.12f, new Vector3(s.W + 0.3f, 0.24f, ul), rot, RockC);
                    // 靠鏡頭那一面的剖面：上面一條、下面一條岩層（中間那條縫就是通道）
                    var face = p + side * (hw + 0.3f);
                    for (float y = s.H + 0.24f; y < s.H + slabUp && y + y0 + 0.2f < lim; y += 0.3f)
                        PetGlade.AddBox(v, c, tr, face + Vector3.up * (y + 0.15f) + side * (((float)rng.NextDouble() - 0.5f) * 0.05f), new Vector3(0.3f, 0.31f, ul), rot, Strata(y0 + y, rng));
                    for (float y = -0.02f; y > -slabDown; y -= 0.3f)
                        PetGlade.AddBox(v, c, tr, face + Vector3.up * (y - 0.15f) + side * (((float)rng.NextDouble() - 0.5f) * 0.05f), new Vector3(0.3f, 0.31f, ul), rot, Strata(y0 + y - 0.3f, rng));
                    // 剖面切口的邊：一條淺色的線，看得出那裡是「切開」的
                    PetGlade.AddBox(v, c, tr, face + Vector3.up * (s.H + 0.25f) + side * 0.02f, new Vector3(0.3f, 0.04f, ul), rot, Pale);
                    PetGlade.AddBox(v, c, tr, face + Vector3.up * -0.03f + side * 0.02f, new Vector3(0.3f, 0.04f, ul), rot, Pale);
                }
                // 兩端：A 端／B 端從這段的天花板往上封起來（矮管道的入口上方就是一面岩壁）；CapA/CapB＝整個封死（盡頭）
                foreach (var (end, cap, sign) in new[] { (s.A, s.CapA, 1f), (s.B, s.CapB, -1f) })
                {
                    float from = cap ? 0f : s.H;
                    float top = Mathf.Min(s.H + slabUp, (roofLimit != null ? roofLimit(end) - y0 - 0.35f : 99f));
                    if (top <= from) continue;
                    var e = new Vector3(end.x, y0, end.z) + dir * sign * 0.1f;
                    for (float y = from; y < top; y += 0.25f)
                        PetGlade.AddBox(v, c, tr, e + Vector3.up * (y + 0.125f), new Vector3(s.W + 0.6f, 0.26f, 0.2f), rot, Strata(y0 + y, rng));
                    if (cap) PetArt.Solid(root, "TunnelCap", e + Vector3.up * 1.2f, new Vector3(s.W + 0.6f, 2.4f, 0.2f), rot.eulerAngles.y);
                }
            }
            for (int i = 0; i < c.Count; i++) { var k = c[i]; k.a = 1f; c[i] = k; }
            var mat = PetCozy.NewMaterial("TunnelRock");
            if (mat != null) mat.SetFloat("_RimStrength", 0f);
            var go = PetGlade.MeshObject(root, "Tunnel", v, c, tr, mat);
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        static Color Strata(float y, System.Random rng)
        {
            float b = Mathf.Repeat(y * 1.35f + 0.3f, 1f);
            var col = b < 0.35f ? RockA : b < 0.6f ? RockB : b < 0.68f ? Pale : b < 0.9f ? RockC : RockB;
            return Color.Lerp(col, col * 0.86f, (float)rng.NextDouble());
        }
    }
}
