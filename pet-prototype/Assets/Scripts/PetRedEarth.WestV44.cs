using UnityEngine;

namespace PetProto
{
    public static partial class PetRedEarth
    {
        public static bool WestV44 { get; set; }

        // Align the gravel, meadow fringe and actual channel with the first two V43Spine points.
        public static float WashAxis44(float z)
        {
            return -24.5f + .65f * (1 - Smooth(-4, 1.5f, z)) - .5f * Smooth(1.5f, 6, z)
                - 1.35f * Smooth(6, 10, z) + .24f * Mathf.Sin((z-1.5f)*1.3f);
        }

        // Broad elliptical shoulders with flat summits keep the roots and rock bases seated.
        private static float Bank44(float x, float z, float cx, float cz, float rx, float rz)
        {
            return 1 - Smooth(.09f, 1, Sq((x-cx)/rx) + Sq((z-cz)/rz));
        }

        private static float Relief44(float x, float z, float h)
        {
            if (x < -46 || x > 5 || z < -30 || z > 11) return h;
            float rise = 0;
            if (z < 9)
            {
                // Talus fans under the canyon fins, leaving a saddle open at the entrance.
                rise += 1.85f * Bank44(x,z,-36,2,8,6.8f) + 1.6f * Bank44(x,z,-19,3,5.6f,5.8f);
                rise += .76f * Bank44(x,z,-30,3,4.6f,4.7f);
            }
            // Preserve the low camera-side ledge along the inside of the first turn.
            rise *= 1 - Smooth(-2.5f, .65f, z) * (1 - Smooth(-27, -23, x));
            if (z < 0)
            {
                // Stagger the ridges to reveal the hollow when cresting the meadow.
                rise += 1.45f * Bank44(x,z,-32,-11,9,6) + .98f * Bank44(x,z,-22,-6,6.7f,4.8f);
                rise += 1.32f * Bank44(x,z,-12,-14,8,7) + 1.5f * Bank44(x,z,-3,-22,7,7);
                rise += .92f * Bank44(x,z,-22,-19,8,5) + .63f * Bank44(x,z,-7,-6,5,4);
                rise -= .3f * Bank44(x,z,-21,-12,5,4);
            }
            if (x > -31 && x < -19 && z > -5)
            {
                float width = 2.05f + .35f*Mathf.Sin(z*1.1f);
                float bed = 1-Smooth(.22f,width,Mathf.Abs(x-WashAxis44(z)));
                rise -= .37f * bed * Smooth(-5,-1,z) * (1-Smooth(6,10,z));
            }
            // Keep the running line calm. Preserve the hollow, roots and side trails.
            if (z > -9 && z < 1)
            {
                float distance = float.MaxValue;
                for (int i = 8; i < 16; i++)
                    distance = Mathf.Min(distance, SegDist(new Vector2(x,z), V42Trail[i], V42Trail[i+1], out _));
                float shoulder = Smooth(1.25f, 4.8f, distance);
                rise *= Mathf.Lerp(.09f, 1, Mathf.Max(shoulder, Smooth(-1, 1, z)));
            }
            return h + rise;
        }
    }
}
