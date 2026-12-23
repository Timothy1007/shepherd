using System.Collections.Generic;
using NUnit.Framework;
using PetProto.ToyFactory;
using UnityEngine;

namespace PetProto.Tests
{
    /// <summary>用跟玩家一樣的輸入實際走灰盒：只有方向和跳，沒有瞬移。</summary>
    public sealed class ToyFactoryTests
    {
        private const float Frame = 1f / 60f;
        private ToyFactoryGame game;

        private struct Stop
        {
            public Vector3 At;
            public bool Jump;
            public Stop(float x, float z, bool jump = false) { At = new Vector3(x, 0f, z); Jump = jump; }
        }

        private static readonly Stop[] ToVillage = { new Stop(-2f, 8f), new Stop(0f, 17f) };
        private static readonly Stop[] ToYard = { new Stop(6f, 20f), new Stop(21f, 20f), new Stop(38f, 20f) };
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
            game = new GameObject("Toy factory test").AddComponent<ToyFactoryGame>();
            game.Build();
        }

        [TearDown]
        public void Close() => Object.DestroyImmediate(game.gameObject);

        private void Walk(IEnumerable<Stop> stops, float patience = 14f)
        {
            foreach (var stop in stops)
            {
                bool jump = stop.Jump;
                float spent = 0f;
                while (true)
                {
                    var away = stop.At - game.Player.transform.position;
                    away.y = 0f;
                    if (away.magnitude < 0.25f && game.Player.Grounded) break;
                    var local = Quaternion.Euler(0f, -game.View.Yaw, 0f) * Vector3.ClampMagnitude(away * 4f, 1f);
                    game.Step(Frame, new FactoryInput { Move = new Vector2(local.x, local.z), Jump = jump });
                    jump = false;
                    spent += Frame;
                    Assert.Less(spent, patience, $"卡住了：要去 {stop.At}，停在 {game.Player.transform.position}");
                }
            }
        }

        [Test]
        public void FullLoopFromHomeAndBack()
        {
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
            Assert.IsFalse(Physics.Linecast(game.Player.transform.position + Vector3.up * 0.7f, prize, out var hit), $"被 {(hit.collider ? hit.collider.name : "")} 擋住");
            Walk(ToVillage);
            Walk(new[] { new Stop(0f, 21.5f) });
            Assert.IsFalse(game.HasTreasure, "站在寶物正下方不能拿到");
        }

        [Test]
        public void ReturnKeyGoesBackToTheLastArea()
        {
            Walk(ToVillage);
            Walk(new[] { new Stop(6f, 20f) });
            game.Step(Frame, new FactoryInput { Return = true });
            Assert.Less(Vector3.Distance(game.Player.transform.position, FactoryWorld.Plaza), 0.6f);
        }
    }
}
