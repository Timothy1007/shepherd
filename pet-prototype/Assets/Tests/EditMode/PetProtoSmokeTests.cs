using NUnit.Framework;
using UnityEngine.Rendering;

namespace PetProto.Tests
{
    public sealed class PetProtoSmokeTests
    {
        [Test]
        public void ReverseRiver_FordMainAndBasinShareTheSameWaterline()
        {
            foreach (float along in new[] { PetRiver.Ford, 12f, PetRiver.Dock })
            {
                float width = PetRiver.Width(along);
                var water = PetRiver.W(along, PetRiver.Water, 0);
                Assert.Less(PetRedEarth.Height(water.x, water.z), water.y);
                foreach (int sign in new[] { -1, 1 })
                {
                    var bank = PetRiver.W(along, PetRiver.BankHeight, sign * (width + 1));
                    Assert.AreEqual(bank.y, PetRedEarth.Height(bank.x, bank.z), .02f);
                    Assert.IsFalse(PetRiver.InTrench(bank));
                }
            }
            Assert.Less(PetRiver.Width(PetRiver.Ford), PetRiver.Width(12f));
            Assert.GreaterOrEqual(PetRiver.Width(12f), 2 * 2.85f);
            Assert.Greater(PetRiver.Width(PetRiver.Dock), PetRiver.Width(12f));
        }

        [Test]
        public void Workshop_TwoSplitsThenSelectEachBall()
        {
            var game = PetGame.CreateRuins(false);
            try
            {
                var trio = game.Trio;
                game.Player.Teleport(new UnityEngine.Vector3(4f, .05f, .6f), 90f);
                foreach (var group in trio.Groups.ToArray())
                    if (group.Lost) trio.Merge(group);

                void Settle()
                {
                    UnityEngine.Physics.SyncTransforms();
                    for (int i = 0; i < 40; i++) game.Step(.033f, PetInput.None);
                }

                Settle();
                for (int count = 2; count <= 3; count++)
                {
                    game.Step(.033f, new PetInput { Split = true });
                    Settle();
                    Assert.AreEqual(count, trio.Groups.Count);
                }
                for (int key = 1; key <= 3; key++)
                {
                    game.Step(.033f, new PetInput { SelectBall = key });
                    Settle();
                    CollectionAssert.AreEqual(new[] { key - 1 }, trio.Active.M);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(game.gameObject); }
        }

        [Test]
        public void Project_UsesUrp_AndHasMainScene()
        {
            Assert.IsNotNull(GraphicsSettings.currentRenderPipeline, "使用 URP");
            Assert.IsTrue(System.IO.File.Exists(PetProtoInfo.MainScene), "主場景存在");
        }
    }
}
