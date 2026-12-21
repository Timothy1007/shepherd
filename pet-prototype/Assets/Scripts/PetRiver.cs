using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    // Local x heads upstream. Positive z is the west bank.
    public static partial class PetRiver
    {
        // ── 溝在地圖上的位置 ──
        public static readonly Vector3 A = new Vector3(9.6f, -2.2f, 0.5f);    // 溝口（南）：溝底的高度 -2.2
        public const float Extension=24f;
        public static readonly Vector3 B = A + new Vector3(-3.2f,0,20.5f).normalized * (new Vector2(3.2f,20.5f).magnitude+Extension);     // 瀑布腳下（北）
        public static readonly Vector3 Origin = A;
        public static readonly float Length = Vector2.Distance(new Vector2(A.x, A.z), new Vector2(B.x, B.z));
        static readonly Quaternion Rot = Quaternion.LookRotation(Vector3.Cross((B - A).normalized, Vector3.up), Vector3.up);
        public static float Yaw => Rot.eulerAngles.y;
        /// <summary>溝的座標 → 世界座標。</summary>
        // V4.2 灰盒的河是彎的（PetRiver.WestV42.cs）；正式版照舊是直線。
        public static Vector3 W(Vector3 local) => PetRedEarth.WestV42 ? V42W(local) : Origin + Rot * local;
        public static Vector3 W(float x, float y, float z) => W(new Vector3(x, y, z));
        /// <summary>世界座標 → 溝的座標。</summary>
        public static Vector3 Lc(Vector3 world) => PetRedEarth.WestV42 ? V42Lc(world) : Quaternion.Inverse(Rot) * (world - Origin);

        // ── 溝的形狀（溝的座標）──
        // Local x runs upstream, negative z points to the village bank. Values are in metres.
        public const float HalfW = 5.8f, Water = 1.72f, BankHeight = 2.2f, Crest = 8.6f;
        public const float Ford = -7f, Launch = -2f, Dock = 36f, Downstream = -32f;
        // Beyond the southern play boundary, carry the channel around a sandstone shoulder.
        public const float ScenicEnd = -39f;
        public static float Bend(float along) => Mathf.SmoothStep(0, 3.9f, Mathf.InverseLerp(-23, -37, along));

        // The prepared terrain already extends six metres east. Leave room for the cliff face
        // and taper back to the old edge before the village and the south rim.
        public static float EastRim(float z)
        {
            if (PetRedEarth.WestV42) return V42EastRim;
            const float extra = 3.5f;
            float weight = Mathf.InverseLerp(-19, -11, z) * Mathf.InverseLerp(3, -4, z);
            return PetRedEarth.EastEdge + extra * Mathf.SmoothStep(0, 1, weight);
        }

        public static void GuardEastRim(Transform map, float height)
        {
            const float halfThickness = .3f;
            const int limit = (int)PetRedEarth.HalfD + 4;
            for (int z = -limit; z < limit;)
            {
                int end = z < -19 ? -19 : z >= 3 ? limit : z + 1;
                var a = new Vector3(EastRim(z), 2, z);
                var b = new Vector3(EastRim(end), 2, end);
                var normal = Vector3.Cross(Vector3.up, b - a).normalized;
                PetArt.Solid(map, "EdgeE", (a + b) * .5f + normal * halfThickness,
                    new Vector3(2 * halfThickness, height, (b - a).magnitude + .12f), Quaternion.LookRotation(b - a).eulerAngles.y);
                z = end;
            }
        }
        public static float Width(float x)
        {
            float main = Mathf.SmoothStep(3.1f, HalfW, Mathf.InverseLerp(Ford, 4f, x));
            return main + Mathf.SmoothStep(0, 1.9f, Mathf.InverseLerp(28f, Dock, x));
        }

        public static bool InTrench(Vector3 world, float pad = 0f)
        {
            var p = Lc(world);
            return p.x >= Downstream && p.x <= Length + pad && Mathf.Abs(p.z) <= Width(p.x) + pad;
        }

        public static bool NearTrench(Vector3 world, float pad) => InTrench(world, pad + 1.5f);

        public static float Carve(float x, float z, float h)
        {
            var p = Lc(new Vector3(x, Origin.y, z));
            float side = Mathf.Abs(p.z - Bend(p.x)), edge = side - Width(p.x);
            if (edge > 5f || p.x < ScenicEnd) return h;
            // Preserve a walkable apron on either bank. The upper river continues beyond the playable rim.
            float baseLevel = Mathf.SmoothStep(.32f, BankHeight, Mathf.InverseLerp(-1.05f, .4f, edge));
            float lip = Length - .5f + .15f * Mathf.Sin(p.z * 1.4f);
            float upper = Crest - .34f + Mathf.SmoothStep(0, 1.1f, Mathf.InverseLerp(1.4f, 2.6f, side));
            float level = Mathf.SmoothStep(baseLevel, upper, Mathf.InverseLerp(lip, lip + 1.12f, p.x));
            float apron = p.x < 10f ? 3f : 1.8f;
            return Mathf.SmoothStep(Origin.y + level, h, Mathf.InverseLerp(apron, 5f, edge));
        }
    }
}
