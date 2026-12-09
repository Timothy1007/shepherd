using System.Linq;
using NUnit.Framework;
using Shepherd.Exploration.Lantern;
using UnityEngine;

namespace Shepherd.Exploration.Tests
{
    /// <summary>
    /// 一樓共用互動底座（Phase 1，2026-12-08）：開關（冰箱門、抽屜、盒蓋、鍋蓋）、拿起／放下／放回、近看、
    /// 容器與高度的可及性、事件狀態（長大不清）、一次性記憶事件、純文字字幕，以及正式廚房的餅乾鐵盒。
    /// 類別名稱以 LanternPrototype 開頭，跟著提燈原型的篩選一起跑。
    /// </summary>
    public sealed class LanternPrototypeHomeInteractTests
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

        private LanternPrototypeQA NewQa(bool homeQA)
        {
            root = new GameObject("HomeInteractTest");
            var qa = root.AddComponent<LanternPrototypeQA>();
            qa.HomeInteractQA = homeQA;
            qa.Setup(false);
            qa.Step(Dt, ExploreInput.None);
            return qa;
        }

        private static void Settle(LanternPrototypeQA qa, int n = 45) { for (int i = 0; i < n; i++) qa.Step(Dt, ExploreInput.None); }

        private static void Press(LanternPrototypeQA qa)
        {
            qa.Step(Dt, ExploreInput.None, LanternActionInput.None);
            qa.Step(Dt, ExploreInput.None, new LanternActionInput { Interact = true });
            qa.Step(Dt, ExploreInput.None, LanternActionInput.None);
        }

        /// <summary>站在 target 前方（toward 方向的反面）dist 公尺，看著它，走一格讓瞄準更新。</summary>
        private static void Face(LanternPrototypeQA qa, Vector3 target, Vector3 from)
        {
            qa.Player.Teleport(new Vector3(from.x, from.y, from.z), 0f, 0f);
            qa.Step(Dt, ExploreInput.None);
            Aim(qa, target);
            qa.Step(Dt, ExploreInput.None);
            Aim(qa, target);
        }

        private static void Aim(LanternPrototypeQA qa, Vector3 point)
        {
            var d = point - qa.Player.EyePosition;
            qa.Player.Teleport(qa.Player.transform.position, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
        }

        private static Vector3 Center(Component c) => c.GetComponentInChildren<Collider>().bounds.center;
        private static Vector3 O => LanternGraybox.HomeQAOrigin;

        [Test]
        public void QaRoom_StartsInTheTestRoom_AwayFromTheRealHouse()
        {
            var qa = NewQa(true);
            Assert.IsNotNull(qa.World.HomeQA, "QA 房間蓋好了");
            Assert.IsNotNull(qa.HomeQA, "QA 面板接上了");
            Assert.IsTrue(qa.World.InHomeQA(qa.Player.transform.position), "從 QA 房間開始");
            Assert.IsFalse(qa.World.V2Bounds.Intersects(qa.World.HomeQABounds), "QA 房間不和正式房子重疊");
        }

        [Test]
        public void FridgeDoor_OpensWithE_FoodBoxInsideOnlyReachableWhenOpen_TakeLookPutBack()
        {
            var qa = NewQa(true);
            var p = qa.World.HomeQA;
            var food = p.FoodBox;
            var stand = O + new Vector3(1.0f, 0.05f, 6.9f);
            Face(qa, Center(food), stand);
            Assert.AreSame(p.FridgeDoor, qa.Actions.Aimed, "門關著：對著裡面的保鮮盒，瞄到的是冰箱門");
            StringAssert.Contains("打開冰箱門", qa.Actions.Prompt);
            Press(qa);
            Assert.IsTrue(p.FridgeDoor.IsOpen, "E 打開冰箱門");
            Assert.IsTrue(qa.World.Events.Has("opened:qa.fridge"), "記下開過冰箱");
            Settle(qa, 20);
            Face(qa, Center(food), stand);
            Assert.AreSame(food, qa.Actions.Aimed, "門開著：瞄得到保鮮盒");
            Press(qa);
            Assert.AreSame(food, qa.Actions.Carrying, "拿在手上");
            Assert.IsNotNull(qa.Inspecting, "拿起保鮮盒時順便拿到眼前看日期");
            qa.NextPage(1);
            Assert.AreEqual(1, qa.InspectPage, "可以翻頁");
            Press(qa);
            Assert.IsNull(qa.Inspecting, "E 放下（結束近看），保鮮盒還在手上");
            Assert.AreSame(food, qa.Actions.Carrying);
            Assert.IsTrue(qa.World.Events.Has("taken:qa.foodBox") && qa.World.Events.Has("inspected:HQA_FoodBox"), "記下拿過、看過");
            Face(qa, food.HomeCenter, stand);
            StringAssert.Contains("放回原處", qa.Actions.Prompt);
            Press(qa);
            Assert.IsNull(qa.Actions.Carrying);
            Assert.IsTrue(food.AtHome, "放回冰箱裡的原處");
            Assert.IsTrue(qa.World.Events.Has("returned:qa.foodBox"));
            Face(qa, Center(p.FridgeDoor), stand);
            Press(qa);
            Assert.IsFalse(p.FridgeDoor.IsOpen, "再按 E 關上");
            Assert.IsTrue(qa.World.Events.Has("closed:qa.fridge"));
        }

        [Test]
        public void Drawer_SlidesOpen_EnvelopeInside_FocusInspectPagesAndExit()
        {
            var qa = NewQa(true);
            var p = qa.World.HomeQA;
            Assert.IsFalse(LanternActions.Available(p.Envelope), "抽屜關著：信封碰不到");
            qa.DebugSetAge(LanternPrototypeQA.MemoryAge.Adult);
            Settle(qa);
            var stand = O + new Vector3(3.2f, 0.05f, 7.25f);
            Face(qa, Center(p.Drawer), stand);
            Assert.AreSame(p.Drawer, qa.Actions.Aimed);
            Press(qa);
            Settle(qa, 20);
            Assert.IsTrue(p.Drawer.IsOpen);
            Assert.Less(p.Drawer.Moving.localPosition.z, p.Drawer.ClosedLocal.z - 0.3f, "抽屜往外滑出來");
            Face(qa, Center(p.Envelope), stand);
            Assert.AreSame(p.Envelope, qa.Actions.Aimed, "抽屜開著：瞄到的是裡面的信封，不是抽屜");
            Press(qa);
            Assert.AreSame(p.Envelope, qa.Inspecting, "近看信封");
            var before = qa.Player.transform.position;
            qa.Step(Dt, new ExploreInput { Move = new Vector2(0f, 1f) });
            Assert.Less((qa.Player.transform.position - before).magnitude, 0.01f, "近看時不會走動");
            qa.NextPage(1); qa.NextPage(1); qa.NextPage(1);
            Assert.AreEqual(2, qa.InspectPage, "翻到最後一頁就停住");
            qa.Step(Dt, new ExploreInput { ReleaseCursor = true });
            Assert.IsNull(qa.Inspecting, "Esc 也能退出（寬鬆）");
            Assert.IsTrue(qa.World.Events.Has("inspected:HQA_Envelope"));
            Face(qa, Center(p.Drawer), stand);
            Assert.AreSame(p.Drawer, qa.Actions.Aimed, "對著抽屜面板：還是抽屜（可以關上）");
            Press(qa);
            Assert.IsFalse(p.Drawer.IsOpen);
        }

        [Test]
        public void TinLidAndPotLid_Toggle_PhotoInTinNeedsTheLidOpen()
        {
            var qa = NewQa(true);
            var p = qa.World.HomeQA;
            var stand = O + new Vector3(5.0f, 0.05f, 7.0f);
            Assert.IsFalse(LanternActions.Available(p.Photo));
            Face(qa, Center(p.TinLid), stand);
            Assert.AreSame(p.TinLid, qa.Actions.Aimed);
            StringAssert.Contains("掀開", qa.Actions.Prompt);
            Press(qa);
            Settle(qa, 20);
            Assert.IsTrue(p.TinLid.IsOpen);
            Assert.Greater(p.TinLid.Moving.localRotation.eulerAngles.x, 60f, "蓋子往上翻開");
            Face(qa, Center(p.Photo), stand);
            Assert.AreSame(p.Photo, qa.Actions.Aimed, "蓋子開著：瞄得到盒裡的照片");
            Press(qa);
            Assert.AreSame(p.Photo, qa.Inspecting, "照片拿到眼前（可以轉、翻面）");
            var r0 = qa.InspectRotation;
            qa.Step(Dt, ExploreInput.None);
            Assert.AreEqual(r0, qa.InspectRotation, "沒按住左鍵：滑鼠移動不會轉");
            qa.InspectDrag = new Vector2(2f, 0f);
            qa.Step(Dt, ExploreInput.None);
            Assert.Less(qa.InspectRotation.y, r0.y - 20f, "按住左鍵往右拖：物件跟著轉");
            qa.InspectDrag = Vector2.zero;
            qa.InspectClick = true;
            qa.Step(Dt, ExploreInput.None);
            Assert.IsTrue(qa.InspectFlipped, "點一下左鍵（沒拖）：翻面");
            Press(qa);
            Face(qa, Center(p.PotLid), stand);
            Assert.AreSame(p.PotLid, qa.Actions.Aimed);
            float y0 = p.PotLid.Moving.position.y;
            Press(qa);
            Settle(qa, 20);
            Assert.Greater(p.PotLid.Moving.position.y, y0 + 0.1f, "鍋蓋被掀起來");
        }

        [Test]
        public void Cup_PutDownElsewhere_ThenPickUpAgainAndReturn_NeverLost()
        {
            var qa = NewQa(true);
            var p = qa.World.HomeQA;
            var cup = p.Cup;
            var stand = O + new Vector3(5.6f, 0.05f, 7.0f);
            Face(qa, Center(cup), stand);
            Assert.AreSame(cup, qa.Actions.Aimed);
            Press(qa);
            Assert.AreSame(cup, qa.Actions.Carrying);
            Assert.IsNull(qa.Inspecting, "杯子沒有要看的東西：拿起來不會進近看");
            Assert.IsTrue(qa.Rig.HoldingItem, "右手舉起來握著杯子");
            Assert.IsTrue(cup.transform.IsChildOf(qa.Rig.ItemAnchor), "杯子在右手上");
            Assert.AreEqual(0.11f, cup.WorldBounds().size.y, 0.01f, "拿在手上還是原本的大小");
            var spot = p.CounterTop + new Vector3(-0.1f, 0f, -0.25f);
            Face(qa, spot, stand);
            StringAssert.Contains("放下杯子", qa.Actions.Prompt);
            Press(qa);
            Assert.IsNull(qa.Actions.Carrying);
            Assert.IsFalse(qa.Rig.HoldingItem, "放下後手收回去");
            Assert.IsFalse(cup.AtHome, "放在別的地方");
            Assert.Less(Vector3.Distance(new Vector3(cup.transform.position.x, 0f, cup.transform.position.z), new Vector3(spot.x, 0f, spot.z)), 0.15f, "放在準心指的位置");
            Assert.AreEqual(spot.y, cup.WorldBounds().min.y, 0.02f, "底部貼著桌面（不浮空、不陷進去）");
            Face(qa, Center(cup), stand);
            Press(qa);
            Assert.AreSame(cup, qa.Actions.Carrying, "可以再拿起來");
            qa.GoTo("HomeQA");
            Assert.IsNull(qa.Actions.Carrying, "傳送時手上的東西自動放回原處（不會弄丟）");
            Assert.IsTrue(cup.AtHome);
        }

        [Test]
        public void HighBox_OnlyAdultCanReach_AgeChangeNeverClearsWhatWasDone()
        {
            var qa = NewQa(true);
            var p = qa.World.HomeQA;
            var high = p.HighBox;
            var stand = O + new Vector3(7.8f, 0.05f, 7.3f);
            qa.DebugSetAge(LanternPrototypeQA.MemoryAge.Child);
            Settle(qa);
            Face(qa, Center(high), stand);
            Assert.IsFalse(qa.Actions.Prompt.Contains("拿起"), "幼年看不到也搆不到櫃頂");
            Press(qa);
            Assert.IsNull(qa.Actions.Carrying);
            // 先開冰箱、觸發一次性記憶事件，再長大。
            qa.World.HomeQA.FridgeDoor.Toggle();
            qa.World.Events.Mark("opened:qa.fridge");
            qa.HomeQA.Props.MemoryOnce.Use();
            qa.DebugSetAge(LanternPrototypeQA.MemoryAge.Teen);
            Settle(qa);
            Face(qa, Center(high), stand);
            Assert.IsFalse(qa.Actions.Prompt.Contains("拿起"), "青春期也搆不到");
            Press(qa);
            Assert.IsNull(qa.Actions.Carrying);
            qa.DebugSetAge(LanternPrototypeQA.MemoryAge.Adult);
            Settle(qa);
            Assert.AreEqual(LanternPrototypeQA.AdultEyeHeight, qa.Player.EyeHeightValue, 0.05f, "QA 房間裡眼高跟著年齡");
            Face(qa, Center(high), stand);
            StringAssert.Contains("拿起", qa.Actions.Prompt, "成年搆得到");
            Press(qa);
            Assert.AreSame(high, qa.Actions.Carrying);
            Assert.IsTrue(qa.World.HomeQA.FridgeDoor.IsOpen, "長大後冰箱門還是開著");
            Assert.IsTrue(qa.World.Events.Has("opened:qa.fridge") && qa.World.Events.Has(LanternHomeQA.MemoryId), "長大不會清掉事件紀錄");
        }

        [Test]
        public void MemoryEvent_HappensOnlyOnce()
        {
            var qa = NewQa(true);
            var m = qa.HomeQA.Props.MemoryOnce;
            m.Use();
            m.Use();
            m.Use();
            Assert.AreEqual(1, qa.HomeQA.MemoryFired, "一次性記憶事件只發生一次");
            Assert.AreEqual(1, qa.World.Events.Count(LanternHomeQA.MemoryId));
            StringAssert.Contains("不會再發生", m.Prompt);
        }

        [Test]
        public void Subtitles_PlainSpeakerColonLine_FadeInOut_Queue_DoNotStopExploration()
        {
            var qa = NewQa(true);
            var s = qa.Subtitles;
            qa.HomeQA.Props.SubSequence.Use();
            Assert.IsTrue(s.Showing);
            Assert.AreEqual("測試者甲：第一句，從下方淡入。", s.Visible, "格式「說話者：台詞」");
            Assert.AreEqual(2, s.Queued);
            Assert.Less(s.Alpha, 0.2f, "剛出現時是淡入");
            var before = qa.Player.transform.position;
            for (int i = 0; i < 15; i++) qa.Step(Dt, new ExploreInput { Move = new Vector2(0f, 1f) });
            Assert.Greater((qa.Player.transform.position - before).magnitude, 0.3f, "字幕播放中照樣可以走");
            Assert.AreEqual(1f, s.Alpha, 0.01f, "淡入完成");
            for (int i = 0; i < 400 && s.Shown < 3; i++) qa.Step(Dt, ExploreInput.None);
            Assert.AreEqual(3, s.Shown, "三句依序播完");
            Assert.AreEqual("（第三句：沒有說話者的聲音描述）", s.Visible, "沒有說話者時只有台詞");
            for (int i = 0; i < 400 && s.Showing; i++) qa.Step(Dt, ExploreInput.None);
            Assert.IsFalse(s.Showing, "播完淡出");
            Assert.AreEqual(LanternSubtitles.MaxSeconds, LanternSubtitles.AutoSeconds(new string('字', 200)), 0.001f, "很長的句子最多停 7 秒");
            Assert.AreEqual(LanternSubtitles.MinSeconds, LanternSubtitles.AutoSeconds("嗯。"), 0.001f, "很短的句子至少停 2.2 秒");
            qa.HomeQA.Props.SubShort.Use();
            qa.HomeQA.Props.SubClear.Use();
            Assert.IsFalse(s.Showing, "可以清除");
        }

        [Test]
        public void FormalKitchen_CookieTin_AdultTakesItDown_LooksAtIt_PutsItBack_ChildCannotReach()
        {
            var qa = NewQa(false);
            var tin = qa.World.V2CookieTin;
            Assert.IsNotNull(tin, "正式廚房高櫃頂上的餅乾鐵盒可以互動");
            Assert.IsFalse(qa.HomeInteractQA);
            Assert.IsNull(qa.World.HomeQA, "正式遊戲沒有 QA 房間");
            var c = tin.WorldBounds().center;
            var stand = new Vector3(c.x - 0.9f, LanternGraybox.V2Origin.y + 0.05f, c.z);   // 2026-12-09：鐵盒搬到客廳書櫃頂，從客廳那一側（西邊）拿
            qa.DebugSetAge(LanternPrototypeQA.MemoryAge.Child);
            qa.Player.Teleport(stand, 0f, 0f);
            Settle(qa);
            // 2026-12-09：鐵盒搬到客廳矮書櫃頂，幼年也搆得到（比較好找）。
            Assert.IsTrue(qa.Actions.CanReachY(tin.ReachY), "幼年也搆得到書櫃頂");
            Assert.IsTrue(c.y > 1.0f && c.y < 1.5f, "鐵盒坐在客廳書櫃頂上（" + c.y.ToString("0.00") + " m）");
            Assert.IsTrue(qa.World.InV2House(c) && qa.World.Home != null, "在正式的房子裡");
            qa.DebugSetAge(LanternPrototypeQA.MemoryAge.Adult);
            Settle(qa);
            var tb = tin.WorldBounds();
            var side = new Vector3(tb.min.x, tb.min.y + 0.012f, c.z);   // 成人從上面看會先對到蓋子：對著盒身靠底的側面拿
            Face(qa, side, stand);
            StringAssert.Contains("拿起餅乾鐵盒", qa.Actions.Prompt, "瞄到：" + qa.Actions.Aimed + " 站在 " + qa.Player.transform.position + " 盒 " + tin.WorldBounds());
            Press(qa);
            Assert.AreSame(tin, qa.Actions.Carrying);
            Assert.IsNotNull(qa.Inspecting, "拿下來時拿到眼前看");
            Press(qa);
            Assert.IsNull(qa.Inspecting);
            Face(qa, tin.HomeCenter, stand);
            StringAssert.Contains("放回原處", qa.Actions.Prompt);
            Press(qa);
            Assert.IsTrue(tin.AtHome, "放回高櫃頂");
            Assert.IsTrue(qa.World.Events.Has("taken:kitchen.cookieTin") && qa.World.Events.Has("returned:kitchen.cookieTin"));
            qa.StartV2();
            Assert.AreEqual(0, qa.World.Events.Total, "整個重新開始才清事件紀錄");
            Assert.IsNotNull(qa.World.V2CookieTin, "重建房子後鐵盒還是可以互動");
        }
    }
}
