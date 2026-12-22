using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace PetProto.Tests
{
    /// <summary>工坊第三人稱試玩：預設關閉、操作方向、鏡頭距離固定、不自己轉、擋住的牆會收起來、關掉後完全還原。</summary>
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
        public void WorkshopModelsKeepVertexPaintAndFitTheExistingCrate()
        {
            var kit = Resources.Load<GameObject>("Cozy/Workshop");
            foreach (var name in new[] { "GlazeShelf", "DryRack", "CarryBox", "FireArch", "Vault", "SunCloth", "Turntable", "WaterJar" })
            {
                var part = kit.transform.Find(name);
                Assert.NotNull(part, name);
                var mesh = part.GetComponent<MeshFilter>().sharedMesh;
                Assert.IsTrue(mesh.isReadable, name);
                Assert.AreEqual(mesh.vertexCount, mesh.colors.Length, name);
            }
            var crate = PetRuins.Built.Crate.T.GetComponent<MeshRenderer>();
            Assert.Less((crate.localBounds.size - Vector3.one * PetRuins.CrateSize).magnitude, .001f);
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
        public void OnlyTheMouseTurnsTheView()
        {
            StandAt(new Vector3(-3.0f, .05f, .8f), 90f);
            Run(4f, new PetInput { Move = new Vector2(1f, 1f) });
            Assert.AreEqual(0f, Mathf.DeltaAngle(90f, View.Yaw), .01f, "斜走不能帶著鏡頭轉");
            Assert.AreEqual(PetThirdPersonCamera.StartPitch, View.Pitch, .01f);
            Run(Frame, new PetInput { Look = new Vector2(5f, 0f) });
            Assert.AreEqual(5f, Mathf.DeltaAngle(90f, View.Yaw), .01f);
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
        public void DistanceIsTheSame_InCornersAndAllTheWayRound()
        {
            foreach (var spot in new[] { Open, new Vector3(-6.0f, .05f, -3.6f), new Vector3(4.0f, .05f, -.3f), new Vector3(3.4f, .05f, -1.75f), new Vector3(-1.3f, .05f, 1f) })
            {
                Switch(false);
                StandAt(spot, 0f);
                Run(2.4f, new PetInput { Look = new Vector2(5f, 0f) }, () =>
                {
                    Assert.AreEqual(PetThirdPersonCamera.HallArm, View.Arm, .02f, $"{spot} 的牆或家具改到鏡頭距離");
                    Assert.Greater(game.Rig.Camera.transform.position.y, .3f, $"{spot} 鑽進地板");
                });
            }
        }

        [Test]
        public void WhateverStandsInFrontOfTheBall_IsPutAway_AndComesBack()
        {
            var walls = new[] { "RuinWalls", "WallsUpper" };
            int Hidden(string[] names)
            {
                int count = 0;
                foreach (var part in game.GetComponentsInChildren<MeshRenderer>())
                    if (part.name.EndsWith("Part") && System.Array.IndexOf(names, part.transform.parent.name) >= 0
                        && (!part.enabled || part.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly)) count++;
                return count;
            }
            StandAt(new Vector3(-1.5f, .05f, -4.4f), 0f);   // 背靠南牆：鏡頭在牆外
            Run(1f, PetInput.None);
            Assert.Greater(Hidden(walls), 0, "擋在中間的牆要收起來");
            game.Player.Teleport(new Vector3(-1.5f, .05f, -.6f), 0f);
            Run(1f, PetInput.None);
            Assert.AreEqual(0, Hidden(walls), "走開要放回去");
        }

        [Test]
        public void WalkingRoundTheRoom_NeverChangesDistanceOrTilt()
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
                float arm = View.Arm, pitch = View.Pitch;
                foreach (var goal in new[] { new Vector3(-.9f, 0f, .2f), new Vector3(-3.2f, 0f, -1.9f), new Vector3(-1.5f, 0f, -3.4f), new Vector3(2f, 0f, -3.6f), new Vector3(3.2f, 0f, -.2f), new Vector3(.6f, 0f, .4f) })
                    for (int i = 0; i < 200 && PetPhys.FlatDist(goal, game.Player.transform.position) > .3f; i++)
                    {
                        var to = goal - game.Player.transform.position;
                        float off = Mathf.DeltaAngle(View.Yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
                        float key = Mathf.Round(off / 45f) * 45f * Mathf.Deg2Rad;
                        Run(Frame, new PetInput { Move = new Vector2(Mathf.Sin(key), Mathf.Cos(key)), Look = new Vector2(Mathf.Clamp(off, -3f, 3f), 0f) });
                        Assert.AreEqual(arm, View.Arm, .001f, $"往 {goal} 時鏡頭伸縮，三球 {stacked}，在 {game.Player.transform.position}");
                        Assert.AreEqual(pitch, View.Pitch, .001f, $"往 {goal} 時鏡頭自己俯仰，三球 {stacked}");
                    }
            }
        }

        [Test]
        public void EachPlaceHasItsOwnDistance()
        {
            Assert.IsTrue(Switch(true));
            Run(2f, PetInput.None);
            Assert.AreEqual(PetThirdPersonCamera.KilnArm, View.Arm, .05f, "醒來在窯裡");
            game.Player.Teleport(Open, 90f);
            Run(4f, PetInput.None);
            Assert.AreEqual(PetThirdPersonCamera.HallArm, View.Arm, .05f);
            typeof(PetGame).GetMethod("EnterCellar", Hidden).Invoke(game, null);
            Run(4f, PetInput.None);
            Assert.AreEqual(PetThirdPersonCamera.CellarArm, View.Arm, .05f);
            game.Player.Teleport(PetRuins.GapPos + new Vector3(.55f, .05f, -.05f), 90f);
            Run(4f, PetInput.None);
            Assert.AreEqual(PetThirdPersonCamera.NookArm, View.Arm, .05f);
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
