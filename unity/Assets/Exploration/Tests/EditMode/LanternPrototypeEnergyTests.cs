using System.Linq;
using NUnit.Framework;
using Shepherd.Exploration.Lantern;
using UnityEngine;

namespace Shepherd.Exploration.Tests
{
    /// <summary>
    /// 提燈能量與雙態互動（2026-12-08）：能量消耗／恢復／耗盡／重新點亮門檻、放著也能開關、細微呼吸不動房間光與光圈、
    /// 記憶顯形內容熄燈淡出而進度保留、細部操作沒光暫停、沒錨定的平台站在上面有緩衝、錨定的平台沒光也穩定、第一次熄燈字幕只說一次、
    /// 三個年齡、正式遊戲不受影響（不耗能、沒有 QA 物件）。類別名稱以 LanternPrototype 開頭，跟著提燈原型的篩選一起跑。
    /// </summary>
    public sealed class LanternPrototypeEnergyTests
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

        private LanternPrototypeQA NewQa(bool energyQa)
        {
            root = new GameObject("EnergyTest");
            var qa = root.AddComponent<LanternPrototypeQA>();
            qa.LanternEnergyQA = energyQa;
            qa.Setup(false);
            qa.Step(Dt, ExploreInput.None);
            return qa;
        }

        private static void Run(LanternPrototypeQA qa, float seconds, LanternActionInput act = default(LanternActionInput))
        {
            int n = Mathf.CeilToInt(seconds / Dt);
            for (int i = 0; i < n; i++) qa.Step(Dt, ExploreInput.None, act);
        }

        private static void Aim(LanternPrototypeQA qa, Vector3 point)
        {
            var d = point - qa.Player.EyePosition;
            qa.Player.Teleport(qa.Player.transform.position, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
        }

        private static void StandAndFace(LanternPrototypeQA qa, Vector3 feet, Vector3 target)
        {
            qa.Player.Teleport(feet, 0f, 0f);
            Run(qa, 0.2f);
            Aim(qa, target);
            qa.Step(Dt, ExploreInput.None);
            Aim(qa, target);
            qa.Step(Dt, ExploreInput.None);
        }

        private static Vector3 O => LanternGraybox.EnergyQAOrigin;
        private static void Adult(LanternPrototypeQA qa) { qa.DebugSetAge(LanternPrototypeQA.MemoryAge.Adult); Run(qa, 1.5f); }

        [Test]
        public void EnergyLogic_DrainsRecoversWithDelay_AutoOffAtZero_RelightThreshold_LowWarnsOnce()
        {
            var e = new LanternEnergy();
            Assert.AreEqual(45f, e.DrainSeconds); Assert.AreEqual(30f, e.RechargeSeconds); Assert.AreEqual(0.15f, e.LowFraction, 1e-4f); Assert.AreEqual(0.25f, e.EmberCap, 1e-4f);
            for (int i = 0; i < 225; i++) e.Step(0.1f, true);    // 22.5 秒
            Assert.AreEqual(0.5f, e.Value, 0.01f, "45 秒從滿到空：22.5 秒剩一半");
            int lowEvents = 0, depleted = 0;
            for (int i = 0; i < 300 && depleted == 0; i++) { int r = e.Step(0.1f, true); if (r == 2) lowEvents++; if (r == 1) depleted++; }
            Assert.AreEqual(1, lowEvents, "偏低只提醒一次");
            Assert.AreEqual(1, depleted, "歸零回報一次耗盡");
            Assert.AreEqual(0f, e.Value); Assert.IsTrue(e.Fading); Assert.IsFalse(e.CanLight);
            e.Step(0.5f, false);
            Assert.AreEqual(0f, e.Value, "關燈後稍等一下才開始恢復");
            for (int i = 0; i < 20; i++) e.Step(0.1f, false);
            Assert.Greater(e.Value, 0.01f, "關著慢慢回");
            Assert.AreEqual(e.Value >= e.RelightMin, e.CanLight);
            for (int i = 0; i < 400; i++) e.Step(0.1f, false);
            Assert.AreEqual(e.EmberCap, e.Value, 1e-4f, "2026-12-09：自然恢復只回到餘燼（30 秒），不會回滿");
            Assert.IsTrue(e.CanLight);
            // 再往上只能靠做事（暖光旁休息、解開記憶）；錨定要花一截。
            e.Gain(0.5f);
            Assert.AreEqual(0.75f, e.Value, 1e-4f);
            Assert.IsTrue(e.Spend(0.25f)); Assert.AreEqual(0.5f, e.Value, 1e-4f);
            e.Value = 0.2f;
            Assert.IsFalse(e.Spend(0.25f), "不夠就不花"); Assert.AreEqual(0.2f, e.Value, 1e-4f);
            // 放著（省電）：耗電約三分之一。
            e.Value = 1f; e.Step(9f, true, true);
            Assert.AreEqual(1f - 9f * e.PlacedDrainScale / e.DrainSeconds, e.Value, 1e-4f, "放下時省電");
        }

        [Test]
        public void FormalGame_LanternUsesEnergy_ButHasNoEnergyQaObjects()
        {
            var qa = NewQa(false);
            Assert.IsTrue(qa.EnergyEnabled, "2026-12-08：耗電併入正式遊戲");
            Assert.AreSame(qa.Energy, qa.Rig.Energy);
            Assert.IsNull(qa.EnergyQA);
            Assert.IsNull(qa.World.EnergyQARoot, "正式遊戲沒有能量 QA 房間");
            Assert.IsFalse(qa.World.Marks.ContainsKey("EnergyQA"));
            Assert.IsFalse(qa.World.Root.GetComponentsInChildren<Transform>(true).Any(t => t.name.StartsWith("EQA_")), "沒有 QA 物件留在正式關卡");
            qa.Rig.SetOn(true);
            qa.Energy.Refill();
            Run(qa, 3f);
            Assert.AreEqual(1f - 3f / qa.Energy.DrainSeconds, qa.Energy.Value, 0.02f, "開著就消耗");
            Run(qa, 43f);
            Assert.IsFalse(qa.Rig.On, "耗盡會自己熄");
        }

        [Test]
        public void Hud_LanternIconTracksEnergy_OldCombatUiHidden_ShopRewardsGiveFire()
        {
            var qa = NewQa(false);
            qa.BuildUiForTest();
            Run(qa, 0.2f);
            Assert.IsTrue(qa.LanternHudVisible, "正式遊戲左下角有提燈圖示");
            qa.Energy.Value = 0.6f;
            Run(qa, 0.1f);
            Assert.AreEqual(qa.Energy.Value, qa.LanternHudFill, 0.02f, "圖示的火光＝燈火剩多少");
            qa.Energy.Value = 0.2f;
            Run(qa, 0.1f);
            Assert.AreEqual(qa.Energy.Value, qa.LanternHudFill, 0.02f);
            var all = qa.GetComponentsInChildren<Transform>(true);
            foreach (var n in new[] { "HealthBack", "EnergyBack" })
                Assert.IsFalse(all.First(t => t.name == n).gameObject.activeSelf, n + "（戰鬥原型的舊 UI）在正式遊戲裡藏起來");
            Assert.IsFalse(all.First(t => t.name == "Progress").GetComponent<UnityEngine.UI.Text>().enabled, "修復 x/y 藏起來");
            foreach (var n in new[] { "PromptBack", "ToastBack", "SubtitleBand" })
                Assert.IsFalse(all.First(t => t.name == n).GetComponent<UnityEngine.UI.Image>().enabled, n + "：文字不要背景");
            // 改衣店：開燈、縫紉機各給一截燈火（大衣不給）。
            qa.Energy.Value = 0.2f;
            qa.V2.Reward(LanternV2Puzzles.PowerReward);
            Assert.AreEqual(0.5f, qa.Energy.Value, 1e-3f, "開燈 +30%");
            qa.V2.Reward(LanternV2Puzzles.SewReward);
            Assert.AreEqual(0.8f, qa.Energy.Value, 1e-3f, "縫紉機 +30%");
        }

        [Test]
        public void EnergyOff_IsTheOldBehaviour()
        {
            root = new GameObject("EnergyTest");
            var qa = root.AddComponent<LanternPrototypeQA>();
            qa.EnergyEnabled = false;
            qa.Setup(false);
            Assert.IsNull(qa.Rig.Energy);
            qa.Rig.SetOn(true);
            Run(qa, 4f);
            Assert.IsTrue(qa.Rig.On, "不耗能、不會自己熄");
            Assert.AreEqual(1f, qa.Rig.Breath, "沒有呼吸");
        }

        [Test]
        public void EnergyQa_DrainsInHand_OnFloor_OnTable_ToggleWhilePlaced_EnergyNotResetByPickup()
        {
            var qa = NewQa(true);
            var p = qa.EnergyQA.Props;
            Assert.IsTrue(qa.World.InEnergyQA(qa.Player.transform.position), "從能量 QA 房間開始");
            Assert.AreSame(qa.Energy, qa.Rig.Energy);
            qa.Rig.SetOn(true);
            qa.Energy.Refill();
            Run(qa, 3f);
            Assert.AreEqual(1f - 3f / qa.Energy.DrainSeconds, qa.Energy.Value, 0.02f, "拿在手上：開著就消耗");

            p.FloorSpot.Use();
            Assert.IsTrue(qa.V2.LanternPlaced); Assert.IsTrue(qa.Rig.PlacedAt.HasValue);
            float v = qa.Energy.Value;
            Run(qa, 3f);
            Assert.AreEqual(v - 3f * qa.Energy.PlacedDrainScale / qa.Energy.DrainSeconds, qa.Energy.Value, 0.01f, "放在地上：省電模式，消耗比較慢");
            qa.ToggleLantern();
            Assert.IsFalse(qa.Rig.On, "放著也能直接關（不用先拿回來）");
            Assert.IsTrue(qa.V2.LanternPlaced);
            v = qa.Energy.Value;
            Run(qa, 2.6f);
            Assert.AreEqual(Mathf.Max(v, Mathf.Min(qa.Energy.EmberCap, v + 2f * qa.Energy.EmberCap / qa.Energy.RechargeSeconds)), qa.Energy.Value, 0.01f, "關著只會回到餘燼（現在比餘燼多：不會再回）");
            qa.ToggleLantern();
            Assert.IsTrue(qa.Rig.On, "放著也能直接開");

            v = qa.Energy.Value;
            qa.V2.PickUpLantern();
            Assert.IsFalse(qa.V2.LanternPlaced);
            Assert.AreEqual(v, qa.Energy.Value, 1e-4f, "拿起來不會重置能量");
            p.TableSpot.Use();
            Assert.IsTrue(qa.V2.LanternPlaced);
            Assert.Less((qa.V2.LanternSpot - p.TableSpotAt).sqrMagnitude, 0.01f, "放在桌上");
            v = qa.Energy.Value;
            Run(qa, 3f);
            Assert.AreEqual(v - 3f * qa.Energy.PlacedDrainScale / qa.Energy.DrainSeconds, qa.Energy.Value, 0.01f, "放在桌上：一樣省電");
            qa.V2.PickUpLantern();
            v = qa.Energy.Value;
            qa.GoTo("HomeQA");   // 不存在的標記：不動
            qa.GoTo("EnergyQA");
            Assert.AreEqual(v, qa.Energy.Value, 1e-4f, "換位置不會重置能量");
        }

        [Test]
        public void EnergyQa_AutoOffAtZero_FadesSlowly_RefusesRelightUntilThreshold_ThenRelights()
        {
            var qa = NewQa(true);
            qa.Rig.SetOn(true);
            Run(qa, 0.5f);
            float full = qa.Rig.CurrentRadius;
            qa.Energy.Value = 0.03f;
            Run(qa, 0.03f * qa.Energy.DrainSeconds + 0.1f);   // 剩 3%：很快就耗盡
            Assert.IsFalse(qa.Rig.On, "歸零自動熄滅");
            Assert.AreEqual(1, qa.Energy.Depletions);
            Assert.Greater(qa.Rig.CurrentRadius, 0.05f, "光圈慢慢收合，不是一下子黑掉");
            Assert.Less(qa.Rig.CurrentRadius, full);
            Run(qa, 2f);
            Assert.AreEqual(0f, qa.Rig.CurrentRadius, 1e-3f, "最後收到 0");
            qa.ToggleLantern();
            Assert.IsFalse(qa.Rig.On, "能量太低：點不亮");
            Assert.AreEqual(1, qa.RelightRefused);
            Run(qa, 0.6f + qa.Energy.RelightMin / qa.Energy.EmberCap * qa.Energy.RechargeSeconds + 0.3f);   // 慢慢回到可以點亮的門檻
            Assert.IsTrue(qa.Energy.CanLight);
            qa.ToggleLantern();
            Assert.IsTrue(qa.Rig.On, "部分恢復後可以重新點亮");
            Run(qa, 0.5f);
            Assert.Greater(qa.Rig.CurrentRadius, 0.5f);
        }

        [Test]
        public void EnergyQa_LowWarning_RaisesLanternAndContractsRadiusOneWay()
        {
            var qa = NewQa(true);
            qa.Rig.SetOn(true);
            Run(qa, 0.5f);
            float full = qa.Rig.CurrentRadius;
            qa.Energy.Value = 0.16f;
            Run(qa, 0.6f);
            Assert.IsTrue(qa.Energy.Low);
            Assert.AreEqual(1, qa.Energy.LowWarnings, "偏低提醒一次");
            Run(qa, 0.5f);
            Assert.Greater(qa.Rig.LanternShown, 0.3f, "提燈舉進畫面讓人看到它變弱");
            float r1 = qa.Rig.CurrentRadius;
            Assert.Less(r1, full, "偏低：光圈收一點");
            Run(qa, 1f);
            Assert.LessOrEqual(qa.Rig.CurrentRadius, r1 + 1e-4f, "只會單向變小，不會忽大忽小");
            Assert.AreEqual(1, qa.Energy.LowWarnings, "不會一直提醒");
        }

        [Test]
        public void Breathing_IsSubtle_OnlyOnTheLanternGlow_RoomLightAndRevealRadiusStayStable()
        {
            var qa = NewQa(true);
            qa.Rig.SetOn(true);
            qa.Energy.DrainSeconds = 100000f;   // 量呼吸時不要掉到偏低
            Run(qa, 1f);
            float bMin = 9f, bMax = -9f, iMin = 9f, iMax = -9f, rMin = 9f, rMax = -9f;
            for (int i = 0; i < 300; i++)   // 10 秒
            {
                qa.Step(Dt, ExploreInput.None);
                bMin = Mathf.Min(bMin, qa.Rig.Breath); bMax = Mathf.Max(bMax, qa.Rig.Breath);
                iMin = Mathf.Min(iMin, qa.Rig.Light.intensity); iMax = Mathf.Max(iMax, qa.Rig.Light.intensity);
                rMin = Mathf.Min(rMin, qa.Rig.CurrentRadius); rMax = Mathf.Max(rMax, qa.Rig.CurrentRadius);
            }
            Assert.LessOrEqual(bMax, 1.0001f);
            Assert.GreaterOrEqual(bMin, 1f - 2f * qa.Rig.BreathAmplitude - 1e-3f, "幅度約 ±4%");
            Assert.Greater(bMax - bMin, 0.03f, "看得出來在呼吸");
            Assert.Less(iMax - iMin, 1e-3f, "點光源亮度不呼吸（房間、影子不會閃）");
            Assert.Less(rMax - rMin, 1e-3f, "光圈（顯形範圍）不呼吸");
            // 偏低：呼吸明顯一點。
            qa.Energy.Value = 0.05f;
            float lMin = 9f, lMax = -9f;
            for (int i = 0; i < 150; i++) { qa.Step(Dt, ExploreInput.None); lMin = Mathf.Min(lMin, qa.Rig.Breath); lMax = Mathf.Max(lMax, qa.Rig.Breath); }
            Assert.Greater(lMax - lMin, bMax - bMin, "偏低時呼吸收縮略明顯");
        }

        [Test]
        public void MemoryNote_FadesWhenDark_StillHeld_ResumesOnRelight_FirstDarkLineOnce()
        {
            var qa = NewQa(true);
            var note = qa.EnergyQA.Props.Note;
            qa.Rig.SetOn(true);
            Run(qa, 0.5f);
            qa.BeginInspect(note);
            Run(qa, 1f);
            Assert.AreEqual(1f, qa.MemoryLayerAlpha, 1e-3f);
            string lit = qa.InspectPageText(note, 0);
            StringAssert.Contains(note.Pages[0], lit);
            StringAssert.Contains(note.MemoryPages[0], lit, "有光：記憶內容浮現");
            Assert.AreEqual(1, note.MemorySeenMask & 1);
            qa.NextPage(1);
            Run(qa, 0.3f);
            int shownBefore = qa.Subtitles.Shown;
            qa.ToggleLantern();
            Run(qa, 1f);
            Assert.AreSame(note, qa.Inspecting, "熄燈後仍拿著、仍在看");
            Assert.AreEqual(0f, qa.MemoryLayerAlpha, 1e-3f, "記憶內容淡出");
            string dark = qa.InspectPageText(note, 1);
            StringAssert.Contains(note.Pages[1], dark, "紙上的字仍看得到");
            StringAssert.DoesNotContain(note.MemoryPages[1], dark);
            StringAssert.Contains(note.FadedText, dark);
            Assert.AreEqual(shownBefore + 1, qa.Subtitles.Shown, "第一次在需要提燈的動作中熄燈：說一句");
            StringAssert.Contains(LanternPrototypeQA.FirstDarkLine, qa.Subtitles.Visible);
            Assert.AreEqual(1, qa.InspectPage, "進度（頁數）不丟");
            Run(qa, 2.6f);
            qa.ToggleLantern();
            Run(qa, 1f);
            Assert.AreEqual(1f, qa.MemoryLayerAlpha, 1e-3f, "燈亮回來：接著看");
            Assert.AreEqual(3, note.MemorySeenMask, "兩頁都在光下看過");
            qa.ToggleLantern();
            Run(qa, 0.5f);
            Assert.AreEqual(shownBefore + 1, qa.Subtitles.Shown, "第一次熄燈字幕只說一次");
            Assert.AreEqual(3, note.MemorySeenMask, "熄燈不會清掉看過的頁");
        }

        [Test]
        public void FineOperation_PausesInTheDark_NeverFails_ResumesAndCompletes()
        {
            var qa = NewQa(true);
            Adult(qa);
            var e = qa.EnergyQA;
            var dial = e.Props.FineDial.transform.position;
            qa.Rig.SetOn(true);
            StandAndFace(qa, new Vector3(dial.x, O.y + 0.05f, dial.z - 1.2f), dial);
            Run(qa, 0.5f);
            Assert.AreSame(e.Props.FineDial, qa.Actions.Aimed, "瞄得到刻度盤");
            var hold = new LanternActionInput { Interact = true };
            Run(qa, 1.5f, hold);
            Assert.AreEqual(0.5f, e.FineProgress, 0.06f, "有光：按住 E 前進");
            qa.ToggleLantern();
            Run(qa, 0.5f, hold);
            float paused = e.FineProgress;
            Run(qa, 1f, hold);
            Assert.IsTrue(e.FinePausedByDark, "沒光：暫停");
            Assert.AreEqual(paused, e.FineProgress, 1e-4f, "不前進也不倒退");
            Assert.IsFalse(e.FineDone);
            Run(qa, 0.2f);
            Run(qa, 2.6f);
            qa.ToggleLantern();
            Run(qa, 0.5f);
            Run(qa, 2.5f, hold);
            Assert.IsTrue(e.FineDone, "燈亮回來：接著做完");
        }

        [Test]
        public void LooseStructure_StandingOn_WarnsAndBuffers_AnchoredStaysStable_NotStandingVanishesFast()
        {
            var qa = NewQa(true);
            Adult(qa);
            var e = qa.EnergyQA;
            var loose = e.Props.Loose;
            var top = loose.Solid.bounds;
            qa.Rig.SetOn(true);
            StandAndFace(qa, new Vector3(top.center.x, O.y + 0.05f, top.min.z - 1.0f), top.center);
            Run(qa, 0.5f);
            Assert.IsTrue(loose.Present, "照到：平台存在");
            // 不站在上面：熄燈約 0.4 秒就消失（舊規則不變）。
            qa.ToggleLantern();
            Run(qa, 0.6f);
            Assert.IsFalse(loose.Present, "沒站在上面：照舊很快消失");
            Run(qa, 2.2f);
            qa.ToggleLantern();
            Run(qa, 0.5f);
            Assert.IsTrue(loose.Present);
            // 站在上面：熄燈先警告、緩衝約 2.5 秒才消失。
            qa.Player.Teleport(new Vector3(top.center.x, top.max.y + 0.05f, top.center.z), 180f, 65f);
            Run(qa, 0.5f);
            Assert.IsTrue(e.StandingOn(loose), "站上平台");
            Assert.IsTrue(loose.Lit, "站在上面低頭時提燈照得到腳下的平台");
            Assert.IsTrue(loose.Present);
            qa.ToggleLantern();
            Run(qa, 1.2f);
            Assert.IsTrue(loose.Buffering, "站在上面：先不穩（緩衝）");
            Assert.IsTrue(loose.Present, "不會一下子掉下去");
            Assert.AreEqual(1, e.StandWarnings, "有警告");
            Assert.Greater(loose.Instability, 0.2f);
            Run(qa, 2f);
            Assert.IsFalse(loose.Present, "緩衝結束才消失");
            Run(qa, 1f);
            Assert.Less(qa.Player.transform.position.y, top.max.y - 0.2f, "慢慢落回地上（0.5 m，不會死、不會卡住）");

            // 錨定的平台：沒光也一直在。
            var anc = e.Props.Anchorable;
            var at = anc.Solid.bounds;
            Run(qa, 2.6f);
            qa.ToggleLantern();
            StandAndFace(qa, new Vector3(at.center.x, O.y + 0.05f, at.min.z - 1.0f), at.center);
            Run(qa, 0.5f);
            Assert.IsTrue(anc.Present);
            e.Props.AnchorBtn.Use();
            Assert.IsTrue(anc.Anchored, "照到時可以錨定");
            qa.Player.Teleport(new Vector3(at.center.x, at.max.y + 0.05f, at.center.z), 180f, 65f);
            Run(qa, 0.3f);
            qa.ToggleLantern();
            Run(qa, 4f);
            Assert.IsTrue(anc.Present, "錨定：沒光也穩定");
            Assert.IsFalse(anc.Buffering);
            Assert.IsTrue(e.StandingOn(anc), "還站在上面");
        }

        [Test]
        public void AllThreeAges_DrainTheSame_PlaceAndPickUpWork_RadiusFollowsAge()
        {
            var qa = NewQa(true);
            var p = qa.EnergyQA.Props;
            float lastScale = -1f;
            foreach (var age in new[] { LanternPrototypeQA.MemoryAge.Child, LanternPrototypeQA.MemoryAge.Teen, LanternPrototypeQA.MemoryAge.Adult })
            {
                qa.DebugSetAge(age);
                Run(qa, 1.5f);
                Assert.AreNotEqual(lastScale, qa.Rig.RadiusScale, age + "：光圈跟著年齡");
                lastScale = qa.Rig.RadiusScale;
                qa.Energy.Refill();
                qa.Rig.SetOn(true);
                Run(qa, 3f);
                Assert.AreEqual(1f - 3f / qa.Energy.DrainSeconds, qa.Energy.Value, 0.02f, age + "：消耗速度和年齡無關");
                p.FloorSpot.Use();
                Assert.IsTrue(qa.V2.LanternPlaced, age + "：放得下");
                Run(qa, 0.3f);
                qa.V2.PickUpLantern();
                Assert.IsFalse(qa.V2.LanternPlaced, age + "：拿得回來");
            }
        }

        [Test]
        public void PhysicalInteractions_WorkInTheDark()
        {
            var qa = NewQa(true);
            Adult(qa);
            var p = qa.EnergyQA.Props;
            qa.Rig.SetOn(false);
            Run(qa, 1f);
            Assert.AreEqual(0f, qa.Rig.CurrentRadius, 1e-3f);
            p.Drawer.Toggle();
            Run(qa, 1f);
            Assert.IsTrue(p.Drawer.IsOpen, "抽屜沒光也打得開");
            var cupAt = p.Cup.transform.position;
            StandAndFace(qa, new Vector3(cupAt.x, O.y + 0.05f, cupAt.z - 0.9f), cupAt);
            Run(qa, 0.3f);
            Assert.AreSame(p.Cup, qa.Actions.Aimed, "沒光也瞄得到杯子");
            qa.Step(Dt, ExploreInput.None, LanternActionInput.None);
            qa.Step(Dt, ExploreInput.None, new LanternActionInput { Interact = true });
            qa.Step(Dt, ExploreInput.None, LanternActionInput.None);
            Assert.AreSame(p.Cup, qa.Actions.Carrying, "沒光也拿得起來");
        }
    }
}
