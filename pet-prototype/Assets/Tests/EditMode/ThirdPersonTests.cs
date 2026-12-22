using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace PetProto.Tests
{
    /// <summary>工坊第三人稱試玩：預設關閉、操作方向、鏡頭不追轉、不穿牆、關掉後完全還原。</summary>
    public sealed class ThirdPersonTests
    {
        private const float Frame = 1f / 30f;
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        private static readonly Vector3 Open = new Vector3(1.2f, .05f, -.3f);
        private PetGame game;

        [SetUp] public void Build() => game = PetGame.CreateRuins(false);
        [TearDown] public void Clean() => Object.DestroyImmediate(game.gameObject);

        private bool Switch(bool on) => (bool)typeof(PetGame).GetMethod("SetThirdPerson", Hidden).Invoke(game, new object[] { on });
        private PetThirdPersonCamera View => (PetThirdPersonCamera)typeof(PetGame).GetProperty("ThirdPersonView", Hidden).GetValue(game);

        private void Run(float seconds, PetInput input, System.Action each = null)
        {
            for (float t = 0f; t < seconds; t += Frame)
            {
                Physics.SyncTransforms();
                game.Step(Frame, input);
                each?.Invoke();
            }
        }

        private void StandAt(Vector3 spot, float yaw)
        {
            game.Player.Teleport(spot, yaw);
            Switch(true);
            Run(.5f, PetInput.None);
        }

        [Test]
        public void OffByDefault_AndSwitchingOffRestoresTheOriginalCamera()
        {
            Assert.IsFalse(game.ThirdPerson);
            game.Player.Teleport(Open, 90f);
            Run(3f, PetInput.None);
            var cam = game.Rig.Camera;
            var position = cam.transform.position; var rotation = cam.transform.rotation;
            float fov = cam.fieldOfView, near = cam.nearClipPlane, far = cam.farClipPlane, distance = game.Rig.Distance;
            Assert.IsTrue(Switch(true));
            Run(1f, new PetInput { Look = new Vector2(3f, 1f), Zoom = .4f });
            Assert.AreEqual(PetThirdPersonCamera.Fov, cam.fieldOfView, .001f);
            Assert.IsTrue(Switch(false));
            Run(Frame, PetInput.None);
            Assert.AreEqual(fov, cam.fieldOfView, .001f);
            Assert.AreEqual(near, cam.nearClipPlane, .001f);
            Assert.AreEqual(far, cam.farClipPlane, .001f);
            Assert.AreEqual(distance, game.Rig.Distance, .001f, "試玩時的滾輪不能改到原鏡頭");
            Assert.Less(Vector3.Distance(position, cam.transform.position), .05f);
            Assert.Less(Quaternion.Angle(rotation, cam.transform.rotation), .1f);
        }

        [Test]
        public void ForwardStrafeAndBackpedalFollowTheView_WithoutTurningIt()
        {
            foreach (var key in new[] { Vector2.up, Vector2.left, Vector2.right, Vector2.down })
            {
                Switch(false);
                StandAt(Open, 250f);
                float yaw = View.Yaw;
                var from = game.Player.transform.position;
                Run(.5f, new PetInput { Move = key });
                var moved = PetPhys.Flat(game.Player.transform.position - from).normalized;
                var want = Quaternion.Euler(0f, yaw, 0f) * new Vector3(key.x, 0f, key.y);
                Assert.Greater(Vector3.Dot(moved, want), .97f, $"{key}");
                Run(1.5f, new PetInput { Move = key });
                Assert.AreEqual(0f, Mathf.DeltaAngle(yaw, View.Yaw), .01f, $"{key} 不能帶著鏡頭轉");
            }
        }

        [Test]
        public void DiagonalWalkEasesTheViewBehind_WithoutBendingThePath()
        {
            StandAt(new Vector3(-3.0f, .05f, .8f), 90f);
            float yaw = View.Yaw, fastest = 0f, last = yaw;
            var keys = new PetInput { Move = new Vector2(1f, 1f) };
            float Heading() => game.MoveRotation.eulerAngles.y;
            Run(.15f, keys);
            Assert.AreEqual(0f, Mathf.DeltaAngle(yaw, View.Yaw), .01f, "短按不轉");
            float heading = Heading();
            Run(4f, keys, () => { fastest = Mathf.Max(fastest, Mathf.Abs(Mathf.DeltaAngle(last, View.Yaw)) / Frame); last = View.Yaw; });
            Assert.AreEqual(0f, Mathf.DeltaAngle(heading, Heading()), .01f, "鏡頭轉的時候行進方向不變");
            Assert.AreEqual(45f, Mathf.DeltaAngle(yaw, View.Yaw), 2f);
            Assert.LessOrEqual(fastest, 61f);
        }

        [Test]
        public void FramingKeepsFeetLowAndTheStackReadable()
        {
            StandAt(new Vector3(2f, .05f, -.9f), 90f);
            var cam = game.Rig.Camera;
            var foot = game.Player.transform.position;
            float low = cam.WorldToViewportPoint(foot).y, high = cam.WorldToViewportPoint(foot + Vector3.up * game.Trio.Height).y;
            Assert.That(1f - low, Is.InRange(.62f, .78f), "腳底的位置");
            Assert.That(high - low, Is.InRange(.09f, .25f), "單球的大小");
        }

        [Test]
        public void ArmStaysInsideTheRoom_AllTheWayRound()
        {
            foreach (var spot in new[] { PetRuins.StartPos, Open, new Vector3(-6.0f, .05f, -3.6f), new Vector3(4.0f, .05f, -.3f), new Vector3(3.4f, .05f, -1.75f), new Vector3(-1.3f, .05f, 1f) })
            {
                Switch(false);
                StandAt(spot, 0f);
                for (float pitch = -30f; pitch <= 30f; pitch += 30f)
                {
                    Run(Frame, new PetInput { Look = new Vector2(0f, pitch) });
                    Run(2.4f, new PetInput { Look = new Vector2(5f, 0f) }, () =>
                    {
                        var eye = game.Rig.Camera.transform.position;
                        Assert.Less(eye.y, 2.7f, $"{spot} 穿出屋頂");
                        Assert.Greater(eye.y, 0f, $"{spot} 鑽進地板");
                        foreach (var hit in Physics.OverlapSphere(eye, .04f, ~(1 << PetTrio.SelfLayer), QueryTriggerInteraction.Ignore))
                            Assert.IsTrue(hit.transform.IsChildOf(game.Player.transform) || hit.name == "WallCol" || hit.name == "PillarCol" || hit.name.StartsWith("Kiln") || hit.name.StartsWith("BaseEdge"),
                                $"{spot} 鏡頭在 {hit.name} 裡");
                    });
                }
            }
        }

        [Test]
        public void BackedIntoACorner_TheViewRisesInsteadOfEnteringTheBall()
        {
            foreach (var spot in new[] { PetRuins.StartPos, new Vector3(-6.0f, .05f, -3.6f), new Vector3(4.0f, .05f, -.3f) })
                for (float yaw = 0f; yaw < 360f; yaw += 45f)
                {
                    Switch(false);
                    StandAt(spot, yaw);
                    Run(1.5f, PetInput.None);
                    var ball = game.Player.transform.position + Vector3.up * .14f;
                    Assert.Greater(Vector3.Distance(game.Rig.Camera.transform.position, ball), .35f, $"{spot} 朝 {yaw}");
                }
        }

        [Test]
        public void WalkingRoundTheRoom_NeverJerksTheCamera()
        {
            foreach (bool stacked in new[] { false, true })
            {
                if (stacked)
                {
                    foreach (var other in new System.Collections.Generic.List<PetTrio.Group>(game.Trio.Groups))
                        if (other != game.Trio.Active) { game.Trio.Found(other); game.Trio.Merge(other); }
                    Run(1.5f, PetInput.None);
                }
                Switch(false);
                StandAt(new Vector3(2f, .05f, -.3f), 270f);
                Run(1.5f, PetInput.None);
                float arm = View.Arm, pitch = game.Rig.Camera.transform.eulerAngles.x;
                foreach (var goal in new[] { new Vector3(-.9f, 0f, .2f), new Vector3(-3.2f, 0f, -1.9f), new Vector3(-1.5f, 0f, -3.4f), new Vector3(2f, 0f, -3.6f), new Vector3(3.2f, 0f, -.2f), new Vector3(.6f, 0f, .4f) })
                    for (int i = 0; i < 200 && PetPhys.FlatDist(goal, game.Player.transform.position) > .3f; i++)
                    {
                        var to = goal - game.Player.transform.position;
                        float off = Mathf.DeltaAngle(View.Yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
                        float key = Mathf.Round(off / 45f) * 45f * Mathf.Deg2Rad;
                        Run(Frame, new PetInput { Move = new Vector2(Mathf.Sin(key), Mathf.Cos(key)), Look = new Vector2(Mathf.Clamp(off, -3f, 3f), 0f) });
                        float tilt = game.Rig.Camera.transform.eulerAngles.x;
                        Assert.Less(Mathf.Abs(View.Arm - arm) / Frame, 6f, $"往 {goal} 時鏡頭突然伸縮，三球 {stacked}，在 {game.Player.transform.position}");
                        Assert.Less(Mathf.Abs(Mathf.DeltaAngle(tilt, pitch)) / Frame, 45f, $"往 {goal} 時鏡頭突然俯仰，三球 {stacked}");
                        arm = View.Arm; pitch = tilt;
                    }
            }
        }

        [Test]
        public void ThroughTheCellarHole_TheWallNeverStandsBetweenViewAndBall()
        {
            typeof(PetGame).GetMethod("EnterCellar", Hidden).Invoke(game, null);
            StandAt(PetRuins.GapPos + new Vector3(.55f, .05f, -.05f), 90f);
            Run(2f, PetInput.None);
            Assert.Greater(game.Rig.Camera.transform.position.x, PetRuins.GapPos.x + .16f, "鏡頭要跟到牆的這一側");
        }

        [Test]
        public void TunnelTakesTheCameraBack()
        {
            StandAt(new Vector3(2.4f, .05f, PetRuins.ExitPos.z), 90f);
            game.Player.Teleport(new Vector3(7.5f, .05f, PetRuins.ExitPos.z), 90f);
            Run(2.5f, PetInput.None);
            Assert.AreEqual(32f, game.Rig.Camera.fieldOfView, .01f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, game.MoveRotation.eulerAngles.y), .5f, "隧道用原本的左右走法");
            Assert.IsFalse(Switch(false) && Switch(true), "隧道裡不能打開");
        }
    }
}