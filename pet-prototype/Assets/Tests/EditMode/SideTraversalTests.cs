using NUnit.Framework;
using PetProto.ToyFactory;
using UnityEditor;
using UnityEngine;

namespace PetProto.Tests
{
    /// <summary>橫版第一段：全部用玩家按得到的鍵走，不直接改狀態。</summary>
    public sealed class SideTraversalTests
    {
        private const float Dt = 1f / 60f;
        private SideTraversal game;

        [SetUp]
        public void Open()
        {
            game = new GameObject("Side test").AddComponent<SideTraversal>();
            game.Build();
            Wait(0.2f);
        }

        [TearDown]
        public void Close() => Object.DestroyImmediate(game.gameObject);

        private void Wait(float seconds, float x = 0f, float y = 0f)
        {
            for (float t = 0f; t < seconds; t += Dt) game.Step(new SideInput(x, y), Dt);
        }

        private void Press() => game.Step(new SideInput(0f, 0f, false, true), Dt);
        private void Jump(float x = 0f) => game.Step(new SideInput(x, 0f, true), Dt);

        private void WalkTo(float target)
        {
            for (int i = 0; i < 600 && Mathf.Abs(game.Position.x - target) > 0.08f; i++)
                game.Step(new SideInput(Mathf.Sign(target - game.Position.x)), Dt);
            Wait(0.25f);
            Assert.AreEqual(target, game.Position.x, 0.4f, "走不到 X " + target);
        }

        private void Stand(float height, string where)
        {
            Assert.IsTrue(game.Player.Grounded, where + "：沒站穩");
            Assert.AreEqual(height, game.Position.y, 0.06f, where);
        }

        private void ToDeck()
        {
            WalkTo(SideTraversal.LadderX);
            Press();
            Wait(2.2f, 0f, 1f);
            Assert.AreEqual(SidePose.Walk, game.Pose);
            Stand(SideTraversal.DeckTop, "維修台");
        }

        private void ToDock()
        {
            ToDeck();
            WalkTo(-3f);
            Stand(SideTraversal.DeckTop, "吊台");
            Press();
            Assert.IsTrue(game.Riding);
            Wait(7f);
            Assert.IsTrue(game.Hoist.AtTop);
            Stand(SideHoist.Top.y, "短台");
        }

        [Test]
        public void WholeRouteNeedsNoJump()
        {
            Stand(0f, "起點");
            Assert.AreEqual(SideBand.Floor, game.Band);
            ToDock();
            Assert.AreEqual(2f, game.Position.x, 0.2f, "人要跟著吊台一起到");
            Assert.AreEqual(SideBand.Shelf, game.Band);
            int arrived = 0;
            game.OnArrive += () => arrived++;
            Wait(1.6f, -1f);
            Wait(0.6f);
            Assert.IsTrue(game.Arrived);
            Assert.AreEqual(1, arrived);
        }

        [Test]
        public void LadderCanBeUsedBothWaysAndLeftHalfway()
        {
            WalkTo(SideTraversal.LadderX + 0.6f);
            Press();
            Assert.AreEqual(SidePose.Climb, game.Pose);
            Wait(0.9f, 0f, 1f);
            Assert.AreEqual(SideTraversal.LadderX, game.Position.x, 0.01f, "要吸到梯子中間");
            float half = game.Position.y;
            Wait(0.5f);
            Assert.AreEqual(half, game.Position.y, 0.001f, "放開按鍵要停住");
            Assert.AreEqual(0.31f, Mathf.Abs(game.Player.HandLeft.position.y - game.Player.HandRight.position.y), 0.01f, "雙手抓相鄰橫桿");
            Wait(1.5f, 0f, -1f);
            Stand(0f, "退回梯腳");
            Wait(2.2f, 0f, 1f);
            Stand(SideTraversal.DeckTop, "按上也能爬");
            Wait(2.2f, 0f, -1f);
            Stand(0f, "從台上往下爬");
            Press();
            Wait(1f, 0f, 1f);
            Jump();
            Wait(0.8f);
            Stand(0f, "放手落地");
        }

        [Test]
        public void HoldingUpAtTheTopDoesNotGrabAgain()
        {
            ToDeck();
            Wait(1f, 0f, 1f);
            Assert.AreEqual(SidePose.Walk, game.Pose);
            WalkTo(-8.6f);
            Stand(SideTraversal.DeckTop, "維修台左邊");
        }

        [TestCase(-1f)]
        [TestCase(1f)]
        public void RiderCannotWalkOrJumpOffMovingHoist(float push)
        {
            ToDeck();
            WalkTo(-3f);
            Press();
            for (int i = 0; i < 300 && game.Hoist.Moving && !game.Arrived; i++)
            {
                // 經過出貨口時跳起來可以直接站上去，這裡只在升高時測跳
                game.Step(new SideInput(push, 0f, i % 50 == 10 && game.Hoist.At.x < -2.9f), Dt);
                Assert.Greater(game.Position.y, game.Hoist.At.y - 0.1f, "掉下吊台");
                Assert.Less(Mathf.Abs(game.Position.x - game.Hoist.At.x), SideHoist.HalfWidth, "走出吊台");
            }
        }

        [Test]
        public void HoistCanBeCalledBackAndRiddenAgain()
        {
            ToDeck();
            WalkTo(-3f);
            Press();
            Wait(7f);
            WalkTo(3f);
            Wait(1.2f, 1f);   // 從短台右端走下去
            Wait(1f);
            Assert.AreEqual(SidePose.Walk, game.Pose);
            Stand(SideHoist.Top.y, "失足後回短台");
            WalkTo(3.1f);
            Press();
            Assert.IsTrue(game.Riding, "吊台還在，搭它下去");
            Wait(7f);
            Assert.IsTrue(game.Hoist.AtBottom);
            Stand(SideTraversal.DeckTop, "搭下來");
            Press();
            Wait(7f);
            Stand(SideHoist.Top.y, "再搭一次");
        }

        [Test]
        public void EmptyHoistComesWhenCalledFromEitherEnd()
        {
            ToDock();
            Assert.IsNull(game.UseHint(out _), "剛到站不要叫人下去");
            WalkTo(3.1f);
            Press();
            // 搭下去後走到維修台，再把空台送走、叫回來
            Wait(7f);
            WalkTo(-5.2f);
            Stand(SideTraversal.DeckTop, "跨過 0.2 m 的縫");
            game.Hoist.Go();
            Wait(5f);
            Assert.IsTrue(game.Hoist.AtTop);
            Assert.AreEqual("叫來", game.UseHint(out _));
            Press();
            Assert.IsFalse(game.Riding);
            Wait(5f);
            Assert.IsTrue(game.Hoist.AtBottom);
            Stand(SideTraversal.DeckTop, "等吊台");
        }

        [Test]
        public void WalkingOffTheDeckJustLandsOnTheFloor()
        {
            ToDeck();
            game.Hoist.Go();
            Wait(5f);
            Wait(1.6f, 1f);
            Wait(0.5f);
            Stand(0f, "從維修台走下去");
            Assert.AreEqual(SidePose.Walk, game.Pose);
        }

        [Test]
        public void MissedJumpAtTheExitStillGetsThere()
        {
            ToDock();
            WalkTo(1.4f);
            Jump(-1f);
            Wait(1.5f, -1f);
            Wait(1.2f);
            Assert.IsTrue(game.Arrived);
            Wait(1.5f, -1f);   // 一直往左走會掉下去，要回到出貨口
            Wait(1.2f);
            Assert.Greater(game.Position.y, 7f, "失足後不用重爬");
        }

        [Test]
        public void SlowFramesPlayTheSame()
        {
            WalkTo(SideTraversal.LadderX);
            Press();
            for (int i = 0; i < 50; i++) game.Step(new SideInput(0f, 1f), 0.05f);
            Stand(SideTraversal.DeckTop, "慢幀爬梯");
            for (int i = 0; i < 24; i++) game.Step(new SideInput(1f), 0.05f);
            Press();
            for (int i = 0; i < 140; i++) game.Step(new SideInput(0f), 0.05f);
            Stand(SideHoist.Top.y, "慢幀搭乘");
        }

        [Test]
        public void WallsAndRestart()
        {
            Wait(5f, 1f);
            Assert.AreEqual(SideTraversal.Bound, game.Position.x, 0.1f);
            Assert.AreEqual(SideTraversal.Lane, game.Player.transform.position.z, 0.01f);
            game.Restart();
            Wait(0.2f);
            Assert.AreEqual(SideTraversal.StartX, game.Position.x, 0.01f);
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/SideTraversal.unity"));
        }
    }
}