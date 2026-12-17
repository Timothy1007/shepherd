using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    // 05 壁畫谷：谷裡的石頭、灌木、花叢（負責：Claude，見 AGENTS.md 2.1）。
    public static partial class PetRedEarth
    {
        /// <summary>壁畫谷裡的小東西：石頭、乾灌木、花叢，讓它像一塊有生態的地方，不是空地。</summary>
        private static void MuralEco(List<Vector3> v, List<Color> c, List<int> tr, Transform root, System.Random rng)
        {
            var red = PetMural.Pits[0].P; var yel = PetMural.Pits[1].P; var blu = PetMural.Pits[2].P;
            // 紅坑：山脊腳下被挖開的地方，崩下來的紅石頭
            foreach (var (dx, dz, s) in new[] { (-1.3f, 0.5f, 0.45f), (-1.1f, -0.7f, 0.3f), (-0.6f, 1.2f, 0.22f), (-1.7f, -0.1f, 0.6f) }) Rock(v, c, tr, OnGround(red + new Vector3(dx, 0f, dz), -0.05f), s, rng);
            Shrub(v, c, tr, OnGround(red + new Vector3(0.9f, 0f, 1.3f)), 0.5f, rng);
            // 黃坑：一片黃花
            foreach (var (dx, dz, n) in new[] { (-1.2f, 0.6f, 8), (1.1f, 0.9f, 6), (0.3f, -1.4f, 7), (-1.6f, -1.0f, 5), (2.2f, -0.6f, 4) }) PetMural.Flowers(v, c, tr, yel + new Vector3(dx, 0f, dz), n, rng);
            Shrub(v, c, tr, OnGround(yel + new Vector3(-2.1f, 0f, 1.6f)), 0.45f, rng);
            // 藍坑：河岸角落的灰石頭裡夾著藍礦
            foreach (var (dx, dz, s) in new[] { (1.2f, 0.4f, 0.5f), (0.9f, -0.9f, 0.35f), (-0.8f, -1.1f, 0.25f) }) Rock(v, c, tr, OnGround(blu + new Vector3(dx, 0f, dz), -0.05f), s, rng, true);
            Shrub(v, c, tr, OnGround(blu + new Vector3(-1.5f, 0f, 1.1f)), 0.4f, rng);
            // 水窪：滲水的石頭
            var pw = PetMural.PuddleC;
            foreach (var (dx, dz, s) in new[] { (-1.3f, -0.2f, 0.3f), (-1.0f, 0.8f, 0.22f), (0.9f, 0.9f, 0.18f) }) Rock(v, c, tr, OnGround(pw + new Vector3(dx, 0f, dz), -0.05f), s, rng, true);
            // 其他：零星的灌木、石頭、花
            for (int i = 0, made = 0; i < 80 && made < 14; i++)
            {
                var p = new Vector3(PetMural.ZoneC.x + ((float)rng.NextDouble() - 0.5f) * 13f, 0f, PetMural.ZoneC.y + ((float)rng.NextDouble() - 0.5f) * 13f);
                if (PetMural.Dist(p) > PetMural.ClearR || PetMural.Busy(p) || Slope(p) > 0.4f || TrailDist(p) < 1.6f || RiverDist(p) < 3f) continue;
                p = OnGround(p); made++;
                double k = rng.NextDouble();
                if (k < 0.4) Shrub(v, c, tr, p, 0.35f + (float)rng.NextDouble() * 0.25f, rng);
                else if (k < 0.75) Rock(v, c, tr, OnGround(p, -0.05f), 0.15f + (float)rng.NextDouble() * 0.3f, rng);
                else PetMural.Flowers(v, c, tr, p, 4, rng, 0.3f);
            }
        }
    }
}
