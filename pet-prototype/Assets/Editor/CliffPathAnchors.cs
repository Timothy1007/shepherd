using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace PetProto.EditorTools
{
    /// <summary>
    /// 01 洞口大山、02 斷崖小徑的崖邊取樣（負責：Claude）。
    /// 地形高度只在 C# 裡，Blender 腳本 tools/blender/cliff_path/build.py 讀這份取樣，把疊層砂岩貼在真的崖邊上。
    /// 改了 PetRedEarth 的高台或坡道之後，重跑這個選單再跑 Blender 腳本。
    /// </summary>
    public static class CliffPathAnchors
    {
        const string Output = "../tools/blender/cliff_path/anchors.json";
        const float Spacing = 0.9f;        // Rocks are ~1.1 m wide, so neighbours overlap and no slope shows between them.
        const float SearchHalf = 2.5f;     // The shelf noise moves an edge up to ~0.5 m off its nominal line.
        const float MinGradient = 1.2f;    // Gentler than this is a ramp or a fade-out, which must stay walkable.
        const float TopProbe = 1.5f, FootProbe = 1.7f;   // Just past the 0.58 m painted shoulder on each side.
        const float MaxShift = 1.3f;       // A bigger shift means the search locked onto a ramp's side instead of the shelf.
        const float RampClear = 3.3f;      // Widest ramp half width 1.9 + 0.8 blend + 0.55 bend, so rock fronts never narrow it.
        static readonly Vector2[] Ramps = PetRedEarth.VistaRamps;

        [MenuItem("PetProto/Export cliff path anchors")]
        public static void Export()
        {
            bool vista = PetGame.VistaPreview;
            System.Action<PetGame> paint = _ => { };
            // Height() only uses the painted shelves when both previews are on, which is what the player sees.
            PetGame.VistaPreview = true;
            PetGame.LandscapeReady += paint;
            var json = new StringBuilder("{\n");
            try
            {
                // Nominal lines come from the shelf formula in PetRedEarth.BaseHeight; the search below finds the real edge.
                Face(json, "high_east", new Vector2(-15.85f, 3.7f), new Vector2(-15.85f, 10.8f), new Vector2(1, 0));
                Face(json, "high_south", new Vector2(-16.3f, 3.3f), new Vector2(-26.4f, 3.3f), new Vector2(0, -1));
                Face(json, "high_corner", new Vector2(-15.85f, 3.3f), new Vector2(-15.85f, 3.3f), new Vector2(.71f, -.71f));
                Face(json, "mid_east", new Vector2(-12.5f, -7.2f), new Vector2(-12.5f, 10.8f), new Vector2(1, 0));
                Face(json, "mid_south", new Vector2(-12.95f, -7.65f), new Vector2(-26.4f, -7.65f), new Vector2(0, -1));
                Face(json, "mid_corner", new Vector2(-12.5f, -7.65f), new Vector2(-12.5f, -7.65f), new Vector2(.71f, -.71f));
                Face(json, "mountain", new Vector2(-28.5f, 11.4f), new Vector2(-6.5f, 11.4f), new Vector2(0, -1));
                // West rim: the 4.5 m rise at the map's west edge, seen side-on from every shelf.
                Face(json, "west", new Vector2(-27.2f, -11f), new Vector2(-27.2f, 10.6f), new Vector2(1, 0));
                Outcrops(json);
                RampSides(json);
            }
            finally
            {
                PetGame.LandscapeReady -= paint;
                PetGame.VistaPreview = vista;
            }
            json.Append("}\n");
            File.WriteAllText(Output, json.ToString());
            Debug.Log("Cliff path anchors written to " + Path.GetFullPath(Output));
        }

        static void Face(StringBuilder json, string name, Vector2 from, Vector2 to, Vector2 outward, bool last = false)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(from, to) / Spacing) + 1);
            json.Append("  \"").Append(name).Append("\": [\n");
            bool first = true;
            for (int i = 0; i < count; i++)
            {
                var nominal = count == 1 ? from : Vector2.Lerp(from, to, i / (count - 1f));
                // The mouth itself stays a clean opening (user, 2026-12-17).
                if (name == "mountain" && Mathf.Abs(nominal.x - PetRedEarth.MouthC.x) < 2.5f) continue;
                float best = 0f, edge = 0f;
                for (float s = -SearchHalf; s <= SearchHalf; s += 0.05f)
                {
                    float drop = H(nominal + outward * (s - 0.1f)) - H(nominal + outward * (s + 0.1f));
                    if (drop > best) { best = drop; edge = s; }
                }
                if (best / 0.2f < MinGradient || Mathf.Abs(edge) > MaxShift) continue;
                var p = nominal + outward * edge;
                if (NearRamp(p)) continue;
                float top = H(p - outward * TopProbe), foot = H(p + outward * FootProbe);
                if (!first) json.Append(",\n");
                first = false;
                json.Append("    ").Append(Station(p, outward, top, foot));
            }
            json.Append(last ? "\n  ]\n" : "\n  ],\n");
        }

        // Offsets past the ramp's local walkable half width (PetRedEarth.RampHalfWidth, which wanders 1.5–1.9 m).
        const float SideStep = 0.6f;       // Smaller height steps beside a ramp are left as soft ground.
        const float CutEdge = 0.6f;        // Ledge fronts are 0.45 m proud, so they stop 0.15 m outside the walk width.
        const float FillEdge = 0.8f;       // Ledges 0.6 m deep reach back to 0.05 m outside it and stay under the surface.
        const float KerbAt = 0.25f;
        const int MinRun = 2;              // A single sample makes a lone block, not a wall.

        // Each ramp side becomes runs of [x, z, nx, nz, top, foot]: where the path is cut into a shelf the ledge faces
        // the path; where it is built up above lower ground the ledge faces away and holds the path up.
        static void RampSides(StringBuilder json)
        {
            var walls = new StringBuilder();
            var kerbs = new StringBuilder();
            for (int i = 0; i < Ramps.Length; i += 2)
            {
                var a = Ramps[i];
                var ab = Ramps[i + 1] - a;
                var along = ab.normalized;
                var across = new Vector2(-along.y, along.x);
                int count = Mathf.RoundToInt(ab.magnitude / Spacing);
                foreach (float side in new[] { -1f, 1f })
                {
                    var n = across * side;
                    int kind = 0, length = 0;
                    var run = new StringBuilder();
                    var kerb = new StringBuilder();
                    void Close()
                    {
                        if (length >= MinRun) Run(walls, run);
                        run.Clear();
                        length = 0;
                    }
                    for (int k = 1; k < count; k++)
                    {
                        float t = k / (float)count;
                        var c = a + ab * t + across * PetRedEarth.RampWobble(a, t);
                        float half = PetRedEarth.RampHalfWidth(a, t);
                        // The lowest nearby ramp height, so a flat cap never sits above the sloping path.
                        var inner = c + n * (half - 0.5f);
                        float path = Mathf.Min(H(inner), Mathf.Min(H(inner - along * 1.3f), H(inner + along * 1.3f)));
                        float ground = H(c + n * (half + 1.7f));
                        int now = ground - path > SideStep ? 1 : path - ground > SideStep ? -1 : 0;
                        if (now != kind) Close();
                        kind = now;
                        if (now == 1) { Append(run, Station(c + n * (half + CutEdge), -n, ground, path)); length++; }
                        else if (now == -1) { Append(run, Station(c + n * (half + FillEdge), n, path, ground)); length++; }
                        var stone = c + n * (half + KerbAt);
                        Append(kerb, Station(stone, n, H(stone), H(stone)));
                    }
                    Close();
                    Run(kerbs, kerb);
                }
            }
            json.Append("  \"ramp_walls\": [\n").Append(walls).Append("\n  ],\n");
            json.Append("  \"ramp_kerbs\": [\n").Append(kerbs).Append("\n  ]\n");
        }

        // [x, z, scale, ground at the centre, lowest ground within 2 m] so the pile can sink into uneven soil.
        static void Outcrops(StringBuilder json)
        {
            var list = new StringBuilder();
            foreach (var o in PetRedEarth.CliffPathOutcrops)
            {
                var c = new Vector2(o.x, o.y);
                float low = H(c);
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.PI / 6f;
                    low = Mathf.Min(low, H(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 2f));
                }
                Append(list, "[" + F(o.x) + ", " + F(o.y) + ", " + F(o.z) + ", " + F(H(c)) + ", " + F(low) + "]");
            }
            json.Append("  \"outcrops\": [").Append(list).Append("],\n");
        }

        static void Append(StringBuilder list, string item) => list.Append(list.Length > 0 ? ", " : "").Append(item);
        static void Run(StringBuilder runs, StringBuilder run) => runs.Append(runs.Length > 0 ? ",\n" : "").Append("    [").Append(run).Append("]");

        static string Station(Vector2 p, Vector2 outward, float top, float foot) =>
            "[" + F(p.x) + ", " + F(p.y) + ", " + F(outward.x) + ", " + F(outward.y) + ", " + F(top) + ", " + F(foot) + "]";

        static bool NearRamp(Vector2 p)
        {
            for (int i = 0; i < Ramps.Length; i += 2)
            {
                var ab = Ramps[i + 1] - Ramps[i];
                // Like PetRedEarth.Ramp(): past either end the ramp no longer changes the ground.
                float t = Vector2.Dot(p - Ramps[i], ab) / ab.sqrMagnitude;
                if (t > 0f && t < 1f && Vector2.Distance(p, Ramps[i] + ab * t) < RampClear) return true;
            }
            return false;
        }

        static float H(Vector2 p) => PetRedEarth.Height(p.x, p.y);
        static string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
