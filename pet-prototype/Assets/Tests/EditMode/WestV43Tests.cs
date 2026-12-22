using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace PetProto.Tests
{
    /// <summary>西部 V4.3 灰盒（PetRedEarth.WestV43，疊在 V4.2 上）：只看地形高度和擺放資料，不蓋場景。</summary>
    [TestFixture(false), TestFixture(true)]
    public sealed class WestV43Tests
    {
        // 跟 WestV42Tests 一樣：每 0.5 m 最多往上 0.6 m（PetPlayer slopeLimit 50°）；往下不限（可以跳下去）。
        private const float Cell = 0.5f, Climb = 0.6f;
        private static readonly Vector2 RampBottom = new Vector2(-47.7f, 1.5f);
        // 鏡頭：西南 15 m、高 13 m 左右，視線每往西南 1 m 升約 0.82 m；角色胸口約離地 1 m。
        private const float SightRise = 0.82f, Chest = 1f;

        private readonly bool relief;
        public WestV43Tests(bool relief) { this.relief = relief; }

        private void WithV43(System.Action body)
        {
            bool vista = PetGame.VistaPreview;
            PetGame.VistaPreview = true;
            PetRedEarth.WestV42 = true;
            PetRedEarth.WestV43 = true;
            PetRedEarth.WestV44 = relief;
            try { body(); }
            finally { PetRedEarth.WestV44 = false; PetRedEarth.WestV43 = false; PetRedEarth.WestV42 = false; PetGame.VistaPreview = vista; }
        }

        private static Vector2Int CellOf(float x, float z) => new Vector2Int(Mathf.RoundToInt(x / Cell), Mathf.RoundToInt(z / Cell));

        /// <summary>從 start 走得到的格子；blocked 是擋路的物件（岩塊、封住的谷口）。</summary>
        private static HashSet<Vector2Int> WalkFrom(Vector2 start, System.Func<Vector2, bool> blocked)
        {
            float west = -PetRedEarth.WestReach, east = PetRedEarth.EastReach, north = 40f;
            var seen = new HashSet<Vector2Int>();
            var open = new Queue<Vector2Int>();
            var first = CellOf(start.x, start.y);
            seen.Add(first); open.Enqueue(first);
            var steps = new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
            while (open.Count > 0)
            {
                var at = open.Dequeue();
                float here = PetRedEarth.Height(at.x * Cell, at.y * Cell);
                foreach (var step in steps)
                {
                    var next = at + step;
                    float x = next.x * Cell, z = next.y * Cell;
                    if (seen.Contains(next) || x < west || x > east || z < PetRedEarth.SouthLimit(x) - 2f || z > north) continue;
                    if (blocked(new Vector2(x, z))) continue;
                    float h = PetRedEarth.Height(x, z);
                    if (PetRiver.InTrench(new Vector3(x, 0f, z)) && h < -1f) continue;
                    if (h - here > Climb) continue;
                    seen.Add(next); open.Enqueue(next);
                }
            }
            return seen;
        }

        private static bool Has(HashSet<Vector2Int> cells, Vector2 p) => cells.Contains(CellOf(p.x, p.y));

        // 捷徑兩端的岩塊（解謎前在），用圓近似：半徑 = 岩塊寬的一半
        private static bool InShortcutRock(Vector2 p)
        {
            foreach (var spot in PetRedEarth.V43ShortcutRockSpots)
                if (Vector2.Distance(p, spot) < PetRedEarth.V43ShortcutRockWidth * 0.5f) return true;
            return false;
        }

        // 谷口：把谷口沙地往裡 1～2.5 m 那條橫線整條封掉
        private static bool InCanyonMouth(Vector2 p) => p.y > 2.5f && p.y < 4f && p.x > -31f && p.x < -19f;

        /// <summary>谷底的取樣點：中線上，和中線兩側離谷邊 1.2 m 的地方。</summary>
        private static List<Vector2> FloorSamples()
        {
            var spine = PetRedEarth.V42CanyonSpine;
            var samples = new List<Vector2>();
            for (int i = 0; i + 1 < spine.Length; i++)
                for (float k = 0f; k < 1f; k += 0.2f)
                {
                    var c = Vector2.Lerp(spine[i], spine[i + 1], k);
                    var dir = (spine[i + 1] - spine[i]).normalized;
                    float half = Mathf.Lerp(PetRedEarth.V42CanyonHalfWidth(i), PetRedEarth.V42CanyonHalfWidth(i + 1), k) - 1.2f;
                    samples.Add(c);
                    samples.Add(c + new Vector2(dir.y, -dir.x) * half);
                    samples.Add(c - new Vector2(dir.y, -dir.x) * half);
                }
            return samples;
        }

        [Test]
        public void V42StaysAsItWasWhenV43IsOff()
        {
            Assert.IsFalse(PetRedEarth.WestV43, "V4.3 旗標預設要關著");
            bool vista = PetGame.VistaPreview;
            PetGame.VistaPreview = true;
            PetRedEarth.WestV42 = true;
            try
            {
                Assert.AreEqual(new Vector2(-21f, 5.5f), PetRedEarth.V42CanyonSpine[1], "V4.2 的谷中線被改了");
                Assert.AreEqual(45f, PetMural.WallYaw);
                Assert.AreEqual(6.5f, PetMural.FlatR);
            }
            finally { PetRedEarth.WestV42 = false; PetGame.VistaPreview = vista; }
            Assert.AreEqual(new Vector3(3.4f, 0f, -11.4f), PetMural.WallC, "正式版的壁畫位置被改了");
        }

        [Test]
        public void FoldedCanyonLeadsToTheTurnedMural()
        {
            WithV43(() =>
            {
                var spine = PetRedEarth.V42CanyonSpine;
                float length = 0f, turns = 0f;
                for (int i = 0; i + 1 < spine.Length; i++) length += Vector2.Distance(spine[i], spine[i + 1]);
                for (int i = 1; i + 1 < spine.Length; i++)
                    if (Vector2.Angle(spine[i] - spine[i - 1], spine[i + 1] - spine[i]) > 40f) turns++;
                Assert.That(length, Is.InRange(28f, 40f), "折谷長度不對（施工單約 30 m）");
                Assert.GreaterOrEqual(turns, 3f, "折谷要真的折三次以上");
                foreach (var p in spine)
                    Assert.Less(Mathf.Abs(PetRedEarth.Height(p.x, p.y)), 0.4f, $"谷底 {p} 不平");
                // 壁畫整組轉 −30°：牆中心約 (−7.5, 20.7)，正面朝 15°
                var wall = PetMural.WallC;
                Assert.Less(Vector2.Distance(new Vector2(wall.x, wall.z), new Vector2(-7.5f, 20.7f)), 0.3f, $"壁畫中心 {wall}");
                Assert.AreEqual(15f, PetMural.WallYaw);
                Assert.AreEqual(7f, PetMural.FlatR);
                Assert.AreEqual(9f, PetMural.ClearR);
                var behind = PetMural.ToWorld(new Vector3(0f, 0f, 2.5f));
                Assert.Greater(PetRedEarth.Height(behind.x, behind.z), 4f, "壁畫背後沒有崖");
                foreach (var pit in PetMural.Pits)
                    Assert.Less(Mathf.Abs(PetRedEarth.Height(pit.P.x, pit.P.z) - PetMural.Floor), 0.25f, "顏料坑要在谷底的平地上");
            });
        }

        [Test]
        public void PlazaIsReachedOnlyThroughTheCanyonUntilTheShortcutOpens()
        {
            WithV43(() =>
            {
                var plaza = PetRedEarth.V42ZoneC;
                // 平常：從坡底走谷口進得去
                var walk = WalkFrom(RampBottom, InShortcutRock);
                Assert.IsTrue(Has(walk, plaza), "從谷口走不到壁畫廣場");
                Assert.IsTrue(Has(walk, new Vector2(PetRedEarth.CreviceGate.x, PetRedEarth.CreviceGate.z)), "守火窟石門走不到");
                // 谷口封起來：丘陵、長崖、鏡頭那側的台階都不能切進谷裡
                var sealedMouth = WalkFrom(RampBottom, p => InShortcutRock(p) || InCanyonMouth(p));
                Assert.IsFalse(Has(sealedMouth, plaza), "不走谷口也進得了壁畫廣場");
                Assert.IsFalse(Has(sealedMouth, PetRedEarth.V42CanyonSpine[3]), "不走谷口也進得了折谷");
                // 解謎後岩塊移開：谷口封著也能從主路走捷徑進廣場
                var opened = WalkFrom(RampBottom, InCanyonMouth);
                Assert.IsTrue(Has(opened, plaza), "捷徑打開以後走不到壁畫廣場");
                // 谷兩邊的岩肩（鏡頭那側壓低的台階）從谷底爬不上去
                foreach (var shoulder in new[] { new Vector2(-18f, 6f), new Vector2(-20.5f, 10f), new Vector2(-31f, 9f) })
                    Assert.IsFalse(Has(walk, shoulder), $"岩肩 {shoulder} 走得上去");
            });
        }

        [Test]
        public void CameraSideRockLeavesTheCanyonFloorVisible()
        {
            WithV43(() =>
            {
                var toCamera = new Vector2(-0.70710678f, -0.70710678f);
                foreach (var p in FloorSamples())
                {
                    if (p.y < 2f) continue;   // 谷口沙地外面是草坡
                    for (float s = 0.5f; s <= 10f; s += 0.25f)
                    {
                        var q = p + toCamera * s;
                        float terrain = PetRedEarth.Height(q.x, q.y) - PetRedEarth.Height(p.x, p.y);
                        Assert.Less(terrain, Chest + SightRise * s + 0.3f, $"谷底 {p} 往鏡頭 {s:F1} m 的岩壁擋住角色（{terrain:F1} m）");
                    }
                    // 谷口雙岩（物件）也不能擋
                    foreach (var rock in PetRedEarth.V43MouthRocks)
                    {
                        var c = new Vector2(rock.x, rock.y);
                        float along = Vector2.Dot(c - p, toCamera);
                        float across = Mathf.Abs(Vector2.Dot(c - p, new Vector2(toCamera.y, -toCamera.x)));
                        if (along <= 0f || across > rock.z) continue;
                        float near = along - Mathf.Sqrt(rock.z * rock.z - across * across);
                        Assert.Less(rock.w, Chest + SightRise * near, $"谷口岩柱 {c} 擋住谷底 {p}");
                    }
                }
            });
        }

        [Test]
        public void MountainShoulderAndRunningLine()
        {
            if (!relief) return;
            WithV43(() =>
            {
                var path = PetRedEarth.V42Path;
                var axis = path[5] - path[4];
                var side = new Vector2(-axis.y, axis.x).normalized;
                for (int i = 1; i < 40; i++)
                {
                    float t = i / 40f;
                    var center = path[4] + axis*t + side*PetRedEarth.RampWobble(path[4], t);
                    for (float d = 1; d <= 4; d += .2f)
                    {
                        var edge = center - side*d;
                        Assert.GreaterOrEqual(PetRedEarth.Height(edge.x,edge.y), PetRedEarth.Height(center.x,center.y)-.1f);
                    }
                }
                for (int segment = 8; segment < 15; segment++)
                    for (int j = 0; j <= 20; j++)
                    {
                        var p = Vector2.Lerp(path[segment],path[segment+1],j/20f);
                        Assert.Less(Mathf.Abs(PetRedEarth.Height(p.x,p.y)), .22f);
                    }
            });
        }

        [Test]
        public void MeadowKeepsTheMainRouteAndSinksTheFlowerHollow()
        {
            var hollow = PetRedEarth.V43FlowerHollow;
            bool vista = PetGame.VistaPreview;
            PetGame.VistaPreview = true;
            PetRedEarth.WestV42 = true;
            float before;
            try { before = PetRedEarth.Height(hollow.x, hollow.y); }
            finally { PetRedEarth.WestV42 = false; PetGame.VistaPreview = vista; }
            WithV43(() =>
            {
                Assert.AreEqual(before - (relief ? .65f : .35f), PetRedEarth.Height(hollow.x, hollow.y), 0.03f, "暮星花窪深度異常");
                var walk = WalkFrom(RampBottom, InShortcutRock);
                var trail = PetRedEarth.V42Path;
                for (int i = 8; i < trail.Length && trail[i].x < 7f; i++)
                    Assert.IsTrue(Has(walk, trail[i]), $"主路 {trail[i]} 從坡底走不到");
                Assert.IsTrue(Has(walk, hollow), "暮星花窪走不到");
                Assert.IsFalse(Has(walk, new Vector2(15.3f, -0.6f)), "沒過渡口就走到造筏灘了");
            });
        }
    }
}
