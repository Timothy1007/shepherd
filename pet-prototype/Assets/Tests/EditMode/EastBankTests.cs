using NUnit.Framework;
using UnityEngine;

namespace PetProto.Tests
{
    public sealed class EastBankTests
    {
        [Test]
        public void WiderRimStopsBeforeVillageAndProtectsPlayableShelf()
        {
            Assert.AreEqual(PetRedEarth.EastEdge, PetRiver.EastRim(PetRedEarth.VillageC.z - PetRedEarth.VillageR));
            Assert.Greater(PetRiver.EastRim(-7), PetRedEarth.EastEdge + 3);
            var map = new GameObject("TestBank");
            try
            {
                PetRiver.GuardEastRim(map.transform, 12);
                Physics.SyncTransforms();
                for (float z = -19; z <= 3; z += .25f)
                {
                    float x = PetRiver.EastRim(z);
                    Assert.Greater(PetRedEarth.Height(x - .4f, z), -.5f);
                    Assert.Less(PetRedEarth.Height(x + 2.4f, z), -8);
                    Assert.IsTrue(Physics.Raycast(new Vector3(x - .4f, .5f, z), Vector3.right, .6f));
                }
            }
            finally { Object.DestroyImmediate(map); }
        }

        [Test]
        public void GatherThreeLogsBuildAndBoardAtOriginalSlip()
        {
            void Preview(PetGame _) { }
            PetGame.LandscapeReady += Preview;
            var vista = PetGame.VistaPreview;
            PetGame.VistaPreview = false;
            PetGame game = null;
            try
            {
                game = PetGame.CreateRedEarth(false);
                var map = game.transform.Find("Map");
                var animal = map.GetComponentInChildren<SpringBearer>();
                Assert.Greater(animal.transform.position.x, 23);
                var river = map.Find("逆流河灰盒");
                var raft = river.Find("Raft");
                Assert.IsFalse(raft.gameObject.activeSelf);
                void Interact(Vector3 p)
                {
                    game.Player.Teleport(p + Vector3.up * .06f, 45);
                    Physics.SyncTransforms();
                    for (int frame = 0; frame < 12; frame++) game.Step(.033f, PetInput.None);
                    game.Step(.033f, new PetInput { Grab = true });
                }
                for (int i = 0; i < 3; i++)
                {
                    var wood = river.Find("Driftwood"+i);
                    Assert.IsNotNull(wood.GetComponentInChildren<MeshRenderer>());
                    Assert.IsFalse(PetRiver.InTrench(wood.position));
                    Interact(PetRedEarth.OnGround(wood.position));
                    Assert.IsFalse(wood.gameObject.activeSelf, "log "+i);
                }
                Interact(PetRiver.W(PetRiver.Launch, 2.31f, -5.55f));
                Assert.IsTrue(raft.gameObject.activeSelf);
                game.Step(.033f, PetInput.None);
                game.Step(.033f, new PetInput { Grab = true });
                Assert.IsTrue(game.RiverBusy);
            }
            finally
            {
                PetGame.LandscapeReady -= Preview;
                PetGame.VistaPreview = vista;
                if (game) Object.DestroyImmediate(game.gameObject);
            }
        }
    }
}
