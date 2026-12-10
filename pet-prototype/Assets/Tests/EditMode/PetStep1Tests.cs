using NUnit.Framework;
using UnityEngine;

namespace PetProto.Tests
{
    /// <summary>第 1 步：玩家移動、閃避、鏡頭、寵物跟隨。</summary>
    public sealed class PetStep1Tests
    {
        private const float Dt = 1f / 60f;
        private PetGame game;

        [SetUp]
        public void SetUp()
        {
            game = PetGame.Create(false, false);
            game.AutoFire = false;
            Run(PetInput.None, 10);
        }

        [TearDown]
        public void TearDown()
        {
            if (game != null) Object.DestroyImmediate(game.gameObject);
        }

        private void Run(PetInput input, int frames) { for (int i = 0; i < frames; i++) game.Step(Dt, input); }
        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        [Test]
        public void Player_WalksRelativeToCamera_AndStopsWithoutSliding()
        {
            var p0 = game.Player.transform.position;
            Run(new PetInput { Move = new Vector2(0f, 1f) }, 60);
            var d = game.Player.transform.position - p0;
            Assert.Greater(d.z, 4f, "按 W 一秒：往鏡頭前方走了好幾公尺（實際 " + d + "）");
            Assert.Less(Mathf.Abs(d.x), 0.3f);
            Assert.AreEqual(0f, game.Player.transform.position.y, 0.15f, "站在地上");
            // 固定鏡頭：滑鼠移動不會轉鏡頭，D 永遠是畫面右邊（+x）。
            Run(new PetInput { Look = new Vector2(90f, 0f) }, 1);
            Assert.AreEqual(0f, game.Rig.Yaw, 1e-3f, "鏡頭固定不轉");
            var p1 = game.Player.transform.position;
            Run(new PetInput { Move = new Vector2(1f, 0f) }, 40);
            Assert.Greater(game.Player.transform.position.x - p1.x, 2f, "D＝往畫面右邊走");
            // 放開：很快停下。
            Run(PetInput.None, 12);
            Assert.Less(Flat(game.Player.Velocity).magnitude, 0.5f, "放開按鍵 0.2 秒內幾乎停住");
        }

        [Test]
        public void Dodge_DashesAboutThreeMeters_IsInvulnerable_HasCooldown()
        {
            var p0 = game.Player.transform.position;
            game.Step(Dt, new PetInput { Move = new Vector2(1f, 0f), Dodge = true });
            Assert.IsTrue(game.Player.Dodging && game.Player.Invulnerable, "閃避中無敵");
            Run(new PetInput { Move = new Vector2(1f, 0f) }, 14);
            float dist = game.Player.transform.position.x - p0.x;
            Assert.That(dist, Is.InRange(2.4f, 4.2f), "往右閃了大約 3 m（實際 " + dist + "）");
            Assert.IsFalse(game.Player.Dodging);
            int n = game.Player.DodgeCount;
            game.Step(Dt, new PetInput { Dodge = true });
            Assert.AreEqual(n, game.Player.DodgeCount, "冷卻中不能連續閃");
            Run(PetInput.None, 40);
            game.Step(Dt, new PetInput { Dodge = true });
            Assert.AreEqual(n + 1, game.Player.DodgeCount, "冷卻完可以再閃");
        }

        [Test]
        public void Player_BlockedByWalls_AndCanWalkUpTheRamp()
        {
            game.Player.Teleport(new Vector3(0f, 0.05f, -9f), 180f);
            Run(new PetInput { Move = new Vector2(0f, -1f) }, 120);
            Assert.Greater(game.Player.transform.position.z, -PetRoom.Depth / 2f, "走不出南牆");
            game.Player.Teleport(new Vector3(5.5f, 0.05f, -8.5f), 90f);
            Run(new PetInput { Move = new Vector2(1f, 0f) }, 95);   // 停在高台中間（再走就從另一邊掉下去了）
            Assert.Greater(game.Player.transform.position.y, 0.6f, "走得上斜坡、到高台上（實際 " + game.Player.transform.position + "）");
        }

        [Test]
        public void Pet_FollowsBesidePlayer_CatchesUp_AndPopsBackWhenLost()
        {
            Run(new PetInput { Move = new Vector2(0f, 1f) }, 150);
            Run(PetInput.None, 90);
            float d = Vector3.Distance(Flat(game.Pet.transform.position), Flat(game.Player.transform.position));
            Assert.That(d, Is.InRange(0.6f, 3.2f), "走一段路（穿過矮牆的缺口）停下：寵物在身邊（實際 " + d + " m，寵物 " + game.Pet.transform.position + "、玩家 " + game.Player.transform.position + "）");
            Assert.AreEqual(0, game.Pet.Teleports - 1, "是自己跟上來的，不是噗一下出現（開場那一次不算）");
            Assert.Greater(game.Pet.transform.position.y, game.Player.transform.position.y + 0.4f, "飄在離地一點的高度");
            // 閃避兩次往前衝：寵物會追上。
            game.Step(Dt, new PetInput { Move = new Vector2(1f, 0f), Dodge = true });
            Run(new PetInput { Move = new Vector2(1f, 0f) }, 50);
            game.Step(Dt, new PetInput { Move = new Vector2(1f, 0f), Dodge = true });
            Run(new PetInput { Move = new Vector2(1f, 0f) }, 30);
            Run(PetInput.None, 90);
            d = Vector3.Distance(Flat(game.Pet.transform.position), Flat(game.Player.transform.position));
            Assert.Less(d, 3.2f, "衝刺後寵物追上來了（實際 " + d + " m）");
            // 跟丟（瞬間移到很遠）：噗一下出現在旁邊。
            int t = game.Pet.Teleports;
            game.Player.Teleport(new Vector3(-14f, 0.05f, 9f), 0f);
            Run(PetInput.None, 30);
            Assert.Greater(game.Pet.Teleports, t, "跟丟了會出現在玩家旁邊");
            d = Vector3.Distance(Flat(game.Pet.transform.position), Flat(game.Player.transform.position));
            Assert.Less(d, 3.2f);
        }

        [Test]
        public void Pet_GoesAroundTheLowWall_InsteadOfGettingStuck()
        {
            game.Player.Teleport(new Vector3(-9f, 0.05f, 5f), 0f);
            game.Pet.PopTo(new Vector3(-9f, PetCompanion.HoverHeight, -1f));
            int t = game.Pet.Teleports;
            Run(PetInput.None, 240);
            float d = Vector3.Distance(Flat(game.Pet.transform.position), Flat(game.Player.transform.position));
            Assert.Less(d, 3.5f, "牆的另一邊：繞過去或噗一下出現，總之回到身邊（實際 " + d + " m）");
            Assert.Greater(game.Pet.transform.position.z, 2.3f, "到了牆的這一邊");
        }

        [Test]
        public void Camera_SitsBehindAndAbove_AndZoomIsClamped()
        {
            var cam = game.Rig.Camera.transform;
            var toCam = cam.position - game.Player.transform.position;
            Assert.Greater(toCam.y, 4f, "鏡頭在上方（拉高）");
            Assert.Less(toCam.z, -4f, "在玩家後方");
            Run(new PetInput { Zoom = 100f }, 1);
            Assert.AreEqual(PetCameraRig.MinDistance, game.Rig.Distance, 1e-3f);
            Run(new PetInput { Zoom = -100f }, 1);
            Assert.AreEqual(PetCameraRig.MaxDistance, game.Rig.Distance, 1e-3f);
            Run(new PetInput { Look = new Vector2(0f, 200f) }, 1);
            Assert.AreEqual(PetCameraRig.DefaultPitch, game.Rig.Pitch, 1e-3f, "角度也固定");
        }
    }
}
