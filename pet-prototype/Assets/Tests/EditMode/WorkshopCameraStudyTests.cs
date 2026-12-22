using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace PetProto.Tests
{
    /// <summary>工坊鏡頭試玩副本：放大的算法、特殊鏡頭優先、兩個一次性提示。</summary>
    public sealed class WorkshopCameraStudyTests
    {
        private const float Frame = 1f / 30f;
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        private PetGame game;
        private WorkshopCameraStudy study;

        [SetUp]
        public void Build()
        {
            game = PetGame.CreateRuins(false);
            study = new GameObject("Study").AddComponent<WorkshopCameraStudy>();
            typeof(WorkshopCameraStudy).GetProperty("Active").SetValue(null, study);   // EditMode 不會自動呼叫 OnEnable
        }

        [TearDown]
        public void Clean()
        {
            typeof(WorkshopCameraStudy).GetProperty("Active").SetValue(null, null);
            Object.DestroyImmediate(study.gameObject);
            Object.DestroyImmediate(game.gameObject);
        }

        private void Run(float seconds, System.Action each = null)
        {
            for (float t = 0f; t < seconds; t += Frame)
            {
                Physics.SyncTransforms();
                game.Step(Frame, PetInput.None);
                study.Apply(game, Frame);
                each?.Invoke();
            }
        }

        private void Set(string field, object value) => typeof(PetGame).GetField(field, Hidden).SetValue(game, value);
        private string State(string hint) => typeof(PetGame).GetProperty(hint, Hidden).GetValue(game).ToString();
        private void TakeEmber() => typeof(PetGame).GetProperty("EmberTaken").SetValue(game, true);

        [Test]
        public void Magnify_KeepsPlayerInPlace_AndRestoresTheGameCamera()
        {
            foreach (var spot in new[] { new Vector3(4f, .05f, .6f), new Vector3(-3f, .05f, -2f), new Vector3(2.4f, .05f, -1.8f) })
            {
                game.Player.Teleport(spot, 0f);
                study.Select(0);
                Run(3f);
                var cam = game.Rig.Camera;
                var original = cam.WorldToViewportPoint(game.Player.transform.position + Vector3.up * .5f);
                var rotation = cam.transform.rotation;
                float height = WorkshopCameraStudy.StackScreenHeight(game.Trio, cam);
                Assert.AreEqual(15f, cam.fieldOfView, .001f, "A 就是原版");
                for (int mode = 1; mode < WorkshopCameraStudy.Zooms.Length; mode++)
                {
                    study.Select(mode);
                    Run(3f);
                    var seen = cam.WorldToViewportPoint(game.Player.transform.position + Vector3.up * .5f);
                    Assert.AreEqual(original.x, seen.x, .01f);
                    Assert.AreEqual(original.y, seen.y, .01f);
                    Assert.Less(Quaternion.Angle(rotation, cam.transform.rotation), .01f, "不轉鏡頭");
                    float ratio = WorkshopCameraStudy.StackScreenHeight(game.Trio, cam) / height;
                    Assert.AreEqual(WorkshopCameraStudy.Zooms[mode], ratio, .06f);
                }
                study.BeginStep(game);
                Assert.AreEqual(15f, cam.fieldOfView, .001f, "遊戲讀到的還是原本的視角");
            }
        }

        [Test]
        public void ApplyTwiceWithoutAStep_DoesNotCreepCloser()
        {
            study.Select(2);
            Run(3f);
            var position = game.Rig.Camera.transform.position;
            float fov = game.Rig.Camera.fieldOfView;
            for (int i = 0; i < 5; i++) study.Apply(game, 0f);
            Assert.AreEqual(position, game.Rig.Camera.transform.position);
            Assert.AreEqual(fov, game.Rig.Camera.fieldOfView);
        }

        [Test]
        public void SpecialCameras_StayOriginal()
        {
            study.Select(2);
            Run(1f);
            Assert.Greater(study.AppliedZoom, 1.6f);
            game.Player.Teleport(new Vector3(7.5f, .05f, PetRuins.ExitPos.z), 90f);   // 出口後的側視隧道
            Run(2.5f);
            Assert.AreEqual(1f, study.AppliedZoom, .001f);
            Assert.AreEqual(32f, game.Rig.Camera.fieldOfView, .01f);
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
            var ruin = (PetRuins.Refs)typeof(PetGame).GetField("ruin", Hidden).GetValue(game);
            ruin.Crate.T.position = new Vector3(PetRuins.CrateSpot.x, ruin.Crate.T.position.y, PetRuins.CrateSpot.z);
            Run(.1f);
            Assert.AreEqual("Done", State("MidHint"));
        }

        [Test]
        public void HatchRattlesOnce_WhenItCanBeSeen()
        {
            var ruin = (PetRuins.Refs)typeof(PetGame).GetField("ruin", Hidden).GetValue(game);
            var rest = ruin.Hatch.rotation;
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
            Run(2f, () => lift = Mathf.Max(lift, Quaternion.Angle(rest, ruin.Hatch.rotation)));
            Assert.That(lift, Is.InRange(2f, 5f));
            Assert.AreEqual("Done", State("HatchHint"));
            Assert.Less(Quaternion.Angle(rest, ruin.Hatch.rotation), .01f, "停回原位");
            Set("whimperT", .05f);
            Run(1.5f, () => Assert.Less(Quaternion.Angle(rest, ruin.Hatch.rotation), .01f));
        }

        [Test]
        public void OpeningTheHatch_TakesOverFromTheRattle()
        {
            var ruin = (PetRuins.Refs)typeof(PetGame).GetField("ruin", Hidden).GetValue(game);
            game.Player.Teleport(new Vector3(1.6f, .05f, -.9f), 180f);
            Set("darkTarget", 6f);
            Run(3f);
            Set("whimperT", .05f);
            Run(.4f);
            Assert.AreEqual("Playing", State("HatchHint"));
            typeof(PetGame).GetMethod("OpenHatch", Hidden).Invoke(game, null);
            Run(1.2f);
            Assert.AreEqual("Done", State("HatchHint"));
            Assert.Greater(Quaternion.Angle(Quaternion.identity, ruin.Hatch.rotation), 100f, "門有完整打開");
        }

        [Test]
        public void StudyScene_IsTheOnlyOneWithTheComponent()
        {
            string guid = System.IO.File.ReadAllText("Assets/Scripts/WorkshopCameraStudy.cs.meta").Split('\n')[1].Substring(6).Trim();
            StringAssert.Contains(guid, System.IO.File.ReadAllText("Assets/Scenes/WorkshopCameraStudy.unity"));
            StringAssert.DoesNotContain(guid, System.IO.File.ReadAllText(PetProtoInfo.MainScene));
        }
    }
}
