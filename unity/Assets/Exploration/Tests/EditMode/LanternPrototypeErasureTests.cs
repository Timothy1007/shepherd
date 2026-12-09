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
                .Where(l => !qa.World.AnomalyLights.Contains(l) && !(l.transform.parent != null && l.transform.parent.name.StartsWith("QA_")) && !l.name.StartsWith(LanternGraybox.NightLightPrefix))
                .ToArray();

        [Test]
        public void Erasure_WaitsUntilTheFrontDoorSeals_ThenStarts()
        {
            var qa = NewQa();
            Assert.IsTrue(qa.ErasureEnabled, "正式遊戲開著");
            Assert.AreEqual(10, qa.Erasables.Count, "餐廳／客廳十件會被抹除的東西");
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
        public void Distortion_FollowsDisorder_AndFakesCrumble()
        {
            var qa = NewQa();
            Assert.Greater(qa.Distortions.Count, 10, "餐廳／客廳有一組錯位的東西");
            var slippers = qa.Distortions.First(d => d.Label == "拖鞋");
            var fakes = qa.Distortions.Where(d => d.Kind == LanternPrototypeQA.DistortKind.Fake).ToList();
            Assert.GreaterOrEqual(fakes.Count, 2, "至少兩件假的東西");
            Assert.IsTrue(fakes.All(f => !f.T.gameObject.activeSelf), "街上：假的東西不出現");

            qa.GoTo("V2Dining");
            qa.Rig.SetOn(false);
            Run(qa, 4f);
            Assert.Less(qa.Disorder, 30f);
            Assert.Less(slippers.Weight, 0.01f, "失序低：拖鞋還在地上");
            Assert.IsTrue(fakes.All(f => f.T.gameObject.activeSelf), "褪色：假的東西混在房子裡");

            qa.ForceDisorderFull();
            for (int i = 0; i < 600 && (qa.Returning || qa.Disorder > 90f); i++) qa.Step(Dt, ExploreInput.None);   // 抹白、回到回溯點、失序 50%
            Assert.AreEqual(50f, qa.Disorder, 2f);
            Run(qa, 6f);
            Assert.Greater(slippers.Weight, 0.5f, "失序過 30%：拖鞋飄起來");

            var fake = fakes[0];
            qa.RevealFakeForTest(fake);
            Run(qa, LanternPrototypeQA.FakeDissolveSeconds + 0.2f);
            Assert.IsTrue(fake.Gone, "照出來是假的：碎掉消失");
            Assert.IsFalse(fake.T.gameObject.activeSelf);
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
            Assert.AreEqual(10, qa.Erasables.Count, "房子重建後抹除的東西重新接上");
            Assert.IsTrue(qa.Erasables.All(e => e != null && !e.Anchored));
            Assert.AreEqual(LanternPrototypeQA.AnchorsPerRun, qa.AnchorsLeft, "錨補滿");
        }

        [Test]
        public void Anchoring_SpendsLanternFire_RestingAndMemoriesRefill()
        {
            var qa = NewQa();
            qa.GoTo("V2Dining");
            Run(qa, 1f);
            Assert.IsTrue(qa.AnchorPaysEnergy, "2026-12-09：錨定改成花燈火");
            var e = qa.Erasables.First(x => x.Label == "小茶几");
            var c = e.GetComponentInChildren<Renderer>().bounds.center;
            var table = qa.World.V2Root.GetComponentsInChildren<Transform>(true).First(t => t.name == "DN_Table").position;
            var dir = table - c; dir.y = 0f;
            var feet = c + dir.normalized * 1.2f; feet.y = qa.Player.transform.position.y;
            qa.Rig.SetOn(true);
            for (int i = 0; i < 3; i++)
            {
                qa.Player.Teleport(feet, 0f, 0f);
                var d = c - qa.Player.EyePosition;
                qa.Player.Teleport(feet, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
                Run(qa, 0.3f);
            }
            Assert.IsTrue(e.Lit, "照著小茶几");

            qa.Energy.Value = 0.2f;
            Assert.IsFalse(qa.AnchorErasable(e), "燈火不夠：錨不住");
            Assert.IsFalse(e.Anchored);
            qa.Energy.Value = 0.9f;
            Assert.IsTrue(qa.AnchorErasable(e));
            Assert.AreEqual(0.9f - LanternPrototypeQA.AnchorEnergyCost, qa.Energy.Value, 1e-3f, "用掉一截燈火");
            Assert.AreEqual(1, qa.AnchorsUsed);

            // 待在暖光旁：燈火慢慢補回來（開著燈也是淨增加）。
            qa.Energy.Value = 0.3f;
            Run(qa, 3f);
            Assert.IsTrue(qa.RestingAtAnchor, "站在錨定回來的東西旁邊");
            Assert.Greater(qa.Energy.Value, 0.3f + 0.04f, "暖光旁慢慢補燈火");
            Run(qa, 30f);
            Assert.AreEqual(LanternPrototypeQA.EnergyRestCap, qa.Energy.Value, 0.01f, "暖光最多補到 60%，補滿要靠記憶");

            // 解開一段記憶：燈火補滿。
            qa.Energy.Value = 0.3f;
            qa.World.Events.Mark(LanternPrototypeQA.TableMemoryId);
            Run(qa, 0.1f);
            Assert.AreEqual(1f, qa.Energy.Value, 0.01f, "記憶回來，燈火補滿（開著燈，之後幾格照常消耗）");
            qa.Energy.Value = 0.3f;
            Run(qa, 0.5f);
            Assert.Less(qa.Energy.Value, 0.6f, "同一段記憶只補一次");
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
