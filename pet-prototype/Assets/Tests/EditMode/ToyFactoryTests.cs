using System.Collections.Generic;
using NUnit.Framework;
using PetProto.ToyFactory;
using UnityEngine;

namespace PetProto.Tests
{
    /// <summary>用跟玩家一樣的輸入實際走灰盒：只有方向、跳和按鍵。只有測單一機關時才把主角先放到旁邊。</summary>
    public sealed class ToyFactoryTests
    {
        private const float Frame = 1f / 60f;
        private ToyFactoryGame game;
        private SimulationMode simulation;

        private struct Stop
        {
            public Vector3 At;
            public bool Jump;
            public Stop(float x, float z, bool jump = false) { At = new Vector3(x, 0f, z); Jump = jump; }
        }

        private static readonly Stop[] ToVillage = { new Stop(-2f, 8f), new Stop(0f, 17f) };
        private static readonly Stop[] ToYard = { new Stop(6f, 20f), new Stop(16.5f, 20f), new Stop(18.8f, 20f, true), new Stop(21f, 20f), new Stop(38f, 20f) };
        private static readonly Stop[] SideBranch =
        {
            new Stop(38.4f, 16.9f), new Stop(38.5f, 15f, true), new Stop(39f, 14.4f), new Stop(40f, 12.9f, true),
            new Stop(40.9f, 12f), new Stop(41.8f, 11.2f, true), new Stop(42.5f, 10.8f), new Stop(44.5f, 10f, true),
            new Stop(47.4f, 9.6f), new Stop(50.8f, 9.2f), new Stop(53.4f, 8.8f, true), new Stop(54.2f, 8.8f), new Stop(54.2f, 14f),
        };
        private static readonly Stop[] ToLine = { new Stop(51f, 20f), new Stop(52.5f, 33f), new Stop(52f, 36f), new Stop(24f, 36f), new Stop(21f, 36f) };
        private static readonly Stop[] ToGap = { new Stop(21f, 14f), new Stop(12.7f, 17.09f) };
        private static readonly Stop[] ToTreasure = { new Stop(9.8f, 18.1f, true), new Stop(0f, 21.5f) };
        private static readonly Stop[] ToHome = { new Stop(-4f, 21.5f), new Stop(-4.2f, 18f), new Stop(-2f, 12f), new Stop(-2f, 0f) };

        [SetUp]
        public void Open()
        {
            simulation = Physics.simulationMode;
            game = new GameObject("Toy factory test").AddComponent<ToyFactoryGame>();
            game.Build();
        }

        [TearDown]
        public void Close()
        {
            Object.DestroyImmediate(game.gameObject);
            Physics.simulationMode = simulation;   // EditMode 不會呼叫 OnDisable
        }

        private Vector3 At => game.Player.transform.position;

        private void Wait(int frames, FactoryInput input = default)
        {
            for (int i = 0; i < frames; i++) game.Step(Frame, input);
        }

        private void Press() => game.Step(Frame, new FactoryInput { Use = true });

        private FactoryItem Item(string id) => game.World.Items.Find(item => item.Id == id);

        private void Put(float x, float y, float z, float yaw = 0f)
        {
            game.Player.Teleport(new Vector3(x, y, z), yaw);
            game.View.Begin(yaw);
            Wait(12);
        }

        /// <summary>照教學做：撿木扣、裝上、等盒蓋倒下。</summary>
        private void OpenHome()
        {
            Wait(20);
            Walk(new[] { new Stop(-0.8f, 0.7f) });
            Assert.AreEqual(game.World.Button, game.Hands.Target);
            Press();
            Assert.IsNotNull(game.Hands.Small);
            Walk(new[] { new Stop(0.9f, 1.6f) });
            Press();
            Assert.IsTrue(game.World.Latch.Filled);
            Wait(70);
        }

        // 要走的方向換算成按鍵。跟鏡會記住按下時的「前方」，方向沒大改之前都照它算
        private Vector2 Keys(Vector3 away, Vector2 last)
        {
            var push = Vector3.ClampMagnitude(away * 4f, 1f);
            var local = Quaternion.Euler(0f, -game.Follow.MoveYaw, 0f) * push;
            var keys = new Vector2(local.x, local.z);
            if (last != Vector2.zero && Vector2.Angle(last, keys) < 14f) return keys;
            local = Quaternion.Euler(0f, -game.View.Yaw, 0f) * push;
            return new Vector2(local.x, local.z);
        }

        private void Walk(IEnumerable<Stop> stops, float patience = 14f)
        {
            var locked = Vector2.zero;   // 跟鏡現在記著的按鍵
            foreach (var stop in stops)
            {
                bool jump = stop.Jump;
                float spent = 0f;
                while (true)
                {
                    var away = stop.At - game.Player.transform.position;
                    away.y = 0f;
                    if (away.magnitude < 0.25f && game.Player.Grounded) break;
                    var keys = Keys(away, locked);
                    if (locked == Vector2.zero || Vector2.Angle(locked, keys) >= 14f) { game.Step(Frame, default); locked = keys = Keys(away, Vector2.zero); }
                    game.Step(Frame, new FactoryInput { Move = keys, Jump = jump });
                    jump = false;
                    spent += Frame;
                    Assert.Less(spent, patience, $"卡住了：要去 {stop.At}，停在 {game.Player.transform.position}");
                }
            }
        }

        [Test]
        public void FullLoopFromHomeAndBack()
        {
            OpenHome();
            Walk(ToVillage);
            Assert.AreEqual(FactoryLeg.ToYard, game.Leg);
            Walk(ToYard);
            Assert.AreEqual(FactoryLeg.ToLine, game.Leg);
            Walk(ToLine);
            Assert.AreEqual(FactoryLeg.ToTreasure, game.Leg);
            Walk(ToGap);
            Walk(ToTreasure);
            Assert.IsTrue(game.HasTreasure);
            Walk(ToHome);
            Assert.AreEqual(FactoryLeg.Done, game.Leg);
            Assert.AreEqual(0, game.Returns, "正常走完不應該掉出地圖");
        }

        [Test]
        public void SideBranchCanBeClimbedAndLeft()
        {
            OpenHome();
            Walk(ToVillage);
            Walk(ToYard);
            Walk(SideBranch);
            Assert.IsTrue(game.HasSideTreasure);
            Walk(ToLine);
            Assert.AreEqual(FactoryLeg.ToTreasure, game.Leg, "拿完支路還能接回主路");
        }

        [Test]
        public void MissingTheGapLandsOnClothAndCanClimbBack()
        {
            OpenHome();
            Walk(ToVillage);
            Walk(ToYard);
            Walk(ToLine);
            Walk(ToGap);
            var step = (FactoryWorld.GapFrom - FactoryWorld.Corner).normalized;
            var side = Vector3.Cross(Vector3.up, step).normalized;
            var middle = (FactoryWorld.GapFrom + FactoryWorld.GapTo) * 0.5f;
            Walk(new[] { new Stop(middle.x, middle.z) });   // 不跳，直接走進斷口
            Assert.AreEqual(FactoryWorld.LineLevel - 1.7f, game.Player.transform.position.y, 0.1f, "應該落在布上");
            Vector3 foot = middle + side * 2f + step * 0.3f, low = middle - step + side * 2f, high = low - step * 1.15f, belt = high - side * 1.6f;
            Walk(new[] { new Stop(foot.x, foot.z), new Stop(low.x, low.z, true), new Stop(high.x, high.z, true), new Stop(belt.x, belt.z, true) });
            Assert.AreEqual(FactoryWorld.LineLevel, game.Player.transform.position.y, 0.1f, "應該爬回輸送帶");
            Assert.AreEqual(0, game.Returns);
        }

        [Test]
        public void TreasureIsVisibleFromHomeButOutOfReach()
        {
            for (int i = 0; i < 30; i++)
            {
                game.Step(Frame, default);
                Assert.Less(game.Player.transform.position.y, FactoryWorld.Start.y + 0.05f, "沒按鍵不能自己跳起來");
            }
            Assert.IsTrue(game.Player.Grounded);
            var prize = game.World.Treasure.position;
            var seen = game.Eye.WorldToViewportPoint(prize);
            Assert.That(seen.z > 0f && seen.x > 0f && seen.x < 1f && seen.y > 0f && seen.y < 1f, $"寶物不在開場畫面裡：{seen}");
            Assert.IsFalse(Physics.Linecast(game.Eye.transform.position, prize, out var hit), $"被 {(hit.collider ? hit.collider.name : "")} 擋住");
            OpenHome();
            Walk(ToVillage);
            Walk(new[] { new Stop(0f, 21.5f) });
            Assert.IsFalse(game.HasTreasure, "站在寶物正下方不能拿到");
        }

        [Test]
        public void ReturnKeyGoesBackToTheLastArea()
        {
            OpenHome();
            Walk(ToVillage);
            Walk(new[] { new Stop(6f, 20f) });
            game.Step(Frame, new FactoryInput { Return = true });
            Assert.Less(Vector3.Distance(game.Player.transform.position, FactoryWorld.Plaza), 0.6f);
        }

        [Test]
        public void ShutLidKeepsThePlayerInAndAThrownButtonStillOpensIt()
        {
            Wait(20);
            for (int i = 0; i < 240; i++) game.Step(Frame, new FactoryInput { Move = Vector2.up, Jump = i % 45 == 0 });
            Assert.Less(At.z, 5f, "盒蓋還沒開就走出去了");
            Assert.IsFalse(game.World.LidOpen);
            Walk(new[] { new Stop(-0.8f, 0.7f) });
            Press();
            game.Hands.Throw(game.Hands.Left.Held != null ? HandSide.Left : HandSide.Right, new Vector3(0f, 2f, 9f));   // 丟過頭
            Wait(150);
            Assert.IsTrue(FactoryWorld.InHome(game.World.Button.transform.position), "木扣要留在撿得到的地方");
            game.World.Button.transform.position = game.World.Latch.Point.position + new Vector3(0f, 0.3f, -0.2f);
            Wait(80);
            Assert.IsTrue(game.World.LidOpen, "丟得夠準也要能裝上");
        }

        [Test]
        public void LargeCrateTakesBothHandsAndStopsAtWalls()
        {
            var crate = Item("W1-02.roof-crate");
            Put(-4.2f, 0.05f, 11.3f);
            Press();
            Assert.AreEqual(crate, game.Hands.Load);
            Assert.AreEqual(crate, game.Hands.Left.Held);
            Assert.AreEqual(crate, game.Hands.Right.Held);
            float from = At.y;
            for (int i = 0; i < 40; i++)
            {
                game.Step(Frame, new FactoryInput { Jump = true });
                Assert.Less(At.y, from + 0.05f, "搬大箱子不能跳");
            }
            // 往房子的牆一直走：箱子不能進牆裡
            Put(-12.6f, 0.05f, 11f, 90f);
            game.View.Begin(0f);
            Wait(200, new FactoryInput { Move = Vector2.up });
            Put(-8.5f, 0.05f, 11f);
            Wait(200, new FactoryInput { Move = Vector2.up });
            Assert.Less(crate.Shape.bounds.max.z, FactoryWorld.LowRoof.z - 2.25f + 0.05f);
            Press();
            Assert.IsTrue(game.Hands.Empty);
            Wait(40);
            Assert.AreEqual(0.4f, crate.transform.position.y, 0.05f, "箱子要平放在地上");
        }

        [Test]
        public void CrateLetsThePlayerReachTheRoofs()
        {
            Put(-4.2f, 0.05f, 11.3f);
            Press();
            Walk(new[] { new Stop(-3.4f, 14f), new Stop(-2.4f, 16f), new Stop(-3f, 16f) });
            Wait(20);
            Press();
            Wait(20);
            Assert.IsTrue(game.Hands.Empty);
            var crate = Item("W1-02.roof-crate").transform.position;
            Walk(new[] { new Stop(-2.2f, 16f), new Stop(crate.x + 0.1f, crate.z, true), new Stop(-5.3f, 16f, true) });
            Assert.AreEqual(FactoryWorld.AwningAt.y, At.y, 0.1f, "應該站在雨棚上");
            Walk(new[] { new Stop(-7.6f, 16.4f, true) });
            Assert.AreEqual(FactoryWorld.LowRoof.y, At.y, 0.1f);
            Walk(new[] { new Stop(-9.2f, 17.6f), new Stop(-9.9f, 23.1f), new Stop(-8f, 23f) });
            Assert.AreEqual(FactoryWorld.HighRoof.y, At.y, 0.1f);
            Press();
            Assert.AreEqual("W1-02.roof-toy", game.Hands.Small?.Id);
        }

        [Test]
        public void GateCratesBlockWalkingButCanBeMoved()
        {
            Put(16.1f, 0.05f, 19.4f, 90f);
            Press();
            Assert.AreEqual("W1-02.long-crate", game.Hands.Load?.Id);
            Walk(new[] { new Stop(13f, 19.4f), new Stop(13f, 17f) });
            Press();
            Wait(20);
            Assert.IsTrue(game.Hands.Empty);
            Walk(new[] { new Stop(15f, 19.2f), new Stop(20f, 19.2f) });
            Assert.Less(At.y, 0.1f, "搬開之後不用跳就能過");
        }

        [Test]
        public void EachHandCanHoldItsOwnThing()
        {
            var first = Item("W1-02.spool-1");
            var second = Item("W1-02.spool-2");
            Put(2f, 0.1f, 22.8f);
            Assert.IsTrue(game.Hands.Grab(first, HandSide.Left));
            Assert.IsTrue(game.Hands.Grab(second, HandSide.Right));
            Assert.IsFalse(game.Hands.Grab(Item("W1-02.spool-3"), HandSide.Right), "同一隻手不能拿兩個");
            Wait(20);
            Assert.Less(game.Player.transform.InverseTransformPoint(first.transform.position).x, 0f);
            Assert.Greater(game.Player.transform.InverseTransformPoint(second.transform.position).x, 0f);
            game.Hands.PutDown(HandSide.Left);
            Assert.IsNull(game.Hands.Left.Held);
            Assert.AreEqual(second, game.Hands.Right.Held);
        }

        [Test]
        public void SwitchKeyPicksAnotherTarget()
        {
            Put(2.5f, 0.1f, 22.7f);
            var first = game.Hands.Target;
            Assert.IsNotNull(first);
            game.Step(Frame, new FactoryInput { Switch = true });
            Assert.AreNotEqual(first, game.Hands.Target);
            var chosen = game.Hands.Target;
            Wait(30);
            Assert.AreEqual(chosen, game.Hands.Target, "自己選的目標不能跳掉");
        }

        [Test]
        public void AimingHitsEveryBoard()
        {
            for (int i = 0; i < 3; i++)
            {
                var spool = Item($"W1-02.spool-{i + 1}");
                Put(1.6f + i * 0.9f, 0.1f, 22.9f);
                Assert.IsTrue(game.Hands.Grab(spool, HandSide.Right));
                var post = new[] { new Vector3(1.4f, 1f, 26.6f), new Vector3(3.3f, 1.8f, 28f), new Vector3(5.2f, 2.8f, 30f) }[i];
                // 跟玩家一樣用滑鼠修正，直到落點在靶上
                for (int frame = 0; frame < 400; frame++)
                {
                    var off = Quaternion.Inverse(game.Eye.transform.rotation) * (post - game.Eye.transform.position);
                    float right = Mathf.Atan2(off.x, off.z) * Mathf.Rad2Deg;
                    float up = Mathf.Atan2(off.y, off.z) * Mathf.Rad2Deg - 6f - game.Hands.Lift;
                    var look = new Vector2(Mathf.Clamp(right, -1f, 1f), Mathf.Clamp(up, -1f, 1f));
                    game.Step(Frame, new FactoryInput { Aim = true, Look = look });
                    if (frame > 20 && Mathf.Abs(right) < 0.3f && Mathf.Abs(up) < 0.3f) break;
                }
                Assert.IsTrue(game.Hands.Aiming);
                game.Step(Frame, new FactoryInput { Aim = true, Throw = true });
                Wait(120);
                Assert.IsTrue(game.World.Boards[i].Hit, $"第 {i + 1} 個靶沒中，準星落點 {game.Hands.Landing}");
            }
        }

        [Test]
        public void SkippingThePlazaStillSavesTheYard()
        {
            OpenHome();
            Walk(new[] { new Stop(-2f, 8f), new Stop(3.5f, 13.2f), new Stop(12f, 13.2f), new Stop(18.2f, 11.6f) });
            Walk(new[] { new Stop(20.6f, 11.6f), new Stop(23.5f, 11.6f, true) });
            Assert.AreEqual(FactoryPlace.Yard, game.Place);
            game.Step(Frame, new FactoryInput { Return = true });
            Assert.Less(Vector3.Distance(At, new Vector3(38f, FactoryWorld.YardLevel, 20f)), 0.6f, "不能把人送回家");
        }

        [Test]
        public void ReturnKeySendsCarriedThingsBack()
        {
            var crate = Item("W1-02.roof-crate");
            var seat = crate.transform.position;
            Put(-4.2f, 0.05f, 11.3f);
            Press();
            Walk(new[] { new Stop(0f, 13f) });
            game.Step(Frame, new FactoryInput { Return = true });
            Wait(30);
            Assert.IsTrue(game.Hands.Empty);
            Assert.Less(Vector3.Distance(crate.transform.position, seat), 0.2f);
        }

        [Test]
        public void HouseRoofIsTooFarToSkipTheYard()
        {
            foreach (float z in new[] { 26.5f, 27.5f, 28.5f })
            {
                Put(15.6f, 5.3f, z, 90f);
                game.Player.Teleport(new Vector3(15.6f, 5.25f, z), 90f);
                for (int i = 0; i < 90; i++) game.Step(Frame, new FactoryInput { Move = Vector2.up, Jump = At.x > 16.45f });
                Assert.Less(At.y, 4.5f, "從屋頂直接跳上輸送帶了");
            }
        }
    }
}
