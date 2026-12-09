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
public void KitchenCabinets_EntryCabinetWideAndAdultHeight_FallenYardCabinetLiftedOnce_ChildCannot()
        {
            var qa = NewQa();
            var h = qa.World.Home;
            Assert.IsNotNull(h.EntryCabinet, "廚房進門右邊有一座擋視線的櫃子");
            var eb = new Bounds(h.EntryCabinet.position, Vector3.zero);
            foreach (var r in h.EntryCabinet.GetComponentsInChildren<Renderer>()) eb.Encapsulate(r.bounds);
            Assert.AreEqual(LanternGraybox.EntryCabinetHeight, eb.size.y, 0.05f, "高度大約成人身高");
            Assert.Greater(eb.size.z, 0.95f, "往北突出得夠寬（又寬又胖，擋得住視線）");
            Assert.Greater(eb.size.x, 0.55f, "夠深");
            Assert.IsNotNull(h.YardCabinet, "側院門前有一座倒下來的高櫃");
            Assert.AreEqual(0, qa.YardCabinetState, "一開始倒著");
            Assert.Less(Center(h.YardCabinetUse).y, LanternGraybox.V2Origin.y + 0.6f, "橫躺在地上");
            qa.GoTo("V2Kitchen");
            Settle(qa, 30);
            var c = Center(h.YardCabinetUse);
            var stand = new Vector3(c.x, LanternGraybox.V2Origin.y + 0.05f, c.z - 1.25f);
            Face(qa, c, stand);
            Assert.AreSame(h.YardCabinetUse, qa.Actions.Aimed, "對著櫃子（實際：" + qa.Actions.Aimed + "）");
            StringAssert.Contains("扶不動", qa.Actions.Prompt, "幼年扶不動");
            Press(qa);
            Settle(qa, 40);
            Assert.AreEqual(0, qa.YardCabinetState);
            qa.DebugSetAge(LanternPrototypeQA.MemoryAge.Teen);
            Settle(qa, 40);
            Face(qa, c, stand);
            StringAssert.Contains("扶起來", qa.Actions.Prompt);
            Press(qa);
            Settle(qa, 60);
            Assert.AreEqual(2, qa.YardCabinetState, "扶起來、立回角落了");
            Assert.Greater(Center(h.YardCabinetUse).y, LanternGraybox.V2Origin.y + 0.7f, "立直了");
            Assert.IsTrue(qa.World.KitchenYardOpen, "櫃子扶起來：門出現");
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
            Assert.IsTrue(qa.Actions.CanReachY(h.TinLid.ReachY), "2026-12-09：鐵盒搬到客廳矮書櫃上，幼年也搆得到");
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
            Assert.AreEqual("E 坐進扶手椅", qa.Actions.Prompt);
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
            var standStats = StandUp(qa);
            Assert.IsFalse(qa.HomeSeated || qa.HomeStandingUp, "站起來了");
            Assert.LessOrEqual(standStats.x, 0.06f, "起身時鏡頭沒有突然橫移（每格最多 " + standStats.x.ToString("0.000") + " m）");
            Assert.LessOrEqual(standStats.y, 0.06f, "起身時眼睛平順抬高（每格最多 " + standStats.y.ToString("0.000") + " m）");
            AssertStoodInFront(qa);
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Teen, qa.Age, "起身後：青春期");
            Assert.IsTrue(qa.World.Events.Has(LanternPrototypeQA.ArmchairMemoryId));
            Settle(qa, 60);
            Assert.AreEqual(qa.TeenEyeHeight, qa.Player.EyeHeightValue, 1e-3f, "平順長到青春期的眼高");
            Assert.IsTrue(h.Armchair.GetComponent<Collider>().enabled, "起身後椅子的碰撞恢復");
            // 再坐一次：不再播、不再長大（青春期坐下也不會變成人）。
            SitInArmchair(qa);
            Settle(qa, 5);
            Assert.IsFalse(qa.ArmchairRecalling, "只發生一次");
            Assert.AreEqual("E 起身", qa.HomePrompt);
            StandUp(qa);
            AssertStoodInFront(qa);
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Teen, qa.Age, "不會跳到成人");
            Assert.AreEqual(1, qa.World.Events.Count(LanternPrototypeQA.ArmchairMemoryId));
        }

        /// <summary>按 E 起身、等動作播完；回傳每格鏡頭最大的水平位移（x）與垂直位移（y）。</summary>
        private static Vector2 StandUp(LanternPrototypeQA qa)
        {
            Press(qa);
            float maxFlat = 0f, maxUp = 0f;
            var last = qa.Cam.transform.position;
            for (int i = 0; i < 60 && (qa.HomeStandingUp || i < 3); i++)
            {
                qa.Step(Dt, ExploreInput.None);
                var now = qa.Cam.transform.position;
                maxFlat = Mathf.Max(maxFlat, Flat(now - last).magnitude);
                maxUp = Mathf.Max(maxUp, Mathf.Abs(now.y - last.y));
                last = now;
            }
            return new Vector2(maxFlat, maxUp);
        }

        /// <summary>站在扶手椅正前方（不是側邊），而且離電視櫃還有走得開的空間。</summary>
        private static void AssertStoodInFront(LanternPrototypeQA qa)
        {
            var h = qa.World.Home;
            var face = Quaternion.Euler(0f, h.SeatYaw, 0f) * Vector3.forward;
            var arm = Center(h.Armchair);
            var feet = qa.Player.transform.position;
            var off = Flat(feet - arm);
            float ahead = Vector3.Dot(off, face), side = Vector3.Cross(face, off).y;
            Assert.Greater(ahead, 0.5f, "在椅子的正前方（往前 " + ahead.ToString("0.00") + " m）");
            Assert.Less(Mathf.Abs(side), 0.12f, "沒有往左右偏（側偏 " + side.ToString("0.00") + " m）");
            Assert.Greater(h.StandGap, 0.8f, "椅子正面到電視櫃留的空間（實際 " + h.StandGap.ToString("0.00") + " m，擋到 " + h.StandGapBy + "，椅子中心 " + arm.ToString("F3") + "，朝向 " + face.ToString("F2") + "）");
            var tv = qa.World.V2Root.Find("V2TVCabinet").GetComponent<Collider>();
            float tvDist = Vector3.Distance(tv.ClosestPoint(feet + Vector3.up * 0.5f), feet + Vector3.up * 0.5f);
            Assert.Greater(tvDist, 0.4f, "站起來不會貼著電視櫃（實際 " + tvDist.ToString("0.00") + " m）");
        }

        [Test]
        public void Armchair_AllThreeAges_CanSitAndStandUpFromTheFront()
        {
            var qa = NewQa();
            // 椅子往後挪了：不能卡進牆、門簾或其他家具（地毯、地板除外）。
            var armT = qa.World.Home.Armchair.transform;
            // 用椅子自己的碰撞盒（斜放的椅子，軸對齊外框會把旁邊的小茶几也包進去）。
            var touching = new System.Collections.Generic.List<string>();
            foreach (var bc in armT.GetComponentsInChildren<BoxCollider>())
            {
                var half = Vector3.Scale(bc.size, bc.transform.lossyScale) * 0.46f;
                var ctr = bc.transform.TransformPoint(bc.center) + Vector3.up * 0.04f;
                touching.AddRange(Physics.OverlapBox(ctr, half, bc.transform.rotation, ~(1 << LanternRig.ViewLayer), QueryTriggerInteraction.Ignore)
                    .Where(c => !c.transform.IsChildOf(armT) && c.bounds.max.y > bc.bounds.min.y + 0.08f).Select(c => c.name));
            }
            Assert.IsEmpty(touching, "扶手椅（碰撞盒縮 8%）裡沒有別的東西：" + string.Join(", ", touching));
            foreach (var age in new[] { LanternPrototypeQA.MemoryAge.Child, LanternPrototypeQA.MemoryAge.Teen, LanternPrototypeQA.MemoryAge.Adult })
            {
                qa.DebugSetAge(age);
                Settle(qa, 60);
                SitInArmchair(qa);
                WaitMemory(qa, () => qa.ArmchairRecalling);
                Assert.AreEqual("E 起身", qa.HomePrompt, age + "：可以起身");
                StandUp(qa);
                Assert.IsFalse(qa.HomeSeated || qa.HomeStandingUp, age + "：站起來了");
                AssertStoodInFront(qa);
                // 站起來之後可以正常走開（沒有卡在椅子和電視櫃之間）。
                var before = qa.Player.transform.position;
                var face = Quaternion.Euler(0f, qa.World.Home.SeatYaw, 0f) * Vector3.forward;
                float best = 0f;
                foreach (var side in new[] { Vector3.Cross(Vector3.up, face), Vector3.Cross(face, Vector3.up) })
                {
                    qa.Player.Teleport(before, Mathf.Atan2(side.x, side.z) * Mathf.Rad2Deg, 0f);
                    for (int i = 0; i < 45; i++) qa.Step(Dt, new ExploreInput { Move = new Vector2(0f, 1f) });
                    best = Mathf.Max(best, Flat(qa.Player.transform.position - before).magnitude);
                }
                Assert.Greater(best, 0.4f, age + "：起身後往旁邊走得開（實際 " + best.ToString("0.00") + " m）");
            }
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Adult, qa.Age);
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

        /// <summary>架子朝外（往廚房中間）的方向。</summary>
        private static Vector3 ShelfOut(LanternPrototypeQA qa) => AxisDir(qa.World.V2KitchenRoom.center - qa.World.Home.CupShelfSpot);

        private static Vector3 StoolBottom(LanternMovable s) { var b = s.Box.bounds; return new Vector3(b.center.x, b.min.y, b.center.z); }

        /// <summary>把凳子直接放到某個地上的位置（模擬玩家搬過去放下；實際的抓起搬動另有測試）。</summary>
        private static void DropStoolAt(LanternPrototypeQA qa, Vector3 floorPoint)
        {
            var s = qa.World.Home.KitchenStool;
            var d = floorPoint - StoolBottom(s);
            s.transform.position += d;
            var rb = s.Tether != null ? s.Tether.Body : null;
            if (rb != null) { rb.position = s.transform.position; rb.velocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
            Physics.SyncTransforms();
        }

        /// <summary>凳子放在架子前（故意偏一點），等它自己靠好。</summary>
        private static void StoolToShelf(LanternPrototypeQA qa)
        {
            var h = qa.World.Home;
            var side = Vector3.Cross(Vector3.up, ShelfOut(qa));
            // 玩家先退開（搬好放下之後人站在凳子後面，不會和凳子疊在一起）。
            qa.Player.Teleport(Before(h.StoolSpot, ShelfOut(qa), 1.3f), qa.Player.Yaw, 0f);
            qa.Step(Dt, ExploreInput.None);
            var drop = h.StoolSpot + side * 0.3f + ShelfOut(qa) * 0.2f;
            DropStoolAt(qa, drop);
            for (int i = 0; i < 120 && !qa.StoolAtShelf; i++) qa.Step(Dt, ExploreInput.None);
            var sb = StoolBottom(h.KitchenStool);
            Assert.IsTrue(qa.StoolAtShelf, "放在架子前附近：自己靠到正確位置（不用放得很準）。凳子 " + sb.ToString("F3") + "，目標 " + h.StoolSpot.ToString("F3")
                + "，放下 " + drop.ToString("F3") + "，速度 " + (h.KitchenStool.Tether.Body != null ? h.KitchenStool.Tether.Body.velocity.ToString("F2") : "-"));
        }

        /// <summary>站在凳子後面（離開架子那一側）對著凳面按 E 站上去。</summary>
        private static void StepUpOnStool(LanternPrototypeQA qa)
        {
            var s = qa.World.Home.KitchenStool;
            var top = new Vector3(s.Box.bounds.center.x, s.TopY, s.Box.bounds.center.z);
            Face(qa, top, Before(top, ShelfOut(qa), 0.75f));
            Assert.AreEqual("E 站上小凳子", qa.HomePrompt, "對著靠好的凳子：簡單的站上去提示");
            var boxBefore = s.Box.bounds.center;
            Press(qa);
            var boxPressed = s.Box.bounds.center;
            Assert.AreEqual(1, qa.StoolStep, "播站上去的動作");
            for (int i = 0; i < 60 && qa.StoolStep != 0; i++) qa.Step(Dt, ExploreInput.None);
            var feetEnd = qa.Player.transform.position;
            var boxEnd = s.Box.bounds.center;
            Settle(qa, 3);
            Assert.IsTrue(qa.OnKitchenStool, "站在凳子上。腳 " + qa.Player.transform.position.ToString("F3") + "（動作結束時 " + feetEnd.ToString("F3") + "），凳面 "
                + s.Box.bounds.center.ToString("F3") + " 大小 " + s.Box.bounds.size.ToString("F3") + "；凳子：按之前 " + boxBefore.ToString("F3") + " 按下後 " + boxPressed.ToString("F3")
                + " 動作結束 " + boxEnd.ToString("F3") + " kinematic " + s.Tether.Body.isKinematic + " 旋轉 " + s.transform.eulerAngles.ToString("F1") + " 目標 " + qa.World.Home.StoolSpot.ToString("F3"));
        }

        private static void AimShelfFromStool(LanternPrototypeQA qa)
        {
            var slot = qa.World.Home.CupShelf.transform.position;
            Aim(qa, slot); qa.Step(Dt, ExploreInput.None); Aim(qa, slot); qa.Step(Dt, ExploreInput.None); Aim(qa, slot);
        }

        /// <summary>青春期：凳子靠好 → 站上去 → 放杯子 → 等記憶播完（還在凳子上、還是青春期）。</summary>
        private static void PlaceCupFromStool(LanternPrototypeQA qa)
        {
            StoolToShelf(qa);
            StepUpOnStool(qa);
            Assert.AreSame(qa.World.Home.Cup, qa.Actions.Carrying, "站上凳子時杯子還在手上（E 沒有被拿去放下杯子）");
            AimShelfFromStool(qa);
            Assert.AreEqual("E 把杯子放上去", qa.Actions.Prompt, "站在凳子上：搆得到了");
            Press(qa);
            Assert.IsTrue(qa.CupRecalling, "放上去：短暫的記憶");
        }

        /// <summary>E 從凳子上下來，回傳（鏡頭高度下降量, 每格最大眼高變化）。</summary>
        private static Vector2 StepDown(LanternPrototypeQA qa)
        {
            float camBefore = qa.Cam.transform.position.y, last = qa.Player.EyeHeightValue, maxStep = 0f;
            Press(qa);
            Assert.AreEqual(2, qa.StoolStep, "播下凳子的動作");
            for (int i = 0; i < 60 && qa.StoolStep != 0; i++)
            {
                qa.Step(Dt, ExploreInput.None);
                maxStep = Mathf.Max(maxStep, Mathf.Abs(qa.Player.EyeHeightValue - last));
                last = qa.Player.EyeHeightValue;
            }
            Settle(qa, 3);
            return new Vector2(camBefore - qa.Cam.transform.position.y, maxStep);
        }

        [Test]
        public void Cup_TopShelfGap_TeenTooShort_CarriesTheStool_StepsUp_PlacesIt_GrowsWhileSteppingDown()
        {
            var qa = NewQa();
            var h = qa.World.Home;
            Assert.IsNotNull(h.CupShelf, "最上層架子上有杯子的位置");
            Assert.Greater(h.CupShelfSpot.y - LanternGraybox.V2Origin.y, 1.7f, "在最上層（成人才搆得到的高度）");
            Assert.IsTrue(qa.World.V2KitchenRoom.Contains(h.CupShelfSpot + Vector3.up * 0.05f), "在廚房裡");
            var shelfCups = qa.World.V2Root.GetComponentsInChildren<Transform>(true).Where(t => t.name == "GF_ShelfCup").ToList();
            Assert.AreEqual(2, shelfCups.Count, "一排同款杯子，中間空一個位子（環境線索）");
            Assert.IsTrue(shelfCups.All(c => Mathf.Abs(c.position.y - h.CupShelfSpot.y) < 0.05f), "同一層");
            Assert.IsNotNull(h.KitchenStool, "廚房有一張可以搬的小凳子");
            Assert.IsTrue(h.KitchenStool.gameObject.activeInHierarchy && qa.World.V2KitchenRoom.Contains(Center(h.KitchenStool)), "凳子在廚房裡看得到");
            Assert.IsFalse(qa.StoolAtShelf, "一開始不在架子前");
            TakeCup(qa);
            StringAssert.Contains("最高那一層", qa.Flow.Toast, "第一次拿起杯子：提示它平常放在哪裡");
            FaceCupShelf(qa);
            StringAssert.Contains("放不上去", qa.Actions.Prompt, "幼年：太高了");
            Press(qa);
            Assert.AreSame(h.Cup, qa.Actions.Carrying, "幼年放不上去");
            var home = h.Cup.HomeCenter;
            Face(qa, home, KitchenStand(qa, home));
            Press(qa);
            Assert.IsTrue(h.Cup.AtHome);
            // 青春期：直接伸手搆不到；按住 E 也不會再踮腳長高（舊的按住 E 拿掉了）。
            qa.DebugSetAge(LanternPrototypeQA.MemoryAge.Teen);
            Settle(qa, 60);
            TakeCup(qa);
            FaceCupShelf(qa);
            Assert.AreEqual(LanternPrototypeQA.CupTooHighTeen, qa.Actions.Prompt, "青春期：還差一點，要墊高");
            for (int i = 0; i < 60; i++) qa.Step(Dt, ExploreInput.None, new LanternActionInput { Interact = true });
            qa.Step(Dt, ExploreInput.None);
            Assert.AreSame(h.Cup, qa.Actions.Carrying, "按住 E 也放不上去");
            Assert.IsFalse(qa.CupRecalling);
            Assert.AreEqual(qa.TeenEyeHeight, qa.Player.EyeHeightValue, 1e-3f, "沒有踮腳長高");
            Assert.IsFalse(qa.World.Events.Has(LanternPrototypeQA.CupMemoryId));
            // 搬凳子、站上去、放杯子。
            PlaceCupFromStool(qa);
            StringAssert.Contains(LanternPrototypeQA.CupLines[0], qa.Subtitles.Visible, "播記憶");
            Assert.IsNull(qa.Actions.Carrying);
            Assert.Less(Vector3.Distance(h.Cup.transform.position, h.CupShelfSpot), 0.02f, "杯子在最上層中間的空位");
            Assert.IsTrue(h.Cup.AtHome, "架子就是它的原處");
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Teen, qa.Age, "放上去的時候還是青春期（下凳子才長大）");
            var feet = qa.Player.transform.position;
            for (int i = 0; i < 15; i++) qa.Step(Dt, new ExploreInput { Move = new Vector2(0f, 1f) });
            Assert.Less(Vector3.Distance(Flat(qa.Player.transform.position), Flat(feet)), 0.02f, "記憶播放中不會走下凳子");
            WaitMemory(qa, () => qa.CupRecalling);
            Assert.IsTrue(qa.OnKitchenStool, "記憶播完還站在凳子上");
            Assert.AreEqual("E 從小凳子上下來", qa.HomePrompt, "要主動下來");
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Teen, qa.Age);
            // 下凳子：過程中長成成人，所以眼睛降得比凳子高度少很多。
            float stoolH = h.KitchenStool.TopY - StoolBottom(h.KitchenStool).y;
            var down = StepDown(qa);
            Assert.IsFalse(qa.OnKitchenStool, "下來了");
            Assert.Less(qa.Player.transform.position.y - LanternGraybox.V2Origin.y, 0.15f, "站在地上");
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Adult, qa.Age, "下凳子之後：成人");
            Settle(qa, 60);
            Assert.AreEqual(LanternPrototypeQA.AdultEyeHeight, qa.Player.EyeHeightValue, 1e-3f, "平順長到成人眼高");
            Assert.Less(down.x, stoolH - 0.12f, "下凳子時視線降低的比凳子高度少（實際降 " + down.x.ToString("0.00") + " m，凳高 " + stoolH.ToString("0.00") + " m）");
            Assert.LessOrEqual(down.y, 1.3f * Dt + 1e-4f, "眼高是平順過渡（每格最多 " + down.y.ToString("0.000") + " m）");
            Assert.AreEqual(1, qa.World.Events.Count(LanternPrototypeQA.CupMemoryId));
            // 成人：直接搆得到架上的杯子；拿下來再放回去不會再播、不會再長大。
            var cupAt = Center(h.Cup);
            Face(qa, cupAt, KitchenStand(qa, cupAt, 1.1f));
            Assert.AreSame(h.Cup, qa.Actions.Aimed, "成人搆得到架子上的杯子");
            Press(qa);
            Assert.AreSame(h.Cup, qa.Actions.Carrying);
            Face(qa, h.Cup.HomeCenter, KitchenStand(qa, h.Cup.HomeCenter, 1.1f));
            StringAssert.Contains("放回原處", qa.Actions.Prompt);
            Press(qa);
            Assert.IsTrue(h.Cup.AtHome);
            Assert.IsFalse(qa.CupRecalling, "只發生一次");
            Assert.AreEqual(1, qa.World.Events.Count(LanternPrototypeQA.CupMemoryId));
            qa.StartV2();
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Child, qa.Age, "重新開始：回到幼年");
            Assert.IsFalse(qa.World.Events.Has(LanternPrototypeQA.CupMemoryId) || qa.World.Events.Has(LanternPrototypeQA.ArmchairMemoryId));
        }

        [Test]
        public void Cup_OnlyTheShelfGapCounts_DroppingItElsewhereDoesNothing()
        {
            var qa = NewQa();
            var h = qa.World.Home;
            qa.DebugSetAge(LanternPrototypeQA.MemoryAge.Teen);
            Settle(qa, 60);
            TakeCup(qa);
            // 放在別的檯面上：只是普通的放下，不播記憶、不長大。
            var k = qa.World.V2KitchenRoom;
            var floor = new Vector3(k.center.x, LanternGraybox.V2Origin.y, k.center.z);
            Face(qa, floor, floor + new Vector3(0f, 0.05f, -1.0f));
            if (qa.Actions.Prompt.StartsWith("E 放下")) Press(qa);
            Settle(qa, 5);
            Assert.IsFalse(qa.CupRecalling);
            Assert.IsFalse(qa.World.Events.Has(LanternPrototypeQA.CupMemoryId), "不是架子上的空位：不算");
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Teen, qa.Age);
        }

        [Test]
        public void Stool_CanBeGrabbedAndPutDown_AndSnapsOnlyNearTheShelf()
        {
            var qa = NewQa();
            var h = qa.World.Home;
            qa.DebugSetAge(LanternPrototypeQA.MemoryAge.Teen);
            Settle(qa, 60);
            var st = h.KitchenStool;
            var c = Center(st);
            Face(qa, c, KitchenStand(qa, c, 1.0f));
            Assert.AreSame(st.Tether, qa.Actions.Aimed, "瞄得到凳子（實際：" + qa.Actions.Aimed + "）");
            StringAssert.Contains("小凳子", qa.Actions.Prompt);
            Press(qa);
            Assert.AreSame(st.Tether, qa.Actions.Held, "抓起凳子");
            Press(qa);
            Assert.IsNull(qa.Actions.Held, "E 放下");
            // 離架子很遠：不會被吸過去。
            var k = qa.World.V2KitchenRoom;
            var far = new Vector3(k.center.x, LanternGraybox.V2Origin.y, k.center.z);
            if (FlatDistance(far, h.StoolSpot) < LanternPrototypeQA.StoolSnapRadius + 0.3f) far += (far - h.StoolSpot).normalized * 0.8f;
            far.y = LanternGraybox.V2Origin.y;
            DropStoolAt(qa, far);
            Settle(qa, 40);
            Assert.IsFalse(qa.StoolAtShelf, "放在別處：不會自己跑去架子前");
            Assert.Greater(FlatDistance(StoolBottom(st), h.StoolSpot), LanternPrototypeQA.StoolSnapRadius, "留在放下的地方");
            StoolToShelf(qa);
        }

        private static float FlatDistance(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        [Test]
        public void Cup_ChildCannotSkipToAdult_EvenOnTheStool()
        {
            var qa = NewQa();
            var h = qa.World.Home;
            TakeCup(qa);
            StoolToShelf(qa);
            var s = h.KitchenStool;
            var top = new Vector3(s.Box.bounds.center.x, s.TopY, s.Box.bounds.center.z);
            Face(qa, top, Before(top, ShelfOut(qa), 0.75f));
            if (qa.HomePrompt == "E 站上小凳子")
            {
                Press(qa);
                for (int i = 0; i < 60 && qa.StoolStep != 0; i++) qa.Step(Dt, ExploreInput.None);
                AimShelfFromStool(qa);
            }
            else FaceCupShelf(qa);
            StringAssert.Contains("放不上去", qa.Actions.Prompt, "幼年站在凳子上也搆不到");
            Press(qa);
            Assert.AreSame(h.Cup, qa.Actions.Carrying);
            Assert.IsFalse(qa.CupRecalling);
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Child, qa.Age, "幼年不能跳過青春期");
            Assert.IsFalse(qa.World.Events.Has(LanternPrototypeQA.CupMemoryId));
        }

        [Test]
        public void Cup_TeleportOrLeaveMidFlow_NoStuckCup_NoAgeConfusion_NoDoubleGrowth()
        {
            var qa = NewQa();
            var h = qa.World.Home;
            qa.DebugSetAge(LanternPrototypeQA.MemoryAge.Teen);
            Settle(qa, 60);
            TakeCup(qa);
            // 1) 站在凳子上、杯子還沒放：傳送走 → 什麼都沒發生，杯子還在手上。
            StoolToShelf(qa);
            StepUpOnStool(qa);
            qa.GoTo("V2Shop");
            Settle(qa, 30);
            Assert.AreEqual(0, qa.StoolStep);
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Teen, qa.Age, "沒放上去：還是青春期");
            Assert.IsTrue(qa.Actions.Carrying == h.Cup || h.Cup.AtHome, "杯子不會卡在半空：還在手上，或照傳送的規則回到原處");
            Assert.IsFalse(qa.World.Events.Has(LanternPrototypeQA.CupMemoryId));
            // 2) 回來（進度不重置：凳子還在架子前），站上去、放上去，記憶播到一半傳送走 → 記憶已經發生：補上成人，只長一次。
            qa.GoTo("V2Kitchen");
            Settle(qa, 30);
            Assert.IsTrue(qa.StoolAtShelf, "凳子還在架子前（進度不重置）");
            if (qa.Actions.Carrying != h.Cup) TakeCup(qa);
            StepUpOnStool(qa);
            AimShelfFromStool(qa);
            Press(qa);
            Assert.IsTrue(qa.CupRecalling);
            qa.GoTo("V2Shop");
            Settle(qa, 60);
            Assert.IsFalse(qa.CupRecalling, "傳送：記憶中斷");
            Assert.IsFalse(qa.CupGrowPending);
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Adult, qa.Age, "杯子已經放上去：不會卡在青春期");
            Assert.IsTrue(h.Cup.AtHome && Vector3.Distance(h.Cup.transform.position, h.CupShelfSpot) < 0.02f, "杯子留在架子上");
            Assert.AreEqual(1, qa.World.Events.Count(LanternPrototypeQA.CupMemoryId));
            // 3) 再回廚房、再站上凳子再下來：不會再長大（也不會倒退）。
            qa.GoTo("V2Kitchen");
            Settle(qa, 30);
            StepUpOnStool(qa);
            Assert.AreEqual("E 從小凳子上下來", qa.HomePrompt);
            StepDown(qa);
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Adult, qa.Age);
            Assert.AreEqual(1, qa.World.Events.Count(LanternPrototypeQA.CupMemoryId), "沒有重複");
        }

        [Test]
        public void Cup_StepOffByWalking_AfterTheMemory_AlsoGrowsOnce()
        {
            var qa = NewQa();
            qa.DebugSetAge(LanternPrototypeQA.MemoryAge.Teen);
            Settle(qa, 60);
            TakeCup(qa);
            PlaceCupFromStool(qa);
            WaitMemory(qa, () => qa.CupRecalling);
            // 往任何方向走：也是播下凳子的動作（不會直接從凳子邊緣掉下去）。
            qa.Step(Dt, new ExploreInput { Move = new Vector2(0f, 1f) });
            Assert.AreEqual(2, qa.StoolStep, "走一步：下凳子");
            for (int i = 0; i < 60 && qa.StoolStep != 0; i++) qa.Step(Dt, ExploreInput.None);
            Settle(qa, 3);
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Adult, qa.Age);
            Assert.AreEqual(1, qa.World.Events.Count(LanternPrototypeQA.CupMemoryId));
        }

        // ---------------- 互動容錯與靠近提示（2026-12-08 試玩確認，正式遊戲開著） ----------------

        [Test]
        public void GuidanceAssist_IsOnInTheFormalGame()
        {
            var qa = NewQa();
            Assert.IsTrue(qa.Actions.GuidanceAssist, "正式遊戲：互動容錯＋靠近提示打開");
        }

        [Test]
        public void GuidanceAssist_AimStaysOnTheArmchairWhenSlightlyOff_AndNearbyThingsNudgeTheCrosshair()
        {
            var qa = NewQa();
            var h = qa.World.Home;
            var c = Center(h.Armchair);
            Face(qa, c, h.StandSpot + Vector3.up * 0.05f);
            Assert.AreSame(h.Armchair, qa.Actions.Aimed, "正對著扶手椅");
            Assert.AreEqual("E 坐進扶手椅", qa.Actions.Prompt, "清楚的提示");
            float yaw = qa.Player.Yaw, pitch = qa.Player.Pitch;
            qa.Player.Teleport(qa.Player.transform.position, yaw + 13f, pitch);
            qa.Step(Dt, ExploreInput.None);
            Assert.AreSame(h.Armchair, qa.Actions.Aimed, "準心滑開 13°：還算對著扶手椅（不用很精準）");
            // 轉開很多：不再對著，但手邊有東西時準心有一點變化（不指出是哪一個）。
            qa.Player.Teleport(qa.Player.transform.position, yaw + 32f, pitch);
            qa.Step(Dt, ExploreInput.None);
            Assert.IsTrue(qa.Actions.Aimed != null || qa.Actions.Near != null, "轉開 32°：不是對著就是在附近");
            if (qa.Actions.Aimed == null) Assert.AreSame(h.Armchair, qa.Actions.Near);
            qa.Player.Teleport(qa.Player.transform.position, yaw + 180f, pitch);
            qa.Step(Dt, ExploreInput.None);
            Assert.AreNotSame(h.Armchair, qa.Actions.Aimed, "背對著：不再對著扶手椅");
            Assert.AreNotSame(h.Armchair, qa.Actions.Near, "背對著：不算在附近");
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
            PlaceCupFromStool(qa);
            WaitMemory(qa, () => qa.CupRecalling);
            StepDown(qa);
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Adult, qa.Age, "扶手椅 → 杯子：幼年 → 青春期 → 成人");
            qa.GoTo("V2Shop");
            Settle(qa, 30);
            Assert.AreEqual(LanternPrototypeQA.MemoryAge.Adult, qa.Age, "回到改衣店也不倒退");
        }
    }
}
