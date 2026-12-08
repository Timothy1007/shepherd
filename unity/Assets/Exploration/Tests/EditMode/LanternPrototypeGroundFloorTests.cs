using System.Linq;
using NUnit.Framework;
using Shepherd.Exploration.Lantern;
using UnityEngine;

namespace Shepherd.Exploration.Tests
{
    /// <summary>
    /// Case01 一樓 Phase 2（2026-12-08）：正式客廳與廚房的互動（櫃門、灰盒冰箱與保鮮盒、灰盒鐵盒與信封鑰匙、鍋蓋、月曆）
    /// 與兩段成長事件（扶手椅：幼年→青春期；杯子踮腳放上最上層架子：青春期→成人）、擺碗筷、鑰匙開抽屜，以及「普通房門不再改變年齡」。
    /// 類別名稱以 LanternPrototype 開頭，跟著提燈原型的篩選一起跑。
    /// </summary>
    public sealed class LanternPrototypeGroundFloorTests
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
            root = new GameObject("GroundFloorTest");
            var qa = root.AddComponent<LanternPrototypeQA>();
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

        private static void Aim(LanternPrototypeQA qa, Vector3 point)
        {
            var d = point - qa.Player.EyePosition;
            qa.Player.Teleport(qa.Player.transform.position, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
        }

        private static void Face(LanternPrototypeQA qa, Vector3 target, Vector3 feet)
        {
            qa.Player.Teleport(feet, 0f, 0f);
            qa.Step(Dt, ExploreInput.None);
            Aim(qa, target);
            qa.Step(Dt, ExploreInput.None);
            Aim(qa, target);
        }

        private static Vector3 Center(Component c) => c.GetComponentInChildren<Collider>().bounds.center;
        private static float Floor => LanternGraybox.V2Origin.y + 0.05f;
        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
        private static Vector3 AxisDir(Vector3 v) { v.y = 0f; return Mathf.Abs(v.x) >= Mathf.Abs(v.z) ? new Vector3(Mathf.Sign(v.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(v.z)); }
        /// <summary>站在 target 前方 dist 公尺（out 方向）的地上。</summary>
        private static Vector3 Before(Vector3 target, Vector3 outDir, float dist) { var p = target + Flat(outDir).normalized * dist; p.y = Floor; return p; }

        private static void Adult(LanternPrototypeQA qa) { qa.DebugSetAge(LanternPrototypeQA.MemoryAge.Adult); Settle(qa, 60); }

        [Test]
        public void Phase2_PropsAreBuiltIntoTheFormalHouse_OnlyGreyboxReplacesTheFridgeAndTin()
        {
            var qa = NewQa();
            var h = qa.World.Home;
            Assert.IsNotNull(h, "正式布局（餐廳 B、廚房 B）下建好了");
            Assert.IsNotNull(h.FridgeDoor); Assert.IsNotNull(h.FoodBox);
            Assert.IsNotNull(h.CupboardHigh); Assert.IsNotNull(h.CupboardLow);
            Assert.IsNotNull(h.SinkDoorA); Assert.IsNotNull(h.SinkDoorB);
            Assert.IsNotNull(h.SideboardA); Assert.IsNotNull(h.SideboardB);
            Assert.IsNotNull(h.TinLid); Assert.IsNotNull(h.Envelope); Assert.IsNotNull(h.Key);
            Assert.IsNotNull(h.WokLid); Assert.IsNotNull(h.Cup); Assert.IsNotNull(h.Calendar); Assert.IsNotNull(h.Armchair);
            var fridge = qa.World.V2Root.Find("V2FridgeModel");
            Assert.IsTrue(fridge.GetComponentsInChildren<Renderer>(true).All(r => !r.enabled), "整台一塊的冰箱模型先藏起來，換灰盒");
            Assert.AreSame(h.Cup, qa.World.Pickups.FirstOrDefault(p => p == h.Cup), "杯子登記成可以拿的東西");
            Assert.IsTrue(qa.World.V2KitchenRoom.Contains(h.Cup.transform.position + Vector3.up * 0.1f), "杯子在廚房裡");
            Assert.IsTrue(qa.World.V2KitchenRoom.Contains(Center(h.FoodBox)), "保鮮盒在廚房的冰箱裡");
            // 房子重建：再建一次（舊的物件跟著舊房子清掉）。
            qa.StartV2();
            Assert.IsNotNull(qa.World.Home.Cup);
            Assert.AreNotSame(h.Cup, qa.World.Home.Cup, "重建後是新的杯子");
        }

        [Test]
        public void ModelDoors_EachOpensOutwardWithE_AndClosesAgain()
        {
            var qa = NewQa();
            Adult(qa);
            var h = qa.World.Home;
            foreach (var door in h.Doors.Where(d => d != h.FridgeDoor))
            {
                var model = door.transform.parent;
                var rs = model.GetComponentsInChildren<Renderer>(true);
                var bodyB = rs[0].bounds; foreach (var r in rs) bodyB.Encapsulate(r.bounds);
                var before = Center(door);
                var thin = door.GetComponent<BoxCollider>().bounds.size;
                var outDir = thin.x < thin.z ? new Vector3(Mathf.Sign(before.x - bodyB.center.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(before.z - bodyB.center.z));
                Face(qa, before, Before(before, outDir, 1.0f));
                Assert.AreSame(door, qa.Actions.Aimed, door.name + "（" + door.Label + "）：瞄得到門");
                Press(qa);
                Settle(qa, 20);
                Assert.IsTrue(door.IsOpen, door.Label + "：E 打開");
                var after = Center(door);
                Assert.Greater(Vector3.Dot(Flat(after - before), outDir), 0.08f, door.name + "：門往外轉（不是轉進櫃子裡）");
                Assert.IsTrue(qa.World.Events.Has("opened:" + door.EventId));
                Face(qa, after, Before(before, outDir, 1.0f));
                if (qa.Actions.Aimed == door) { Press(qa); Settle(qa, 20); Assert.IsFalse(door.IsOpen, door.Label + "：再按 E 關上"); }
                else { door.Toggle(); Settle(qa, 20); }
            }
        }

        [Test]
        public void Fridge_OpenDoor_TakeFoodBox_ReadTheDate_PutBack_EvenAsAChild()
        {
            var qa = NewQa();
            var h = qa.World.Home;
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Child, qa.Age, "幼年");
            var food = h.FoodBox;
            var outDir = h.FridgeDoor.transform.forward;
            var stand = Before(Center(food), outDir, 1.1f);
            Face(qa, Center(food), stand);
            Assert.AreSame(h.FridgeDoor, qa.Actions.Aimed, "門關著：對著保鮮盒，瞄到的是冰箱門");
            Press(qa);
            Settle(qa, 20);
            Assert.IsTrue(h.FridgeDoor.IsOpen);
            Face(qa, Center(food), stand);
            Assert.AreSame(food, qa.Actions.Aimed, "門開著：幼年也拿得到中層的保鮮盒");
            Press(qa);
            Assert.AreSame(food, qa.Actions.Carrying);
            Assert.IsNotNull(qa.Inspecting, "拿起來順便看日期");
            StringAssert.Contains("10／19", qa.Inspecting.Pages[0], "日期（和客廳月曆對照）");
            Press(qa);
            Face(qa, food.HomeCenter, stand);
            StringAssert.Contains("放回原處", qa.Actions.Prompt);
            Press(qa);
            Assert.IsTrue(food.AtHome, "放回冰箱");
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Child, qa.Age, "開冰箱、拿保鮮盒都不會長大");
        }

        [Test]
        public void CookieTin_LidOpensOnlyWhenReachable_EnvelopeAndKeyInside()
        {
            var qa = NewQa();
            var h = qa.World.Home;
            var tin = qa.World.V2CookieTin;
            qa.GoTo("V2Kitchen");
            Settle(qa, 60);
            Assert.AreEqual(qa.ChildEyeHeight, qa.Player.EyeHeightValue, 1e-3f, "在廚房：幼年的身高");
            Assert.IsFalse(qa.Actions.CanReachY(h.TinLid.ReachY), "鐵盒在高櫃頂上：幼年搆不到蓋子");
            Assert.IsFalse(LanternActions.Available(h.Envelope), "蓋子關著：信封碰不到");
            // 拿下來放在地上（成人拿下來之後，誰都打得開）。
            tin.EnsureHome();
            var spot = new Vector3(qa.World.V2KitchenRoom.center.x, LanternGraybox.V2Origin.y, qa.World.V2KitchenRoom.center.z);
            tin.PutDown(spot, 0f);
            Physics.SyncTransforms();
            qa.Step(Dt, ExploreInput.None);
            Assert.IsTrue(qa.Actions.CanReachY(h.TinLid.ReachY), "拿下來之後：幼年也打得開");
            var lidAt = Center(h.TinLid);
            Face(qa, lidAt, spot + new Vector3(0f, 0.05f, -0.75f));
            Assert.AreSame(h.TinLid, qa.Actions.Aimed, "對著上面：瞄到蓋子");
            Press(qa);
            Settle(qa, 20);
            Assert.IsTrue(h.TinLid.IsOpen, "掀開蓋子");
            Assert.Greater(Center(h.TinLid).y, lidAt.y + 0.03f, "蓋子往上掀");
            Assert.IsTrue(LanternActions.Available(h.Envelope) && LanternActions.Available(h.Key), "打開後：信封、鑰匙碰得到");
            Face(qa, Center(h.Envelope), spot + new Vector3(0f, 0.05f, -0.55f));
            Assert.IsTrue(qa.Actions.Aimed == h.Envelope || qa.Actions.Aimed == h.Key, "看得到盒裡的東西（實際：" + qa.Actions.Aimed + "）");
            Press(qa);
            Assert.IsNotNull(qa.Inspecting, "拿起來看");
            Press(qa);
            Assert.IsNull(qa.Inspecting);
            if (qa.Actions.Carrying != null) qa.Actions.ReturnCarried();   // 拿起來的是鑰匙：先放回盒裡
            // 拿鐵盒：對著下半部還是「拿起鐵盒」。
            var tb = tin.GetComponent<Collider>().bounds;
            Face(qa, new Vector3(tb.center.x, tb.min.y + 0.02f, tb.min.z), spot + new Vector3(0f, 0.05f, -0.8f));
            Assert.AreSame(tin, qa.Actions.Aimed, "對著盒身的側面：拿起鐵盒（正對著打開的盒子裡面才是裡面的東西）");
        }

        [Test]
        public void WokLid_And_Calendar()
        {
            var qa = NewQa();
            var h = qa.World.Home;
            var lid = h.WokLid;
            var k = qa.World.V2KitchenRoom;
            var at = Center(lid);
            Face(qa, at, Before(at, AxisDir(k.center - at), 0.9f));
            Assert.AreSame(lid, qa.Actions.Aimed, "瞄得到鍋蓋");
            Press(qa);
            Settle(qa, 20);
            Assert.IsTrue(lid.IsOpen);
            Assert.Greater(Center(lid).y, at.y + 0.1f, "鍋蓋往上掀起來");
            var cal = h.Calendar;
            var ca = Center(cal);
            var room = qa.World.V2DiningRoom;
            Face(qa, ca, Before(ca, AxisDir(room.center - ca), 1.2f));
            Assert.AreSame(cal, qa.Actions.Aimed, "瞄得到月曆（看東西不用搆高）");
            Press(qa);
            Assert.AreSame(cal, qa.Inspecting);
            StringAssert.Contains("19", qa.Inspecting.Pages[0]);
            Press(qa);
            Assert.IsTrue(qa.World.Events.Has("inspected:living.calendar"));
        }

        [Test]
        public void OrdinaryDoorsAndRooms_NoLongerChangeAge()
        {
            var qa = NewQa();
            foreach (var mark in new[] { "V2Shop", "V2Kitchen", "V2Street", "V2Shop" })
            {
                qa.GoTo(mark);
                Settle(qa, 30);
                Assert.AreEqual(LanternPrototypeQA.MemoryAge.Child, qa.Age, "到 " + mark + "：還是幼年（普通房門、跨越房間不改變年齡）");
            }
            Assert.IsFalse(qa.World.KitchenYardOpen, "幼年進廚房：通路還沒出現");
        }

        private static void SitInArmchair(LanternPrototypeQA qa)
        {
            var h = qa.World.Home;
            Face(qa, Center(h.Armchair), h.StandSpot + Vector3.up * 0.05f);
            Assert.AreSame(h.Armchair, qa.Actions.Aimed, "瞄得到扶手椅");
            StringAssert.Contains("坐下", qa.Actions.Prompt);
            Press(qa);
            Assert.IsTrue(qa.HomeSeated, "E 坐下");
            for (int i = 0; i < 60 && qa.SeatAnimProgress < 1f; i++) qa.Step(Dt, ExploreInput.None);
        }

        private static void WaitMemory(LanternPrototypeQA qa, System.Func<bool> playing)
        {
            for (int i = 0; i < 900 && playing(); i++) qa.Step(Dt, ExploreInput.None);
            Assert.IsFalse(playing(), "記憶播完");
        }

        [Test]
        public void Armchair_ChildSitsRecallsStandsUp_GrowsToTeenOnce()
        {
            var qa = NewQa();
            var h = qa.World.Home;
            SitInArmchair(qa);
            var seat = qa.Player.transform.position;
            Assert.Less(Vector3.Distance(Flat(seat), Flat(h.SeatSpot)), 0.05f, "坐在椅墊上");
            Settle(qa, 2);
            Assert.IsTrue(qa.ArmchairRecalling, "幼年第一次坐下：播記憶");
            StringAssert.Contains(LanternPrototypeQA.ArmchairLines[0], qa.Subtitles.Visible, "字幕播出佔位台詞");
            Assert.AreEqual("", qa.HomePrompt, "記憶播放中沒有提示");
            // 坐著：想走也不會動、可以轉頭看。
            for (int i = 0; i < 20; i++) qa.Step(Dt, new ExploreInput { Move = new Vector2(0f, 1f), Look = new Vector2(3f, 0f) });
            Assert.Less(Vector3.Distance(Flat(qa.Player.transform.position), Flat(seat)), 0.02f, "坐著不能走");
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Child, qa.Age, "還沒起身：還沒長大");
            WaitMemory(qa, () => qa.ArmchairRecalling);
            Assert.AreEqual("E 起身", qa.HomePrompt, "播完：要主動按 E 起身");
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Child, qa.Age);
            Assert.Less(Mathf.Abs(qa.Player.EyeHeightValue - qa.ArmchairEyeHeight), 0.05f, "坐著的視線高度");
            Press(qa);
            for (int i = 0; i < 40 && qa.HomeStandingUp; i++) qa.Step(Dt, ExploreInput.None);
            Assert.IsFalse(qa.HomeSeated || qa.HomeStandingUp, "站起來了");
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Teen, qa.Age, "起身後：青春期");
            Assert.IsTrue(qa.World.Events.Has(LanternPrototypeQA.ArmchairMemoryId));
            Settle(qa, 60);
            Assert.AreEqual(qa.TeenEyeHeight, qa.Player.EyeHeightValue, 1e-3f, "平順長到青春期的眼高");
            Assert.IsTrue(h.Armchair.GetComponent<Collider>().enabled, "起身後椅子的碰撞恢復");
            var tv = qa.World.V2Root.Find("V2TVCabinet").GetComponent<Collider>();
            var feet = qa.Player.transform.position;
            Assert.Greater(Vector3.Distance(tv.ClosestPoint(feet + Vector3.up * 0.5f), feet + Vector3.up * 0.5f), 0.8f, "站起來的位置離電視櫃不會太近（實際 " + Vector3.Distance(tv.ClosestPoint(feet + Vector3.up * 0.5f), feet + Vector3.up * 0.5f).ToString("0.00") + " m）");            // 再坐一次：不再播、不再長大（青春期坐下也不會變成人）。
            SitInArmchair(qa);
            Settle(qa, 5);
            Assert.IsFalse(qa.ArmchairRecalling, "只發生一次");
            Assert.AreEqual("E 起身", qa.HomePrompt);
            Press(qa);
            for (int i = 0; i < 40 && qa.HomeStandingUp; i++) qa.Step(Dt, ExploreInput.None);
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Teen, qa.Age, "不會跳到成人");
            Assert.AreEqual(1, qa.World.Events.Count(LanternPrototypeQA.ArmchairMemoryId));
        }

        [Test]
        public void Armchair_TeleportWhileSeated_CancelsWithoutGrowing()
        {
            var qa = NewQa();
            SitInArmchair(qa);
            WaitMemory(qa, () => qa.ArmchairRecalling);
            qa.GoTo("V2Shop");
            Settle(qa, 30);
            Assert.IsFalse(qa.HomeSeated);
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Child, qa.Age, "沒有主動起身：不算經歷過");
            Assert.IsFalse(qa.World.Events.Has(LanternPrototypeQA.ArmchairMemoryId));
            Assert.IsTrue(qa.World.Home.Armchair.GetComponent<Collider>().enabled, "椅子的碰撞恢復");
        }

        private static Vector3 KitchenStand(LanternPrototypeQA qa, Vector3 at, float dist = 0.85f) => Before(at, AxisDir(qa.World.V2KitchenRoom.center - at), dist);

        private static void TakeCup(LanternPrototypeQA qa)
        {
            var cup = qa.World.Home.Cup;
            var at = Center(cup);
            Face(qa, at, KitchenStand(qa, at));
            Assert.AreSame(cup, qa.Actions.Aimed, "瞄得到杯子");
            Press(qa);
            Assert.AreSame(cup, qa.Actions.Carrying, "拿起杯子");
        }

        private static void FaceCupShelf(LanternPrototypeQA qa)
        {
            var slot = qa.World.Home.CupShelf.transform.position;
            Face(qa, slot, KitchenStand(qa, slot));
        }

        /// <summary>青春期拿著杯子對準最上層的架子，按住 E 直到放上去（回傳每格眼高變化的最大值）。</summary>
        private static float ReachUpWithCup(LanternPrototypeQA qa)
        {
            FaceCupShelf(qa);
            StringAssert.Contains("按住 E", qa.Actions.Prompt, "青春期：要踮腳");
            float last = qa.Player.EyeHeightValue, maxStep = 0f;
            for (int i = 0; i < 600 && (i == 0 || qa.CupRecalling); i++)
            {
                qa.Step(Dt, ExploreInput.None, new LanternActionInput { Interact = true });
                maxStep = Mathf.Max(maxStep, Mathf.Abs(qa.Player.EyeHeightValue - last));
                last = qa.Player.EyeHeightValue;
            }
            Assert.IsFalse(qa.CupRecalling, "按住 E：放上去了");
            return maxStep;
        }

        [Test]
        public void Cup_BelongsOnTheTopShelf_ChildTooShort_TeenHoldsEToReachUpAndGrowsWhilePlacingIt()
        {
            var qa = NewQa();
            var h = qa.World.Home;
            Assert.IsNotNull(h.CupShelf, "最上層架子上有杯子的位置");
            Assert.Greater(h.CupShelfSpot.y - LanternGraybox.V2Origin.y, 1.7f, "在最上層（成人才搆得到的高度）");
            Assert.IsTrue(qa.World.V2KitchenRoom.Contains(h.CupShelfSpot + Vector3.up * 0.05f), "在廚房裡");
            TakeCup(qa);
            StringAssert.Contains("最高那一層", qa.Flow.Toast, "第一次拿起杯子：提示它平常放在哪裡");
            FaceCupShelf(qa);
            StringAssert.Contains("放不上去", qa.Actions.Prompt, "幼年：太高了");
            Press(qa);
            Assert.AreSame(h.Cup, qa.Actions.Carrying, "幼年放不上去");
            Assert.IsFalse(qa.CupRecalling);
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Child, qa.Age);
            // 放回檯面（舊的「放回去就長大」拿掉了）。
            var home = h.Cup.HomeCenter;
            Face(qa, home, KitchenStand(qa, home));
            StringAssert.Contains("放回原處", qa.Actions.Prompt);
            Press(qa);
            Assert.IsTrue(h.Cup.AtHome);
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Child, qa.Age, "放回檯面不會長大");
            Assert.IsFalse(qa.World.Events.Has(LanternPrototypeQA.CupMemoryId));
            // 青春期：踮腳。按住 E 才會往上，一邊播記憶一邊長高；放開就停在那裡，也不能走。
            qa.DebugSetAge(LanternPrototypeQA.MemoryAge.Teen);
            Settle(qa, 60);
            TakeCup(qa);
            FaceCupShelf(qa);
            StringAssert.Contains("按住 E", qa.Actions.Prompt);
            for (int i = 0; i < 45; i++) qa.Step(Dt, ExploreInput.None, new LanternActionInput { Interact = true });
            Assert.IsTrue(qa.CupRecalling, "開始踮腳");
            StringAssert.Contains(LanternPrototypeQA.CupLines[0], qa.Subtitles.Visible, "一邊播記憶");
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Teen, qa.Age, "還沒放上去：還不是成人");
            Assert.Greater(qa.Player.EyeHeightValue, qa.TeenEyeHeight + 0.02f, "一邊往上伸一邊長高");
            Assert.Less(qa.Player.EyeHeightValue, LanternPrototypeQA.AdultEyeHeight - 0.1f);
            Assert.AreSame(h.Cup, qa.Actions.Carrying, "杯子還在手上");
            float prog = qa.CupReachProgress, eye = qa.Player.EyeHeightValue;
            var feet = qa.Player.transform.position;
            for (int i = 0; i < 20; i++) qa.Step(Dt, new ExploreInput { Move = new Vector2(0f, 1f) }, LanternActionInput.None);
            Assert.AreEqual(prog, qa.CupReachProgress, 1e-5f, "放開 E：停在那裡");
            Assert.AreEqual("按住 E 往上伸", qa.HomePrompt);
            Assert.Less(Vector3.Distance(Flat(qa.Player.transform.position), Flat(feet)), 0.02f, "踮腳時不能走");
            Assert.AreEqual(eye, qa.Player.EyeHeightValue, 0.03f, "放開時身高停住");
            float maxStep = 0f, last = qa.Player.EyeHeightValue;
            for (int i = 0; i < 600 && qa.CupRecalling; i++)
            {
                qa.Step(Dt, ExploreInput.None, new LanternActionInput { Interact = true });
                maxStep = Mathf.Max(maxStep, Mathf.Abs(qa.Player.EyeHeightValue - last));
                last = qa.Player.EyeHeightValue;
            }
            Assert.IsFalse(qa.CupRecalling, "伸到頂：放上去了");
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Adult, qa.Age, "放上去的那一刻：成人");
            Assert.IsTrue(qa.World.Events.Has(LanternPrototypeQA.CupMemoryId));
            Assert.IsNull(qa.Actions.Carrying);
            Assert.Less(Vector3.Distance(h.Cup.transform.position, h.CupShelfSpot), 0.02f, "杯子在最上層的架子上");
            Assert.IsTrue(h.Cup.AtHome, "架子就是它的原處");
            Settle(qa, 60);
            Assert.AreEqual(LanternPrototypeQA.AdultEyeHeight, qa.Player.EyeHeightValue, 1e-3f, "平順長到成人眼高");
            Assert.LessOrEqual(maxStep, 1.3f * Dt + 1e-4f, "眼高是平順過渡（每格最多 " + maxStep.ToString("0.000") + " m）");
            // 成人：從架子上拿下來、再放回去，不會再播。
            var cupAt = Center(h.Cup);
            Face(qa, cupAt, KitchenStand(qa, cupAt));
            Assert.AreSame(h.Cup, qa.Actions.Aimed, "成人搆得到架子上的杯子");
            Press(qa);
            Assert.AreSame(h.Cup, qa.Actions.Carrying);
            Face(qa, h.Cup.HomeCenter, KitchenStand(qa, h.Cup.HomeCenter));
            StringAssert.Contains("放回原處", qa.Actions.Prompt);
            Press(qa);
            Assert.IsTrue(h.Cup.AtHome);
            Assert.IsFalse(qa.CupRecalling, "只發生一次");
            Assert.AreEqual(1, qa.World.Events.Count(LanternPrototypeQA.CupMemoryId));
            // 重新開始：事件清掉、回到幼年。
            qa.StartV2();
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Child, qa.Age);
            Assert.IsFalse(qa.World.Events.Has(LanternPrototypeQA.CupMemoryId) || qa.World.Events.Has(LanternPrototypeQA.ArmchairMemoryId));
        }

        [Test]
        public void Cup_TeleportWhileReaching_CancelsBackToTeen()
        {
            var qa = NewQa();
            qa.DebugSetAge(LanternPrototypeQA.MemoryAge.Teen);
            Settle(qa, 60);
            TakeCup(qa);
            FaceCupShelf(qa);
            for (int i = 0; i < 40; i++) qa.Step(Dt, ExploreInput.None, new LanternActionInput { Interact = true });
            Assert.IsTrue(qa.CupRecalling);
            qa.GoTo("V2Shop");
            Settle(qa, 60);
            Assert.IsFalse(qa.CupRecalling, "傳送：中斷");
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Teen, qa.Age, "沒放上去：還是青春期");
            Assert.IsFalse(qa.World.Events.Has(LanternPrototypeQA.CupMemoryId));
        }

        /// <summary>站在餐桌靠近這個座位的那一端（桌子的東西兩端是走道）。</summary>
        private static Vector3 SeatStand(LanternPrototypeQA qa, int seat)
        {
            var h = qa.World.Home;
            var c = Vector3.zero; foreach (var s in h.SeatSpots) c += s; c /= h.SeatSpots.Count;
            float side = Mathf.Sign(h.SeatSpots[seat].x - c.x);
            return new Vector3(c.x + side * 1.45f, Floor, c.z);
        }

        private static void TakeBowl(LanternPrototypeQA qa, LanternPickup bowl, Vector3 stand)
        {
            Face(qa, Center(bowl), stand);
            Assert.AreSame(bowl, qa.Actions.Aimed, bowl.name + "：瞄得到碗筷（實際：" + qa.Actions.Aimed + "）");
            Press(qa);
            Assert.AreSame(bowl, qa.Actions.Carrying, "拿起碗筷");
        }

        private static void PlaceAtSeat(LanternPrototypeQA qa, int seat)
        {
            var h = qa.World.Home;
            Face(qa, h.Seats[seat].transform.position, SeatStand(qa, seat));
            StringAssert.Contains("擺在這個位子", qa.Actions.Prompt, "座位 " + seat);
            Press(qa);
            Assert.IsNull(qa.Actions.Carrying, "擺上桌");
            Assert.IsTrue((qa.SeatMask & (1 << seat)) != 0, "座位 " + seat + " 有碗筷了");
        }

        [Test]
        public void Table_BowlsOnTheKitchenShelf_LanternShowsTwoSeats_OnlyThoseTwoBringTheMemory()
        {
            var qa = NewQa();
            var h = qa.World.Home;
            Assert.AreEqual(3, h.Bowls.Count, "廚房架上三副碗筷");
            Assert.AreEqual(4, h.Seats.Count, "餐桌四個座位");
            Assert.AreEqual(2, h.SeatRings.Count, "兩圈碗底痕跡");
            foreach (var r in h.SeatRings) StringAssert.Contains("MemoryRing", r.sharedMaterial.name, "提燈照到才看得到");
            var pushed = qa.World.V2Root.GetComponentsInChildren<Transform>(true).First(t => t.name == "DN_ChairPushed");
            int nearPushed = Enumerable.Range(0, 4).OrderBy(s => Vector3.Distance(Flat(h.SeatSpots[s]), Flat(pushed.position))).First();
            Assert.IsTrue((h.CorrectSeatMask & (1 << nearPushed)) != 0, "被推開的那張椅子是其中一個位子");
            var setting = qa.World.V2Root.GetComponentsInChildren<Transform>(true).First(t => t.name == "V2DiningSetting");
            Assert.IsTrue(setting.GetComponentsInChildren<Renderer>(true).Where(r => r.name.StartsWith("Bowl")).All(r => !r.enabled), "原本桌上的碗筷先收起來");
            foreach (var b in h.Bowls) Assert.IsTrue(qa.World.V2KitchenRoom.Contains(Center(b)), "碗筷在廚房");
            // 幼年搆不到下層架子。
            var b0 = h.Bowls[0];
            Face(qa, Center(b0), KitchenStand(qa, Center(b0)));
            Press(qa);
            Assert.IsNull(qa.Actions.Carrying, "幼年搆不到架上的碗筷");
            qa.DebugSetAge(LanternPrototypeQA.MemoryAge.Teen);
            Settle(qa, 60);
            var correct = Enumerable.Range(0, 4).Where(s => (h.CorrectSeatMask & (1 << s)) != 0).ToArray();
            var wrong = Enumerable.Range(0, 4).Where(s => (h.CorrectSeatMask & (1 << s)) == 0).ToArray();
            Assert.AreEqual(2, correct.Length);
            TakeBowl(qa, b0, KitchenStand(qa, Center(b0)));
            PlaceAtSeat(qa, wrong[0]);
            Settle(qa, 2);
            Assert.AreNotEqual(LanternPrototypeQA.TableWrong, qa.Flow.Toast, "只擺一副：還不判斷");
            var b1 = h.Bowls[1];
            TakeBowl(qa, b1, KitchenStand(qa, Center(b1)));
            PlaceAtSeat(qa, correct[0]);
            Settle(qa, 2);
            Assert.AreEqual(LanternPrototypeQA.TableWrong, qa.Flow.Toast, "擺錯：好像不是這樣擺的");
            Assert.IsFalse(qa.World.Events.Has(LanternPrototypeQA.TableMemoryId));
            Assert.IsFalse(qa.TableRecalling);
            // 擺錯的那副拿起來，換到另一個對的位子。
            TakeBowl(qa, b0, SeatStand(qa, wrong[0]));
            PlaceAtSeat(qa, correct[1]);
            Settle(qa, 2);
            Assert.AreEqual(h.CorrectSeatMask, qa.SeatMask);
            Assert.IsTrue(qa.TableRecalling, "擺對：播那天晚上的記憶");
            StringAssert.Contains(LanternPrototypeQA.TableLines[0], qa.Subtitles.Visible);
            WaitMemory(qa, () => qa.TableRecalling);
            Assert.AreEqual(1, qa.World.Events.Count(LanternPrototypeQA.TableMemoryId));
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Teen, qa.Age, "擺碗筷不會長大");
        }

        [Test]
        public void Key_FromTheTin_UnlocksTheSideboardDrawer_NoteInside()
        {
            var qa = NewQa();
            var h = qa.World.Home;
            Adult(qa);
            Assert.IsNotNull(h.DrawerLock); Assert.IsNotNull(h.DrawerKeyhole); Assert.IsNull(h.Drawer, "一開始上鎖");
            var front = h.DrawerFront.center;
            var stand = Before(front, h.DrawerOpenOffset, 0.8f);
            Face(qa, front, stand);
            Assert.AreSame(h.DrawerLock, qa.Actions.Aimed, "對著抽屜（實際：" + qa.Actions.Aimed + "）");
            StringAssert.Contains("鎖", qa.Actions.Prompt);
            Press(qa);
            Assert.IsNull(h.Drawer, "沒有鑰匙打不開");
            // 鐵盒拿下來、打開、拿鑰匙（拿起來順便轉著看）。
            var tin = qa.World.V2CookieTin;
            tin.EnsureHome();
            var spot = new Vector3(qa.World.V2KitchenRoom.center.x, LanternGraybox.V2Origin.y, qa.World.V2KitchenRoom.center.z);
            tin.PutDown(spot, 0f);
            Physics.SyncTransforms();
            qa.Step(Dt, ExploreInput.None);
            h.TinLid.Toggle();
            Settle(qa, 20);
            Face(qa, Center(h.Key), spot + new Vector3(0f, 0.05f, -0.6f));
            Assert.AreSame(h.Key, qa.Actions.Aimed, "瞄得到盒裡的鑰匙（實際：" + qa.Actions.Aimed + "）");
            Press(qa);
            Assert.AreSame(h.Key, qa.Actions.Carrying, "拿起鑰匙");
            Assert.IsNotNull(qa.Inspecting, "拿起來順便看");
            Press(qa);
            Assert.IsNull(qa.Inspecting);
            Assert.AreSame(h.Key, qa.Actions.Carrying);
            Face(qa, front, stand);
            StringAssert.Contains("用鑰匙", qa.Actions.Prompt);
            Press(qa);
            Assert.IsNull(qa.Actions.Carrying, "鑰匙用掉了");
            Assert.IsFalse(h.Key.gameObject.activeSelf);
            Assert.IsNotNull(h.Drawer, "變成可以拉開的抽屜");
            Assert.IsTrue(h.Drawer.IsOpen, "順便拉開");
            Assert.IsTrue(qa.World.Events.Has("unlocked:living.sideboardDrawer"));
            Settle(qa, 30);
            Assert.Greater(Vector3.Dot(h.DrawerSlide.position - front, h.DrawerOpenOffset.normalized), 0.2f, "抽屜往外拉開");
            Face(qa, Center(h.DrawerNote), stand);
            Assert.AreSame(h.DrawerNote, qa.Actions.Aimed, "看得到抽屜裡的便條（實際：" + qa.Actions.Aimed + "）");
            Press(qa);
            Assert.AreSame(h.DrawerNote, qa.Inspecting);
            Press(qa);
            Assert.IsTrue(qa.World.Events.Has("inspected:living.drawerNote"));
            // 推回去、再拉開。
            Face(qa, h.DrawerSlide.GetComponent<Collider>().bounds.center, stand);
            Assert.AreSame(h.Drawer, qa.Actions.Aimed, "對著抽屜面板：開關抽屜");
            Press(qa);
            Settle(qa, 30);
            Assert.IsFalse(h.Drawer.IsOpen, "推回去");
        }

        [Test]
        public void FullOrder_ArmchairThenCup_ChildToTeenToAdult()
        {
            var qa = NewQa();
            SitInArmchair(qa);
            WaitMemory(qa, () => qa.ArmchairRecalling);
            Press(qa);
            for (int i = 0; i < 40 && qa.HomeStandingUp; i++) qa.Step(Dt, ExploreInput.None);
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Teen, qa.Age);
            Settle(qa, 60);
            TakeCup(qa);
            ReachUpWithCup(qa);
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Adult, qa.Age, "扶手椅 → 杯子：幼年 → 青春期 → 成人");
            qa.GoTo("V2Shop");
            Settle(qa, 30);
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Adult, qa.Age, "回到改衣店也不倒退");
        }
    }
}
