using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    // 工坊放大後的填充物，和第三人稱才看得到的補景（使用者 2026-12-22）。
    // 補景都掛在 ThirdDress 底下：原鏡頭從西南往屋裡看，南牆、西牆、屋頂和天花板補起來會擋住它。
    public static partial class PetRuins
    {
        private const float CellarCeilingY = 2.1f;
        private static readonly Color NightSky = new Color(0.045f, 0.06f, 0.115f);   // 牆的缺口和破屋頂外面：很暗的夜空，不是全黑

        /// <summary>開關第三人稱的補景。</summary>
        public static void ShowThirdPersonDress(bool on)
        {
            if (Built == null || Built.ThirdDress == null) return;
            Built.ThirdDress.gameObject.SetActive(on);
            Built.HiddenRoof.shadowCastingMode = on ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        }

        public static Color ThirdPersonSky(bool inCellar) => inCellar ? Color.black : NightSky;

        /// <summary>補高的牆頂：大多接到屋頂，中間塌出一個看得到夜空的缺口（at＝缺口在牆上的位置）。</summary>
        private static float RuinedTop(float u, float at, float seed)
        {
            float gap = Mathf.Clamp01(1f - Mathf.Abs(u - at) / 0.11f);
            return WallH - 1.35f * Mathf.SmoothStep(0f, 1f, gap) - 0.3f * Mathf.PerlinNoise(u * 9f + seed, seed) * Mathf.Clamp01(gap * 3f);
        }

        private static void NoShadow(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>圓的陶罐：肚子、收口、口沿和裡面的暗面。shape 換三種高矮輪廓。</summary>
        private static void AddPot(List<Vector3> v, List<Color> c, List<int> tr, Vector3 bottom, float r, float h, Color col, int shape, int sides = 12)
        {
            float belly = shape % 3 == 1 ? 0.35f : 0.5f, neck = shape % 3 == 2 ? 0.95f : 0.68f;
            AddCyl(v, c, tr, bottom, r * 0.68f, h * belly, col * 0.94f, sides, r);
            AddCyl(v, c, tr, bottom + Vector3.up * h * belly, r, h * (0.92f - belly), col, sides, r * neck);
            AddCyl(v, c, tr, bottom + Vector3.up * h * 0.92f, r * neck * 1.1f, h * 0.08f, col * 1.05f, sides);
            AddCyl(v, c, tr, bottom + Vector3.up * h, r * neck * 0.85f, 0.003f, col * 0.35f, sides);
        }

        /// <summary>放大後空出來的南半邊：晾坯長凳、儲土的大陶甕、一座矮木架。都靠牆，中間留給跑動。</summary>
        private static void BuildRoomToGrow(Transform root, Material mat)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            var wood = new Color(0.55f, 0.4f, 0.28f); var dark = new Color(0.36f, 0.26f, 0.19f);
            var clay = new Color(0.6f, 0.4f, 0.3f); var greenware = new Color(0.78f, 0.7f, 0.6f);
            float south = Z0 + WallT / 2f;

            var bench = new Vector3(1.7f, 0f, south + 0.35f);
            PetGlade.AddBox(v, c, tr, bench + Vector3.up * 0.4f, new Vector3(2.2f, 0.06f, 0.46f), Quaternion.identity, wood);
            foreach (float x in new[] { -0.95f, 0f, 0.95f })
                PetGlade.AddBox(v, c, tr, bench + new Vector3(x, 0.19f, 0f), new Vector3(0.08f, 0.38f, 0.4f), Quaternion.identity, dark);
            for (int k = 0; k < 7; k++)
                AddPot(v, c, tr, bench + new Vector3(-0.92f + k * 0.3f, 0.43f, (k % 2) * 0.12f - 0.06f), 0.09f + (k % 3) * 0.012f, 0.14f + (k * 5 % 3) * 0.05f, greenware * (0.9f + 0.03f * (k % 4)), k);
            PetArt.Solid(root, "BenchCol", bench + Vector3.up * 0.22f, new Vector3(2.2f, 0.44f, 0.46f));

            foreach (var (at, size) in new[] { (new Vector3(3.8f, 0f, south + 0.5f), 1f), (new Vector3(3.95f, 0f, south + 1.35f), 0.8f), (new Vector3(-5.7f, 0f, south + 0.55f), 1.05f), (new Vector3(-4.9f, 0f, south + 0.45f), 0.8f) })
            {
                AddPot(v, c, tr, at, 0.36f * size, 0.82f * size, clay * (0.85f + 0.12f * size), 0, 18);
                PetArt.SolidCylinder(root, "JarCol", at, 0.36f * size, 0.85f * size);
            }

            var rack = new Vector3(-6.0f, 0f, 1.9f);
            for (int s = 0; s < 3; s++)
            {
                PetGlade.AddBox(v, c, tr, rack + Vector3.up * (0.15f + s * 0.42f), new Vector3(0.38f, 0.04f, 1.1f), Quaternion.identity, wood * 0.95f);
                for (int k = 0; k < 3; k++) AddPot(v, c, tr, rack + new Vector3(0f, 0.17f + s * 0.42f, -0.35f + k * 0.35f), 0.1f, 0.16f + ((k + s) % 3) * 0.05f, clay * (0.9f + 0.05f * k), k + s);
            }
            foreach (float z in new[] { -0.52f, 0.52f }) PetGlade.AddBox(v, c, tr, rack + new Vector3(0f, 0.6f, z), new Vector3(0.38f, 1.2f, 0.05f), Quaternion.identity, dark);
            PetArt.Solid(root, "LowRackCol", rack + Vector3.up * 0.6f, new Vector3(0.4f, 1.2f, 1.1f));
            PetGlade.MeshObject(root, "RoomToGrow", v, c, tr, mat);
        }

        private static void BuildThirdPersonDress(Refs R, Material wallMat, Material mat)
        {
            var rng = new System.Random(41);
            float Rn(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            var beam = new Color(0.36f, 0.26f, 0.18f);

            // 大廳西南半邊的椽子（木板用原本只投影的那片）
            for (float x = X0 + 0.5f; x < RoofEastX; x += 1f)
                PetGlade.AddBox(v, c, tr, new Vector3(x, RoofY - 0.06f, (Z0 + RoofFrontZ) / 2f), new Vector3(0.15f, 0.17f, RoofFrontZ - Z0 + 0.4f), Quaternion.identity, beam);
            foreach (float z in new[] { Z0 + 2.2f, -0.2f })
                PetGlade.AddBox(v, c, tr, new Vector3((X0 + RoofEastX) / 2f, RoofY - 0.12f, z), new Vector3(RoofEastX - X0, 0.22f, 0.2f), Quaternion.identity, beam * 0.92f);
            NoShadow(PetGlade.MeshObject(R.ThirdDress, "HallRafters", v, c, tr, mat));

            // 地窖：磚牆往上接到木頭天花板
            v = new List<Vector3>(); c = new List<Color>(); tr = new List<int>();
            var o = CellarO; var e1 = new Color(0.4f, 0.3f, 0.24f); var e2 = new Color(0.34f, 0.25f, 0.2f);
            float x0 = CellarX0, x1 = CellarX1, z0 = CellarZ0, z1 = CellarZ1;
            const float Back = 0.02f;   // 比原本的牆往後一點點，重疊的磚面不會閃
            BrickWall(v, c, tr, rng, o.x + x0 - 0.3f, o.x + x1 + 0.3f, o.z + z1 + Back, o.z + z1 + 0.3f, 0f, CellarCeilingY, null, e1, e2);
            BrickWall(v, c, tr, rng, o.x + x0 - 0.3f, o.x + x1 + 0.3f, o.z + z0 - 0.3f, o.z + z0 - Back, 0f, CellarCeilingY, null, e1, e2);
            BrickWall(v, c, tr, rng, o.x + x1 + Back, o.x + x1 + 0.3f, o.z + z0, o.z + z1, 0f, CellarCeilingY, null, e1, e2);
            BrickWall(v, c, tr, rng, o.x + x0 - 0.3f, o.x + x0 - Back, o.z + z0, o.z + z1, 0f, CellarCeilingY, null, e1, e2);
            var plank = new Color(0.3f, 0.22f, 0.16f);
            for (float z = z0 - 0.2f; z < z1 + 0.3f; z += 0.3f)
                for (float x = x0 - 0.2f; x < x1 + 0.2f; x += 1.5f)
                {
                    if (x < LadderPos.x - o.x + 0.3f && Mathf.Abs(z - (LadderPos.z - o.z)) < 0.45f) continue;   // 活板門的洞
                    PetGlade.AddBox(v, c, tr, o + new Vector3(x + 0.75f, CellarCeilingY + 0.05f, z), new Vector3(1.48f, 0.07f, 0.29f), Quaternion.identity, plank * Rn(0.85f, 1.1f));
                }
            for (float x = x0 + 0.9f; x < x1; x += 1.3f)
                PetGlade.AddBox(v, c, tr, o + new Vector3(x, CellarCeilingY - 0.05f, 0f), new Vector3(0.14f, 0.16f, z1 - z0 + 0.3f), Quaternion.identity, plank * 0.8f);
            for (int i = 0; i < c.Count; i++) { var k = c[i]; k.a = 1f; c[i] = k; }
            NoShadow(PetGlade.MeshObject(R.ThirdDress, "CellarShell", v, c, tr, mat));

            // 出口：山洞裡透出一點暖光，看得出那裡有路
            var glow = new GameObject("ExitGlow").AddComponent<Light>();
            glow.transform.SetParent(R.ThirdDress, false);
            glow.transform.position = new Vector3(6.6f, 1.1f, ExitPos.z);
            glow.type = LightType.Point; glow.color = new Color(1f, 0.6f, 0.36f); glow.range = 3.6f; glow.intensity = 1.6f; glow.shadows = LightShadows.None;
            R.ThirdDress.gameObject.SetActive(false);
        }
    }
}