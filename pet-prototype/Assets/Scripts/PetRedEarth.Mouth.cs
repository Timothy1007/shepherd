using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    // 01 陶匠工坊的山洞口（負責：Claude，見 AGENTS.md 2.1）。
    public static partial class PetRedEarth
    {
        /// <summary>
        /// 01/02 的砂岩岩堆 (x, z, 大小)。使用者 2026-12-17：植物、岩石要像自然長的，不要平均撒。
        /// 岩堆靠著崖腳或樹，離主路、坡道都 2.5 m 以上；Blender（tools/blender/cliff_path）照這份蓋岩堆，手繪層在旁邊長草。
        /// (-20,-8) 和 (-11,-11) 取代原本擋在崖腳的舊石堆。
        /// </summary>
        public static Vector3[] CliffPathOutcrops => System.Array.ConvertAll(BaseOutcrops, Westward);   // V4.2 灰盒整組往西
        private static readonly Vector3[] BaseOutcrops =
        {
            new Vector3(-18.3f, 9.6f, 1.0f), new Vector3(-25.8f, 7.2f, 0.8f),
            new Vector3(-26f, -4f, 1.1f), new Vector3(-18.5f, -0.5f, 0.9f),
            new Vector3(-20f, -10f, 1.2f), new Vector3(-11.3f, -11f, 1.0f), new Vector3(-9.5f, 8.2f, 0.9f),
        };

        // ───────── 山洞口（使用者 2026-12-12：做個門口就好；工坊在山的肚子裡）─────────
        private static void BuildMouth(Transform root)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            var rng = new System.Random(9);
            float fy = MouthFloor;
            var o = new Vector3(MouthC.x, fy, MouthC.z);
            var r1 = Hex(0x7A3A26); var r2 = Hex(0x93492F); var r3 = Hex(0x5E2C1E);
            // 兩邊的門柱石：一顆一顆疊起來的大石頭
            foreach (float sd in new[] { -1f, 1f })
                for (int k = 0; k < 4; k++)
                {
                    var p = o + new Vector3(sd * (1.55f + (float)rng.NextDouble() * 0.25f), 0.45f + k * 0.75f, 0.3f + (float)rng.NextDouble() * 0.6f);
                    var size = new Vector3(0.75f, 0.55f, 0.95f) * (1f + (float)rng.NextDouble() * 0.35f);
                    Ellipsoid(v, c, tr, p, size, Color.Lerp(r1, r2, (float)rng.NextDouble()), 5, 8, r3, Quaternion.Euler(0f, (float)rng.NextDouble() * 60f, ((float)rng.NextDouble() - 0.5f) * 20f));
                }
            // 洞口上方：往外凸出來的大岩石（蓋住岩壁上挖開的地方）
            for (int k = 0; k < 9; k++)
            {
                float t = k / 8f;
                var p = o + new Vector3(Mathf.Lerp(-2.1f, 2.1f, t), 2.75f + Mathf.Sin(t * Mathf.PI) * 0.35f + (float)rng.NextDouble() * 0.3f, 0.35f + (float)rng.NextDouble() * 0.5f);
                Ellipsoid(v, c, tr, p, new Vector3(0.85f, 0.65f, 1.1f) * (1f + (float)rng.NextDouble() * 0.3f), Color.Lerp(r1, r2, (float)rng.NextDouble()), 5, 8, r3, Quaternion.Euler(((float)rng.NextDouble() - 0.5f) * 20f, (float)rng.NextDouble() * 90f, 0f));
            }
            for (int k = 0; k < 6; k++)
            {
                var p = o + new Vector3(Mathf.Lerp(-1.8f, 1.8f, k / 5f), 4.2f + (float)rng.NextDouble() * 1.4f, 1.1f + (float)rng.NextDouble() * 0.5f);
                Ellipsoid(v, c, tr, p, new Vector3(1.1f, 0.9f, 1.0f) * (1f + (float)rng.NextDouble() * 0.3f), Color.Lerp(r1, r2, (float)rng.NextDouble()), 5, 8, r3);
            }
            // 使用者 2026-12-17：洞口要乾淨。原本的木門框、風鈴、陶罐、柴堆都拿掉，只留石頭圍出來的洞口。
            for (int i = 0; i < c.Count; i++) { var k = c[i]; k.a = 1f; c[i] = k; }
            var go = PetGlade.MeshObject(root, "CaveMouth", v, c, tr, propMat);
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            foreach (float sd in new[] { -1f, 1f }) PetArt.Solid(root, "MouthJamb", o + new Vector3(sd * 1.7f, 1.5f, 0.6f), new Vector3(0.9f, 3f, 1.6f));
        }
    }
}
