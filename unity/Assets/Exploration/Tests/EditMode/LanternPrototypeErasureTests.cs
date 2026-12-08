using System.Linq;
using NUnit.Framework;
using Shepherd.Exploration.Lantern;
using UnityEngine;

namespace Shepherd.Exploration.Tests
{
    /// <summary>
    /// 抹除＋失序＋回溯點＋褪色氛圍（2026-12-08 試玩確認後併入正式遊戲）：
    /// 街上不算、進屋門封住才開始；褪色時屋裡固定的燈熄掉、重新開始會還回去；失序滿了回到漂流瓶、失序變 50%。
    /// </summary>
    public sealed class LanternPrototypeErasureTests
    {
        private const float Dt = 1f / 30f;
        private GameObject root;

        [TearDown]
        public void TearDown()
        {
            if (root != null)
            {
                var qa = root.GetComponent<LanternPrototypeQA>();
                if (qa != null) qa.Shutdown();
                Object.DestroyImmediate(root);
            }
            root = null;
            LanternReveal.Clear();
        }

        private LanternPrototypeQA NewQa()
        {
            root = new GameObject("ErasureTest");
            var qa = root.AddComponent<LanternPrototypeQA>();
            qa.Setup(false);
            qa.Step(Dt, ExploreInput.None);
            return qa;
        }

        private static void Run(LanternPrototypeQA qa, float seconds)
        {
            int n = Mathf.CeilToInt(seconds / Dt);
            for (int i = 0; i < n; i++) qa.Step(Dt, ExploreInput.None);
        }

        private static Light[] StaticLights(LanternPrototypeQA qa) =>
            qa.World.V2Root.GetComponentsInChildren<Light>(true)
                .Where(l => !qa.World.AnomalyLights.Contains(l) && !(l.transform.parent != null && l.transform.parent.name.StartsWith("QA_")))
                .ToArray();

        [Test]
        public void Erasure_WaitsUntilTheFrontDoorSeals_ThenStarts()
        {
            var qa = NewQa();
            Assert.IsTrue(qa.ErasureEnabled, "正式遊戲開著");
            Assert.AreEqual(5, qa.Erasables.Count, "餐廳／客廳五件會被抹除的東西");
            Assert.IsFalse(qa.World.V2Sealed);
            Assert.IsFalse(qa.ErasureActive, "還沒進屋：不抹除");
            var before = qa.Erasables.Select(e => e.Progress).ToArray();
            Run(qa, 5f);
            CollectionAssert.AreEqual(before, qa.Erasables.Select(e => e.Progress).ToArray(), "門還沒封住：進度不動");
            Assert.AreEqual(0f, qa.Disorder, "失序也不累積");

            qa.GoTo("V2Dining");
            Run(qa, 2f);
            Assert.IsTrue(qa.World.V2Sealed);
            Assert.IsTrue(qa.ErasureActive, "進屋門封住：開始");
            Assert.Greater(qa.Disorder, 0f, "失序開始累積");
            Run(qa, 10f);
            Assert.IsTrue(qa.Erasables.Where((e, i) => e.Progress > before[i] + 1e-4f).Any(), "至少有一件開始被抹掉");
        }

        [Test]
        public void FadedMood_TurnsTheHouseLampsOff_AndRestartGivesThemBack()
        {
            var qa = NewQa();
            int onBefore = StaticLights(qa).Count(l => l.enabled);
            Assert.Greater(onBefore, 0, "街上：屋裡的燈照原樣");
            Assert.AreEqual(1f, qa.World.V2LampScale);

            qa.GoTo("V2Dining");
            Run(qa, 1f);
            Assert.AreEqual(0, StaticLights(qa).Count(l => l.enabled), "褪色：壁爐兩側的壁燈、聚光、吊燈、檯燈都熄掉");
            Assert.AreEqual(LanternPrototypeQA.FadedLampScale, qa.World.V2LampScale, 1e-4f);
            Assert.AreEqual(LanternPrototypeQA.FadedFogDensity, RenderSettings.fogDensity, 1e-4f, "灰霧吃掉遠處");

            qa.StartV2();
            Run(qa, 0.5f);
            Assert.IsFalse(qa.ErasureActive, "重新開始：回到街上");
            Assert.Greater(StaticLights(qa).Count(l => l.enabled), 0, "燈照原樣");
            Assert.AreEqual(1f, qa.World.V2LampScale);
            Assert.AreEqual(5, qa.Erasables.Count, "房子重建後抹除的東西重新接上");
            Assert.IsTrue(qa.Erasables.All(e => e != null && !e.Anchored));
            Assert.AreEqual(LanternPrototypeQA.AnchorsPerRun, qa.AnchorsLeft, "錨補滿");
        }

        [Test]
        public void DisorderFull_WhitesOut_ReturnsToTheDriftBottle_At50()
        {
            var qa = NewQa();
            qa.GoTo("V2Dining");
            Run(qa, 1f);
            Assert.IsTrue(qa.ErasureActive);
            var bottle = qa.Checkpoints[0];
            Assert.AreEqual("漂流瓶", bottle.Label);
            qa.ForceDisorderFull();
            Run(qa, 1.5f);
            var d = qa.Player.transform.position - bottle.Pos; d.y = 0f;
            Assert.Less(d.magnitude, 0.3f, "回到漂流瓶旁邊");
            Assert.AreEqual(LanternPrototypeQA.DisorderAfterReturn, qa.Disorder, 1f, "失序降到 50%");
            Run(qa, 2.5f);
            Assert.IsFalse(qa.Returning, "白光退掉");
        }
    }
}
