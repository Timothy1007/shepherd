using NUnit.Framework;
using UnityEngine.Rendering;

namespace PetProto.Tests
{
    public sealed class PetProtoSmokeTests
    {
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
