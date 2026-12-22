using NUnit.Framework;
using UnityEngine;

namespace PetProto.Tests
{
    /// <summary>正式場景真正用的組合：最新西部（V4.2＋V4.3＋V4.4）加放大後的鏡頭。</summary>
    public sealed class FormalMapTests
    {
        private PetGame game;
        private static void Painted(PetGame _) { }

        [SetUp]
        public void Build()
        {
            PetGame.VistaPreview = true;
            PetRedEarth.UseLatestWest(true);
            PetGame.LandscapeReady += Painted;
            game = PetGame.CreateRedEarth(false);
        }

        [TearDown]
        public void Clean()
        {
            PetGame.LandscapeReady -= Painted;
            Object.DestroyImmediate(game.gameObject);
            PetRedEarth.UseLatestWest(false);
            PetGame.VistaPreview = false;
        }

        private void Settle(Vector3 at, int frames = 40)
        {
            game.Player.Teleport(PetRedEarth.OnGround(at, .06f), 45f);
            Physics.SyncTransforms();
            for (int i = 0; i < frames; i++) game.Step(.033f, PetInput.None);
        }

        [Test]
        public void MuralValleyKeepsTheSameCamera()
        {
            var cam = game.Rig.Camera;
            var spine = PetRedEarth.V42CanyonSpine;
            Settle(new Vector3(spine[0].x, 0f, spine[0].y));
            var rotation = cam.transform.rotation;
            float Range() => Vector3.Distance(cam.transform.position, game.Player.transform.position);
            float range = Range();
            foreach (var spot in new[] { spine[spine.Length - 1], PetRedEarth.V42ZoneC, spine[spine.Length - 1], spine[0] })
            {
                Settle(new Vector3(spot.x, 0f, spot.y), 1);
                for (int i = 0; i < 90; i++)
                {
                    game.Step(.033f, PetInput.None);
                    Assert.Less(Quaternion.Angle(rotation, cam.transform.rotation), .01f, $"{spot} 鏡頭轉了");
                    Assert.AreEqual(PetGame.HighlandFov, cam.fieldOfView, .001f, $"{spot} 視角變了");
                }
                Assert.AreEqual(range, Range(), 4f, $"{spot} 鏡頭推近或拉遠了");   // 靠地圖邊緣時畫面會往內讓一點
            }
        }

        [Test]
        public void GatherLogsBuildAndBoardOnTheLatestMap()
        {
            var river = game.transform.Find("Map").Find("逆流河灰盒");
            var raft = river.Find("Raft");
            void Interact(Vector3 at)
            {
                Settle(at, 12);
                game.Step(.033f, new PetInput { Grab = true });
            }
            for (int i = 0; i < 3; i++)
            {
                var wood = river.Find("Driftwood" + i);
                Interact(wood.position);
                Assert.IsFalse(wood.gameObject.activeSelf, "log " + i);
            }
            Interact(PetRiver.W(PetRiver.Launch, 2.31f, -5.55f));
            Assert.IsTrue(raft.gameObject.activeSelf);
            game.Step(.033f, PetInput.None);
            game.Step(.033f, new PetInput { Grab = true });
            Assert.IsTrue(game.RiverBusy);
        }
    }
}