using NUnit.Framework;
using UnityEngine;

namespace PetProto.Tests
{
    /// <summary>第 2～3 步：怪物、破綻、寵物攻擊、倒下救起、石頭、桶子、壓力板＋柵門、物資箱、三波怪。</summary>
    public sealed class PetStep2Tests
    {
        private const float Dt = 1f / 60f;
        private PetGame game;

        [TearDown]
        public void TearDown()
        {
            if (game != null) Object.DestroyImmediate(game.gameObject);
        }

        private void NewGame(bool waves = false)
        {
            game = PetGame.Create(false, waves);
            game.AutoFire = false;   // 提燈自動攻擊另外測，不要影響其他數值
            Run(PetInput.None, 5);
        }

        private void Run(PetInput input, int frames) { for (int i = 0; i < frames; i++) game.Step(Dt, input); }

        private bool RunUntil(System.Func<bool> cond, int maxFrames, PetInput input = default)
        {
            for (int i = 0; i < maxFrames; i++) { if (cond()) return true; game.Step(Dt, input); }
            return cond();
        }

        [Test]
        public void Charger_HitsPlayerWhoStandsStill()
        {
            NewGame();
            var e = game.SpawnEnemy(EnemyKind.Charger, new Vector3(0f, 0.05f, 1f), true);
            Assert.IsTrue(RunUntil(() => e.State == EnemyState.Windup, 30), "靠近就開始蓄力（頭上「！」）");
            Run(PetInput.None, 90);
            Assert.AreEqual(1, game.Player.Hits, "站著不動被撞到");
            Assert.AreEqual(PetPlayer.MaxHealth - PetEnemy.ChargeDamage, game.Player.Health.Current, 0.01f);
        }

        [Test]
        public void Charger_DodgedSideways_HitsWall_GetsBigOpening()
        {
            NewGame();
            game.Player.Teleport(new Vector3(0f, 0.05f, -10.5f), 0f);
            game.Pet.PopTo(new Vector3(-3f, PetCompanion.HoverHeight, -10.5f));
            var e = game.SpawnEnemy(EnemyKind.Charger, new Vector3(0f, 0.05f, -3.5f), true);
            Assert.IsTrue(RunUntil(() => e.State == EnemyState.Charge, 120), "蓄力完開始衝");
            game.Step(Dt, new PetInput { Move = new Vector2(1f, 0f), Dodge = true });
            Run(new PetInput { Move = new Vector2(1f, 0f) }, 20);
            Run(PetInput.None, 30);
            Assert.AreEqual(0, game.Player.Hits, "往旁邊閃開了，沒被撞");
            Assert.AreEqual(1, e.WallHits, "牠一路衝去撞南牆");
            Assert.IsTrue(e.Stunned || e.StunCount > 0, "撞牆＝破綻");
        }

        [Test]
        public void Pet_BitesEnemies_DoubleDamageDuringOpening()
        {
            NewGame();
            var e = game.SpawnEnemy(EnemyKind.Spitter, new Vector3(0f, 0.05f, 1f), true);
            game.Lock(e);
            Assert.IsTrue(RunUntil(() => game.Pet.Bites >= 1, 180), "點了怪：毛球去咬");
            Assert.AreEqual(PetCompanion.BiteDamage, game.Pet.LastBiteDamage, 0.01f, "平常咬一口 6");
            Assert.AreEqual(0, game.Pet.StunBites);
            int bites = game.Pet.Bites;
            e.Stun(3f);
            Assert.IsTrue(RunUntil(() => game.Pet.Bites > bites, 60), "破綻中繼續咬（寵物 " + game.Pet.transform.position + " " + game.Pet.Mode + " 目標 " + (game.Pet.Target == e) + "、怪 " + e.transform.position + " " + e.State + "）");
            Assert.AreEqual(PetCompanion.BiteDamage * 2f, game.Pet.LastBiteDamage, 0.01f, "破綻中咬一口 12");
            Assert.AreEqual(1, game.Pet.StunBites);
        }

        [Test]
        public void Pet_DoesNotAttackOnItsOwn_OnlyLockedTarget_ClickGroundUnlocks_QRecalls()
        {
            NewGame();
            var e = game.SpawnEnemy(EnemyKind.Charger, new Vector3(6f, 0.05f, -5f), true);
            e.Stun(30f);   // 站著不動的怪
            Run(PetInput.None, 150);
            Assert.AreEqual(0, game.Pet.Bites, "初始的毛球不會自己衝去咬（就算是破綻中的怪）");
            Assert.AreEqual(PetMode.Follow, game.Pet.Mode);
            game.Lock(e);
            Assert.AreSame(e, game.Locked);
            Assert.IsTrue(RunUntil(() => game.Pet.Bites >= 1, 120), "鎖定之後才去咬");
            game.ClickGround(new Vector3(-5f, 0f, -8f));
            Assert.IsNull(game.Locked, "點空地＝取消鎖定");
            game.Step(Dt, new PetInput { Call = true });
            int bites = game.Pet.Bites;
            Run(PetInput.None, 60);
            Assert.AreEqual(PetMode.Follow, game.Pet.Mode, "Q＝回來");
            Assert.AreEqual(bites, game.Pet.Bites);
        }

        [Test]
        public void Rock_PickedUpAndThrown_StunsEnemyInFront()
        {
            NewGame();
            var rock = game.SpawnProp(PropKind.Rock, new Vector3(0f, 0f, -4.6f));
            var e = game.SpawnEnemy(EnemyKind.Charger, new Vector3(0f, 0.05f, 1f), true);
            game.Step(Dt, new PetInput { Grab = true, GrabHeld = true });
            Assert.AreSame(rock, game.Player.Carrying, "E 撿起腳邊的石頭");
            Assert.AreEqual(PropState.Carried, rock.State);
            Run(PetInput.None, 2);
            Assert.AreEqual("左鍵 丟向滑鼠位置　E 放下", game.Prompt);
            game.Step(Dt, PetInput.AimAt(e.transform.position + new Vector3(0.6f, 0f, 0.4f), true));   // 點在怪附近就算瞄準牠
            Assert.IsNull(game.Player.Carrying, "左鍵丟出");
            Assert.AreEqual(PropState.Flying, rock.State);
            Assert.IsTrue(RunUntil(() => rock.Hits > 0, 60), "石頭丟中怪");
            Assert.GreaterOrEqual(e.StunCount, 1, "丟中＝暈（破綻）");
            Assert.AreEqual(PropState.Ground, rock.State, "石頭掉在地上，可以再撿");
        }

        [Test]
        public void E_WithoutLock_PutsTheRockDown()
        {
            NewGame();
            var rock = game.SpawnProp(PropKind.Rock, new Vector3(0f, 0f, -4.6f));
            game.Step(Dt, new PetInput { Grab = true, GrabHeld = true });
            Assert.AreSame(rock, game.Player.Carrying);
            Run(PetInput.None, 3);
            game.Step(Dt, new PetInput { Grab = true, GrabHeld = true });
            Assert.IsNull(game.Player.Carrying, "再按 E 放下");
            Assert.AreEqual(PropState.Ground, rock.State);
            Assert.Less(PetPhys.FlatDist(rock.transform.position, game.Player.transform.position), 1.5f, "放在腳邊");
        }

        [Test]
        public void Rock_ThrownAtEmptyGround_LandsNearTheMouse()
        {
            NewGame();
            var rock = game.SpawnProp(PropKind.Rock, new Vector3(0f, 0f, -4.6f));
            game.Step(Dt, new PetInput { Grab = true, GrabHeld = true });
            var spot = new Vector3(-4f, 0f, -1f);
            game.Step(Dt, PetInput.AimAt(spot, true));
            Assert.IsTrue(RunUntil(() => rock.State == PropState.Ground, 90));
            Assert.Less(PetPhys.FlatDist(rock.transform.position, spot), 1f, "掉在滑鼠點的地方（實際 " + rock.transform.position + "）");
        }

        [Test]
        public void Lantern_AutoShootsHostile_Slowly_WeakDamage_ThreeHitsStun_InterruptsSpit()
        {
            NewGame();
            game.AutoFire = true;
            var start = game.Player.transform.position;
            var e = game.SpawnEnemy(EnemyKind.Charger, start + new Vector3(4f, 0f, 3f), true);
            Assert.IsTrue(RunUntil(() => game.Shots == 1, 30), "提燈自動對打你的怪放光球");
            Run(PetInput.None, 3);
            Assert.AreEqual(1, game.Shots, "頻率慢：有冷卻");
            Assert.IsTrue(RunUntil(() => e.Health.Current < PetEnemy.ChargerHp, 60), "光球飛過去打中");
            Assert.AreEqual(PetEnemy.ChargerHp - PetGame.LanternDamage, e.Health.Current, 0.01f, "每下傷害很低");
            Assert.IsTrue(RunUntil(() => e.StunCount >= 1, 300), "連中 3 下＝暈（破綻）");
            Assert.Greater(e.Health.Current, 0f, "自己打不太死");
            Assert.LessOrEqual(PetPhys.FlatDist(game.Player.transform.position, start), 3f, "不用自己走過去");
            // 溫和、還沒被惹到的草食怪不會被自動打；被惹到才會。
            game.Enemies.Remove(e); Object.DestroyImmediate(e.gameObject);
            var g = game.SpawnEnemy(EnemyKind.Grazer, start + new Vector3(-3f, 0f, 2f), true);
            g.SetWild(8f);
            Run(PetInput.None, 2);
            Assert.IsNull(game.LanternTarget(), "不會自己去惹溫和的怪");
            g.Provoke();
            Assert.AreSame(g, game.LanternTarget(), "被惹到之後才打");
            // 遠程怪準備吐口水時被打＝打斷。
            var e2 = game.SpawnEnemy(EnemyKind.Spitter, start + new Vector3(-1.5f, 0f, 5f), true);
            Assert.IsTrue(RunUntil(() => e2.State == EnemyState.Windup, 300));
            e2.Stagger();
            Assert.AreEqual(EnemyState.Chase, e2.State, "打斷吐口水");
        }

        [Test]
        public void Barrel_ThrownIntoGroup_ExplodesAndStunsBoth()
        {
            NewGame();
            game.Player.Teleport(new Vector3(0f, 0.05f, -8f), 0f);
            Run(PetInput.None, 2);
            var barrel = game.SpawnProp(PropKind.Barrel, new Vector3(0f, 0f, -7.6f));
            var a = game.SpawnEnemy(EnemyKind.Charger, new Vector3(-0.8f, 0.05f, -2f), true);
            var b = game.SpawnEnemy(EnemyKind.Charger, new Vector3(0.8f, 0.05f, -2f), true);
            game.Step(Dt, new PetInput { Grab = true, GrabHeld = true });
            Assert.AreSame(barrel, game.Player.Carrying);
            Run(PetInput.None, 2);
            game.Step(Dt, PetInput.AimAt((a.transform.position + b.transform.position) / 2f, true));
            Assert.IsTrue(RunUntil(() => barrel.State == PropState.Gone, 60), "桶子爆炸");
            Assert.LessOrEqual(a.Health.Current, PetEnemy.ChargerHp - PetProp.BarrelDamage + 0.01f);
            Assert.LessOrEqual(b.Health.Current, PetEnemy.ChargerHp - PetProp.BarrelDamage + 0.01f, "兩隻都被炸到");
            Assert.GreaterOrEqual(a.StunCount, 1);
            Assert.GreaterOrEqual(b.StunCount, 1);
        }

        [Test]
        public void Pet_DownedAtZeroHp_StaysDown_UntilPlayerRevivesWithE()
        {
            NewGame();
            game.Pet.Hurt(999f, game.Player.transform.position);
            Assert.AreEqual(PetMode.Downed, game.Pet.Mode);
            var petPos = game.Pet.transform.position;
            game.Player.Teleport(petPos + new Vector3(0f, 0f, 6f), 0f);
            Run(PetInput.None, 60);
            Assert.AreEqual(PetMode.Downed, game.Pet.Mode, "不會自己起來");
            Assert.Less(PetPhys.FlatDist(game.Pet.transform.position, petPos), 0.3f, "倒在原地，不會跟過來");
            game.Player.Teleport(new Vector3(petPos.x, 0.05f, petPos.z + 1.2f), 180f);
            Run(PetInput.None, 2);
            Assert.AreEqual("E 救起" + PetCompanion.Name, game.Prompt);
            game.Step(Dt, new PetInput { Grab = true, GrabHeld = true });
            Assert.AreEqual(PetMode.Follow, game.Pet.Mode, "走過去按 E 救起來");
            Assert.AreEqual(game.Pet.Health.Max * PetCompanion.ReviveRatio, game.Pet.Health.Current, 1f);
        }

        [Test]
        public void Plate_PetSentWithQ_OpensGate_BigCrateOpensAfterHoldingE()
        {
            NewGame();
            game.Player.Teleport(new Vector3(4.5f, 0.05f, 6.4f), 0f);
            Run(PetInput.None, 40);
            Assert.IsFalse(game.World.Gate.IsOpen, "一開始柵門關著");
            game.ClickGround(game.World.PlatePos + new Vector3(0.4f, 0f, 0.3f));
            Assert.AreEqual(PetMode.Stay, game.Pet.Mode, "滑鼠點壓力板：毛球去站");
            Assert.IsTrue(RunUntil(() => game.World.Gate.IsOpen, 180), "毛球站上壓力板 → 柵門打開");
            Assert.IsTrue(game.World.Plate.PressedByPet);

            game.Player.Teleport(new Vector3(15.5f, 0.05f, 9.9f), 0f);
            Run(PetInput.None, 2);
            Assert.AreEqual("按住 E 開箱", game.Prompt);
            var crate = game.World.Crates[1];
            Assert.IsTrue(crate.Big);
            Run(new PetInput { GrabHeld = true }, 60);
            Assert.IsFalse(crate.Opened, "1 秒還沒開");
            Run(new PetInput { GrabHeld = true }, 40);
            Assert.IsTrue(crate.Opened, "按住約 1.5 秒打開");
            Assert.AreEqual(PetCompanion.StartMaxHp + PetGame.BigCratePetHp, game.Pet.Health.Max, 0.01f, "大物資箱：毛球血量上限 +20");

            game.Step(Dt, new PetInput { Call = true });
            Assert.AreEqual(PetMode.Follow, game.Pet.Mode, "Q：回來");
            Run(PetInput.None, 120);
            Assert.IsTrue(game.World.Gate.IsOpen, "你還在隔間裡：門不會把你關住");
            game.Player.Teleport(new Vector3(10f, 0.05f, 0f), 0f);
            Run(PetInput.None, 120);
            Assert.IsFalse(game.World.Gate.IsOpen, "都離開之後柵門關上");
        }

        [Test]
        public void Pet_SentToPlate_FromBehindTheLowWall_StillGetsThere()
        {
            NewGame();
            game.Player.Teleport(new Vector3(9f, 0.05f, 4f), 0f);
            game.Pet.PopTo(new Vector3(6f, PetCompanion.HoverHeight, 0.5f));   // 矮牆的另一邊
            game.Pet.CommandStay(game.World.PlatePos + Vector3.up * PetCompanion.HoverHeight);
            Assert.IsTrue(RunUntil(() => game.World.Plate.PressedByPet, 240), "隔著牆也會到壓力板（繞不過去就噗一下過去）");
        }

        [Test]
        public void Waves_ThreeWaves_ThenExitWins()
        {
            NewGame(true);
            int[] sizes = { 2, 3, 4 };
            for (int w = 1; w <= PetGame.WaveCount; w++)
            {
                Assert.IsTrue(RunUntil(() => game.Wave == w, 60 * 8), "第 " + w + " 波出現");
                Assert.AreEqual(sizes[w - 1], game.Enemies.Count);
                Assert.IsTrue(RunUntil(() => game.Enemies.TrueForAll(e => e.Active), 60));
                foreach (var e in game.Enemies.ToArray()) e.Hurt(9999f, e.transform.position);
                Assert.IsTrue(RunUntil(() => !game.WaveActive, 60), "清空這一波");
            }
            Assert.IsTrue(game.Cleared);
            Assert.IsFalse(game.Won);
            game.Player.Teleport(new Vector3(0f, 0.05f, 10.6f), 0f);
            Run(PetInput.None, 3);
            Assert.IsTrue(game.Won, "清完三波走到出口＝通關");
        }

        [Test]
        public void Player_DiesAfterEnoughHits_GameLost()
        {
            NewGame();
            for (int i = 0; i < 5 && !game.Player.Dead; i++)
            {
                game.Player.TryHurt(30f, Vector3.zero);
                Run(PetInput.None, 40);
            }
            Assert.IsTrue(game.Player.Dead);
            Assert.IsTrue(game.Lost);
            var p = game.Player.transform.position;
            Run(new PetInput { Move = new Vector2(0f, 1f) }, 30);
            Assert.Less(PetPhys.FlatDist(game.Player.transform.position, p), 0.5f, "倒下後不能動");
        }
    }
}
