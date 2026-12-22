using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace PetProto.Tests
{
    /// <summary>工坊的正式鏡頭（放大 1.7 倍）和兩個一次性提示。</summary>
    public sealed class WorkshopHintTests
    {
        private const float Frame = 1f / 30f;
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        private PetGame game;

        [SetUp] public void Build() => game = PetGame.CreateRuins(false);
        [TearDown] public void Clean() => Object.DestroyImmediate(game.gameObject);

        private void Run(float seconds, System.Action each = null)
        {
            for (float t = 0f; t < seconds; t += Frame)
            {
                Physics.SyncTransforms();
                game.Step(Frame, PetInput.None);
                each?.Invoke();
            }
        }

        private void Set(string field, object value) => typeof(PetGame).GetField(field, Hidden).SetValue(game, value);
        private string State(string hint) => typeof(PetGame).GetProperty(hint, Hidden).GetValue(game).ToString();
        private void TakeEmber() => typeof(PetGame).GetProperty("EmberTaken").SetValue(game, true);
        private PetRuins.Refs Ruin => (PetRuins.Refs)typeof(PetGame).GetField("ruin", Hidden).GetValue(game);

        [Test]
        public void MagnifiedWorkshopCameraKeepsThePlayerInFrame()
        {
            var cam = game.Rig.Camera;
            cam.aspect = 16f / 9f;
            foreach (var spot in new[] { new Vector3(4f, .05f, .6f), new Vector3(-3.6f, .05f, -2.4f), new Vector3(3.4f, .05f, -2.6f), new Vector3(-3f, .05f, .6f) })
            {
                game.Player.Teleport(spot, 0f);
                Run(2f);
                var view = cam.WorldToViewportPoint(game.Player.transform.position + Vector3.up * .5f);
                Assert.That(view.x, Is.InRange(.1f, .9f), $"{spot}");
                Assert.That(view.y, Is.InRange(.1f, .9f), $"{spot}");
            }
            Assert.AreEqual(PetGame.WorkshopFov, cam.fieldOfView, .001f);
        }

        [Test]
        public void TunnelStillTakesOverTheCamera_AndGivesItBack()
        {
            game.Player.Teleport(new Vector3(7.5f, .05f, PetRuins.ExitPos.z), 90f);
            Run(2.5f);
            Assert.AreEqual(32f, game.Rig.Camera.fieldOfView, .01f);
            game.Player.Teleport(new Vector3(2f, .05f, -.6f), 90f);
            Run(2.5f);
            Assert.AreEqual(PetGame.WorkshopFov, game.Rig.Camera.fieldOfView, .01f);
        }

        [Test]
        public void MidBallRocksOnce_AfterTheEmber()
        {
            game.Player.Teleport(new Vector3(2f, .05f, -.6f), 180f);
            Run(3f);
            Assert.AreEqual("Waiting", State("MidHint"));
            TakeEmber();
            Set("darkTarget", 9f);
            float tilt = 0f;
            var ball = game.Trio.BallTransform(1);
            Run(4f, () => { if (State("MidHint") == "Playing") tilt = Mathf.Max(tilt, Vector3.Angle(ball.up, Vector3.up)); });
            Assert.Greater(tilt, 18f, "看得出在晃");
            Assert.AreEqual("Done", State("MidHint"));
            Run(4f, () => Assert.AreEqual("Done", State("MidHint")));
        }

        [Test]
        public void MidBallHint_IsSkipped_WhenTheCrateIsAlreadyThere()
        {
            Set("darkTarget", 9f);
            TakeEmber();
            game.Player.Teleport(new Vector3(2f, .05f, -.6f), 180f);
            var crate = Ruin.Crate.T;
            crate.position = new Vector3(PetRuins.CrateSpot.x, crate.position.y, PetRuins.CrateSpot.z);
            Run(.1f);
            Assert.AreEqual("Done", State("MidHint"));
        }

        [Test]
        public void HatchRattlesOnce_WhenItCanBeSeen()
        {
            var hatch = Ruin.Hatch;
            var rest = hatch.rotation;
            Run(3f);
            Set("whimperT", .05f);   // 開場的光照不到活板門：聽到聲音，但先不播
            Run(1f);
            Assert.AreEqual("Waiting", State("HatchHint"));
            game.Player.Teleport(new Vector3(1.6f, .05f, -.9f), 180f);
            Set("darkTarget", 6f);
            Run(2f);
            Assert.AreEqual("Waiting", State("HatchHint"), "要跟著聲音一起動");
            Set("whimperT", .05f);
            float lift = 0f;
            Run(2f, () => lift = Mathf.Max(lift, Quaternion.Angle(rest, hatch.rotation)));
            Assert.That(lift, Is.InRange(2f, 5f));
            Assert.AreEqual("Done", State("HatchHint"));
            Set("whimperT", .05f);
            Run(1.5f, () => Assert.Less(Quaternion.Angle(rest, hatch.rotation), .01f, "只震一次，停回原位"));
        }

        [Test]
        public void OpeningTheHatch_TakesOverFromTheRattle()
        {
            game.Player.Teleport(new Vector3(1.6f, .05f, -.9f), 180f);
            Set("darkTarget", 6f);
            Run(3f);
            Set("whimperT", .05f);
            Run(.4f);
            Assert.AreEqual("Playing", State("HatchHint"));
            typeof(PetGame).GetMethod("OpenHatch", Hidden).Invoke(game, null);
            Run(1.2f);
            Assert.AreEqual("Done", State("HatchHint"));
            Assert.Greater(Quaternion.Angle(Quaternion.identity, Ruin.Hatch.rotation), 100f, "門有完整打開");
        }
    }
}
