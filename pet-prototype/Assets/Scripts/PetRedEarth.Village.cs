using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    // 04 長影村（負責：Claude，見 AGENTS.md 2.1）。
    public static partial class PetRedEarth
    {
        // ───────── 乾河道的斷橋、聚落外圍 ─────────
        private static void Village(List<Vector3> v, List<Color> c, List<int> tr, Transform root, System.Random rng)
        {
            var ctr = OnGround(VillageC);
            var wall = Hex(0xA9583A); var white = Hex(0xEFE3CF); var black = Hex(0x2B2420); var thatch = Hex(0xC9A35A); var thatch2 = Hex(0xB08A45);
            // 荊棘圍籬：一圈亂亂的乾枝（西邊留一個入口）
            for (float a = 0f; a < Mathf.PI * 2f; a += 0.09f)
            {
                if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 200f)) < 14f) continue;
                var p = OnGround(ctr + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * VillageR);
                if (PetPhys.FlatDist(p, ShelterC) < 4.4f) continue;
                Shrub(v, c, tr, p, 0.55f + (float)rng.NextDouble() * 0.2f, rng);
            }
            // 長影族的遮棚屋（獨立模型）＋碰撞：六根柱子、中柱、睡台、大陶甕
            var sp = OnGround(ShelterC, -0.04f);
            var shelter = PetCozy.Spawn("LongShadowShelter", root, sp, 1f, ShelterYaw);
            var sq = Quaternion.Euler(0f, ShelterYaw, 0f);
            for (int i = 0; i < 6; i++)
            {
                float a = (90f + 60f * i) * Mathf.Deg2Rad;
                PetArt.SolidCylinder(root, "ShelterPole", sp + sq * new Vector3(2.9f * Mathf.Cos(a), 0f, -2.9f * Mathf.Sin(a)), 0.16f, 3.6f);   // Blender (x,y) → Unity (x,-z)
            }
            PetArt.SolidCylinder(root, "ShelterPole", sp, 0.2f, 5f);
            PetArt.Solid(root, "ShelterBed", sp + sq * new Vector3(0f, 0.3f, -1.85f), new Vector3(2.6f, 0.6f, 1.1f), ShelterYaw);
            foreach (var (x, y, s) in new[] { (-2.0f, -0.6f, 1.0f), (-2.3f, 0.3f, 0.8f), (2.1f, 0.4f, 0.9f) })
                PetArt.SolidCylinder(root, "ShelterJar", sp + sq * new Vector3(x, 0f, -y), 0.55f * s, 1.1f * s);
            if (shelter == null)   // 沒有模型時的退路：簡單的木架＋布頂
                Cyl(v, c, tr, sp + Vector3.up * 3.4f, 3.6f, 1.6f, Hex(0x9C4A32), 6, 0.05f);
            // 中間：牲口欄（照平背牛的尺寸，主角從欄杆下面鑽得過去）
            var pen = ctr + new Vector3(2.6f, 0f, -2.6f);
            for (float a = 0f; a < Mathf.PI * 2f; a += 0.4f)
            {
                if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 200f)) < 18f) continue;
                var p = OnGround(pen + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 2.1f);
                Cyl(v, c, tr, p, 0.08f, 1.5f, Hex(0x6A4A32), 5);
                var q = OnGround(pen + new Vector3(Mathf.Cos(a + 0.4f), 0f, Mathf.Sin(a + 0.4f)) * 2.1f);
                if (Mathf.Abs(Mathf.DeltaAngle((a + 0.4f) * Mathf.Rad2Deg, 200f)) >= 18f)
                {
                    var mid = (p + q) * 0.5f; var dir = q - p;
                    PetGlade.AddBox(v, c, tr, mid + Vector3.up * 1.35f, new Vector3(0.07f, 0.08f, dir.magnitude + 0.1f), Quaternion.LookRotation(dir), Hex(0x7A5A3E));
                    PetGlade.AddBox(v, c, tr, mid + Vector3.up * 0.85f, new Vector3(0.06f, 0.07f, dir.magnitude + 0.1f), Quaternion.LookRotation(dir), Hex(0x7A5A3E));
                }
            }
        }
    }
}
