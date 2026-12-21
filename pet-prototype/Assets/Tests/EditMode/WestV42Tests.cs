using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace PetProto.Tests
{
    /// <summary>西部 V4.2 灰盒（PetRedEarth.WestV42）：只看地形高度和河道座標，不蓋場景。</summary>
    public sealed class WestV42Tests
    {
        // 跟 PetPlayer 的 slopeLimit 50° 差不多：每 0.5 m 最多往上 0.6 m；往下不限（可以跳下去）。
        private const float Cell = 0.5f, Climb = 0.6f;
        private static readonly Vector2 RampBottom = new Vector2(-47.7f, 1.5f);
        private static readonly Vector2 VillageGate = new Vector2(25f, 3f);

        private static HashSet<Vector2Int> WalkFrom(Vector2 start)
        {
            float west = -PetRedEarth.WestReach, east = PetRedEarth.EastReach, north = 40f;
            var seen = new HashSet<Vector2Int>();
            var open = new Queue<Vector2Int>();
            var first = new Vector2Int(Mathf.RoundToInt(start.x / Cell), Mathf.RoundToInt(start.y / Cell));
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
                    // 南邊看不見的牆在崖腳往南 2 m
                    if (seen.Contains(next) || x < west || x > east || z < PetRedEarth.SouthLimit(x) - 2f || z > north) continue;
                    var p = new Vector3(x, 0f, z);
                    float h = PetRedEarth.Height(x, z);
                    if (PetRiver.InTrench(p) && h < -1f) continue;   // 掉進河道會被傳回岸上
                    if (h - here > Climb) continue;
                    seen.Add(next); open.Enqueue(next);
                }
            }
            return seen;
        }

        private static bool Has(HashSet<Vector2Int> cells, float x, float z) =>
            cells.Contains(new Vector2Int(Mathf.RoundToInt(x / Cell), Mathf.RoundToInt(z / Cell)));

        private static void WithV42(System.Action body)
        {
            bool vista = PetGame.VistaPreview;
            PetGame.VistaPreview = true;
            PetRedEarth.WestV42 = true;
            try { body(); }
            finally { PetRedEarth.WestV42 = false; PetGame.VistaPreview = vista; }
        }

        private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        [Test]
        public void OfficialMapKeepsTheOriginalLayout()
        {
            Assert.IsFalse(PetRedEarth.WestV42, "灰盒旗標預設要關著");
            Assert.AreEqual(new Vector3(3.4f, 0f, -11.4f), PetMural.WallC);
            Assert.AreEqual(PetRedEarth.HalfD, PetRedEarth.SouthReach);
            Assert.AreEqual(PetRedEarth.HalfW, PetRedEarth.WestReach);
            Assert.AreEqual(PetRedEarth.EastEdge, PetRedEarth.EastReach);
            Assert.AreEqual(new Vector3(-22f, 0f, 11f), PetRedEarth.MouthC);
            Assert.AreEqual(new Vector3(-16f, 0f, -9.7f), PetRedEarth.CreviceGate);
            Assert.AreEqual(new Vector3(18.4f, 0f, 9.5f), PetRedEarth.VillageC);
            // 正式版的河還是直線
            var local = new Vector3(30f, 1f, -2f);
            Assert.Less((PetRiver.Lc(PetRiver.W(local)) - local).magnitude, 1e-3f);
            Assert.AreEqual(PetRiver.Yaw, PetRiver.YawAt(30f));
        }

        [Test]
        public void ShiftedCaveGroupKeepsItsShape()
        {
            bool vista = PetGame.VistaPreview;
            PetGame.VistaPreview = true;
            try
            {
                // 洞口平台、觀景台、坡道中間、守火窟的縫和石門：灰盒搬過去以後高度要跟正式版一樣
                var spots = new[] { new Vector2(-21f, 6.5f), new Vector2(-17.55f, 6.25f), new Vector2(-22.75f, -0.75f), new Vector2(-12f, -1.25f), new Vector2(-17.5f, 1.5f), new Vector2(-16f, -9.7f) };
                var original = System.Array.ConvertAll(spots, s => PetRedEarth.Height(s.x, s.y));
                PetRedEarth.WestV42 = true;
                for (int i = 0; i < spots.Length; i++)
                    Assert.AreEqual(original[i], PetRedEarth.Height(spots[i].x - PetRedEarth.V42WestShift, spots[i].y), 0.35f, $"{spots[i]} 搬過去高度不一樣");
            }
            finally { PetRedEarth.WestV42 = false; PetGame.VistaPreview = vista; }
        }

        [Test]
        public void BentRiverKeepsTheFordAndItsLength()
        {
            var straight = new[] { new Vector3(-30f, 2f, 3f), new Vector3(PetRiver.Ford, 2.2f, 4f), new Vector3(PetRiver.Launch, 2.2f, -5.55f), new Vector3(6f, 0f, -2f) };
            var before = System.Array.ConvertAll(straight, PetRiver.W);
            var straightMid = PetRiver.W(new Vector3(20f, 0f, 0f));
            WithV42(() =>
            {
                // 渡口那段（河道座標 x ≤ 8）一公分都不動：跳石、造筏灘、OchreFord 模型都在這裡
                for (int i = 0; i < straight.Length; i++)
                    Assert.Less((PetRiver.W(straight[i]) - before[i]).magnitude, 0.01f, $"{straight[i]} 動到了");
                // 彎的那段來回換算要對得上（木筏、跳石、水面都靠它）
                foreach (var local in new[] { new Vector3(15f, 1f, 3f), new Vector3(PetRiver.Dock, 2f, -5.6f), new Vector3(PetRiver.Length, 8f, 1f), new Vector3(55f, 9f, -1f) })
                    Assert.Less((PetRiver.Lc(PetRiver.W(local)) - local).magnitude, 0.25f, $"{local} 換算對不上");   // 彎道每 1 m 取一個點，急彎內側（棧橋）差十幾公分
                // 河真的彎了：中段比直線往東鼓出 3 m 以上，瀑潭往西回來
                var bulge = PetRiver.W(new Vector3(20f, 0f, 0f));
                Assert.Greater(bulge.x, straightMid.x + 3f, "河沒有往東彎");
                Assert.Less(PetRiver.W(new Vector3(PetRiver.Dock, 0f, 0f)).x, bulge.x - 5f, "瀑潭沒有回到西邊");
            });
        }

        [Test]
        public void MainRouteAndLoopsAreWalkableButTheEastBankIsAcrossTheRiver()
        {
            WithV42(() =>
            {
                var walk = WalkFrom(RampBottom);
                var trail = PetRedEarth.V42Path;
                for (int i = 8; i < trail.Length && trail[i].x < 7f; i++)
                    Assert.IsTrue(Has(walk, trail[i].x, trail[i].y), $"主路 {trail[i]} 從坡底走不到");
                foreach (var p in PetRedEarth.V42MeadowLoop)
                    Assert.IsTrue(Has(walk, p.x, p.y), $"河灣迴路 {p} 從坡底走不到");
                foreach (var p in PetRedEarth.V42TreeLoop)
                    Assert.IsTrue(Has(walk, p.x, p.y), $"繞樹的支線 {p} 從坡底走不到");
                Assert.IsTrue(Has(walk, PetRedEarth.V42ZoneC.x, PetRedEarth.V42ZoneC.y), "壁畫廣場走不到");
                Assert.IsTrue(Has(walk, PetRedEarth.CreviceGate.x, PetRedEarth.CreviceGate.z), "守火窟石門走不到");
                // 斜坡（地形上；解謎前另外有石階擋著）一路走得到望台
                Assert.IsTrue(Has(walk, PetRedEarth.V42RampTop.x, PetRedEarth.V42RampTop.y), "斜坡頂走不到");
                Assert.IsTrue(Has(walk, PetRedEarth.V42Overlook.x, PetRedEarth.V42Overlook.y), "望台走不到");
                // 造筏灘、村口、主村都在東岸：只能從渡口跳石頭過去，走路（含往下跳）不行。
                Assert.IsFalse(Has(walk, 15.3f, -0.6f), "沒過渡口就走到造筏灘了");
                Assert.IsFalse(Has(walk, VillageGate.x, VillageGate.y), "沒過渡口就走到村口了");
                Assert.IsFalse(Has(walk, PetRedEarth.V42MainVillage.x, PetRedEarth.V42MainVillage.z), "從西岸走到主村了");
                Assert.IsFalse(Has(walk, 18f, -20f), "從河灣南邊繞到東岸了");
            });
        }

        [Test]
        public void VillageClimbsToTheMainVillage()
        {
            WithV42(() =>
            {
                var walk = WalkFrom(VillageGate);
                var trail = PetRedEarth.V42Path;
                for (int i = 0; i < trail.Length; i++)
                    if (trail[i].x > 20f) Assert.IsTrue(Has(walk, trail[i].x, trail[i].y), $"東岸的路 {trail[i]} 從村口走不到");
                var main = PetRedEarth.V42MainVillage;
                Assert.Greater(PetRedEarth.Height(main.x, main.z), 10f, "主村不在最高層");
                Assert.That(PetRedEarth.Height(38f, 17f), Is.InRange(3.5f, 6f), "中台高度不對");
            });
        }

        [Test]
        public void MuralCanyonIsAWindingSideTrip()
        {
            WithV42(() =>
            {
                var zone = PetRedEarth.V42ZoneC;
                var trail = PetRedEarth.V42Path;
                // 主路不會經過壁畫的推近範圍：只有走進谷裡才推近鏡頭、開始謎題
                for (int i = 8; i + 1 < trail.Length; i++)
                    Assert.Greater(SegmentDistance(zone, trail[i], trail[i + 1]), PetMural.ClearR + 2f, $"主路 {trail[i]}→{trail[i + 1]} 太靠近壁畫");
                // 下坡道到谷口前至少 25 m 的草坡
                float walked = 0f;
                for (int i = 8; i < PetRedEarth.V42TrailValleyIndex; i++) walked += Vector2.Distance(trail[i], trail[i + 1]);
                Assert.Greater(walked, 25f, "坡底到壁畫谷口太近");
                // 谷：中線上的谷底是平的；裡面那幾段兩側（半寬外 2 m）是高過 4 m 的岩壁；谷口沙地兩側的岩壁比較矮，不是兩扇門
                var spine = PetRedEarth.V42CanyonSpine;
                for (int i = 0; i < spine.Length; i++)
                    Assert.Less(Mathf.Abs(PetRedEarth.Height(spine[i].x, spine[i].y)), 0.4f, $"谷底 {spine[i]} 不平");
                float WallBeside(int i, float side)
                {
                    var dir = (spine[Mathf.Min(i + 1, spine.Length - 1)] - spine[Mathf.Max(i - 1, 0)]).normalized;
                    var w = spine[i] + new Vector2(dir.y, -dir.x) * side * (PetRedEarth.V42CanyonHalfWidth(i) + 3.5f);   // 過了落石坡和岩棚
                    return PetRedEarth.Height(w.x, w.y);
                }
                for (int i = 3; i < spine.Length - 2; i++)   // 最後兩點已經在壁畫廣場裡
                    foreach (float side in new[] { -1f, 1f })
                        Assert.Greater(WallBeside(i, side), 4f, $"谷裡 {spine[i]} 旁邊沒有岩壁");
                Assert.Less(Mathf.Max(WallBeside(1, -1f), WallBeside(1, 1f)), 4.5f, "谷口的岩壁太高，像一道門");
                // 不是一條直線：中線轉了彎，寬窄也有變化
                float maxTurn = 0f;
                for (int i = 1; i + 1 < spine.Length; i++)
                    maxTurn = Mathf.Max(maxTurn, Vector2.Angle(spine[i] - spine[i - 1], spine[i + 1] - spine[i]));
                Assert.Greater(maxTurn, 20f, "谷是一條直線");            });
        }

        [Test]
        public void MuralSitsAgainstTheCliffAndTheOverlookFacesAHigherBank()
        {
            WithV42(() =>
            {
                var behind = PetMural.ToWorld(new Vector3(0f, 0f, 2.5f));
                Assert.Greater(PetRedEarth.Height(behind.x, behind.z), 4f, "壁畫背後沒有崖");
                Assert.That(PetRedEarth.Height(PetRedEarth.V42BaobabHill.x, PetRedEarth.V42BaobabHill.y), Is.InRange(1.0f, 1.9f));
                foreach (var pit in PetMural.Pits)
                    Assert.Less(Mathf.Abs(PetRedEarth.Height(pit.P.x, pit.P.z) - PetMural.Floor), 0.25f, "顏料坑要在谷底的平地上");
                // 望台：比水面高 5 m 以上；正對面的東岸比望台高（之後有自由滑翔也飛不過去）
                var o = PetRedEarth.V42Overlook;
                float top = PetRedEarth.Height(o.x, o.y);
                Assert.Greater(top - (PetRiver.Origin.y + PetRiver.Water), 5f, "望台離水面太近");
                var local = PetRiver.Lc(new Vector3(o.x, 0f, o.y));
                var across = PetRiver.W(new Vector3(local.x, 0f, -PetRiver.Width(local.x) - 6f));
                Assert.Greater(PetRedEarth.Height(across.x, across.z), top, "對岸沒有比望台高");
            });
            Assert.AreEqual(new Vector3(3.4f, 0f, -11.4f), PetMural.WallC, "測試結束要關回正式版");
        }
    }
}
