using NUnit.Framework;
using UnityEngine;

namespace PetProto.Tests
{
    /// <summary>左鍵點擊移動：點地面走過去、點怪走過去砍、點石頭撿、點箱子開；WASD 取消。</summary>
    public sealed class PetClickMoveTests
    {
        private const float Dt = 1f / 60f;
        private PetGame game;

        [SetUp]
        public void SetUp()
        {
            game = PetGame.Create(false, false);
            game.AutoFire = false;
            Run(PetInput.None, 5);
        }

        [TearDown]
        public void TearDown() { if (game != null) Object.DestroyImmediate(game.gameObject); }

        private void Run(PetInput input, int frames) { for (int i = 0; i < frames; i++) game.Step(Dt, input); }

        private bool RunUntil(System.Func<bool> cond, int maxFrames)
        {
            for (int i = 0; i < maxFrames; i++) { if (cond()) return true; game.Step(Dt, PetInput.None); }
            return cond();
        }

        [Test]
        public void ClickGround_WalksThereAndStops_KeysCancel()
        {
            var dest = game.Player.transform.position + new Vector3(4f, 0f, 2f);
            game.Step(Dt, PetInput.AimAt(dest, true));
            Assert.AreEqual(ClickOrder.Move, game.Order);
            Assert.IsTrue(RunUntil(() => game.Order == ClickOrder.None, 120), "走到就停");
            Assert.Less(PetPhys.FlatDist(game.Player.transform.position, dest), 0.5f);
            game.Step(Dt, PetInput.AimAt(dest + new Vector3(-6f, 0f, 0f), true));
            game.Step(Dt, new PetInput { Move = new Vector2(0f, 1f) });
            Assert.AreEqual(ClickOrder.None, game.Order, "按 WASD 取消");
        }

        [Test]
        public void HoldLeftButton_DestinationFollowsMouse()
        {
            var p0 = game.Player.transform.position;
            game.Step(Dt, PetInput.AimAt(p0 + new Vector3(2f, 0f, 0f), true));
            var held = new PetInput { HasAim = true, Aim = p0 + new Vector3(-5f, 0f, 0f), PrimaryHeld = true };
            Run(held, 40);
            Assert.Less(game.Player.transform.position.x, p0.x - 1.5f, "按住：跟著滑鼠走");
        }

        [Test]
        public void ClickEnemy_LanternFocusesIt_WalksOnlyIntoRange()
        {
            var e = game.SpawnEnemy(EnemyKind.Charger, game.Player.transform.position + new Vector3(0f, 0f, 12f), true);
            e.Stun(10f);   // 站著不動
            game.Step(Dt, PetInput.AimAt(e.transform.position + new Vector3(0.5f, 0f, 0f), true));
            Assert.AreSame(e, game.Focus, "點怪＝提燈優先打牠");
            Assert.AreEqual(ClickOrder.Attack, game.Order, "射程外：走近");
            Assert.IsTrue(RunUntil(() => game.Order == ClickOrder.None, 150), "走到射程內就停");
            Assert.GreaterOrEqual(game.Shots, 1, "進射程就放光球（自動攻擊關掉也會打指定的怪）");
            Assert.Greater(PetPhys.FlatDist(game.Player.transform.position, e.transform.position), 5f, "不會走到牠臉上");
            Assert.IsTrue(RunUntil(() => e.Health.Current < PetEnemy.ChargerHp, 60), "光球打中");
            // 射程內點別的怪：不走路，直接換目標。
            var e2 = game.SpawnEnemy(EnemyKind.Charger, game.Player.transform.position + new Vector3(3f, 0f, 2f), true);
            e2.Stun(10f);
            game.Step(Dt, PetInput.AimAt(e2.transform.position, true));
            Assert.AreSame(e2, game.Focus);
            Assert.AreEqual(ClickOrder.None, game.Order);
        }

        [Test]
        public void ClickRock_WalksAndPicksUp_ThenThrowNearOrWalkFar()
        {
            var rock = game.SpawnProp(PropKind.Rock, game.Player.transform.position + new Vector3(-3f, 0f, 1f));
            game.Step(Dt, PetInput.AimAt(rock.transform.position, true));
            Assert.AreEqual(ClickOrder.Pick, game.Order);
            Assert.IsTrue(RunUntil(() => game.Player.Carrying == rock, 120), "走過去撿起來");
            var far = game.Player.transform.position + new Vector3(0f, 0f, 14f);
            game.Step(Dt, PetInput.AimAt(far, true));
            Assert.AreSame(rock, game.Player.Carrying, "太遠：不丟");
            Assert.AreEqual(ClickOrder.Move, game.Order, "太遠：走過去");
            game.Step(Dt, PetInput.AimAt(game.Player.transform.position + new Vector3(3f, 0f, 0f), true));
            Assert.AreEqual(PropState.Flying, rock.State, "近：丟出去");
        }

        [Test]
        public void ClickCrate_WalksAndOpens()
        {
            var crate = System.Array.Find(game.World.Crates, c => c.Big);
            game.Player.Teleport(crate.Pos + new Vector3(0f, 0.05f, -1.9f), 0f);
            game.Step(Dt, PetInput.AimAt(crate.Pos, true));
            Assert.AreEqual(ClickOrder.Crate, game.Order);
            Assert.IsTrue(RunUntil(() => crate.Opened, 200), "走過去自動開箱");
        }
    }
}
