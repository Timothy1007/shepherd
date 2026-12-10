using NUnit.Framework;
using UnityEngine;

namespace PetProto.Tests
{
    /// <summary>半開放大地圖：聚落地盤、警戒、放棄回家、野生草食獸、撤離與材料。</summary>
    public sealed class PetWorldMapTests
    {
        private const float Dt = 1f / 60f;
        private PetGame game;

        [SetUp]
        public void SetUp()
        {
            game = PetGame.CreateWorld(false);
            game.AutoFire = false;
            Run(PetInput.None, 5);
        }

        [TearDown]
        public void TearDown()
        {
            if (game != null) Object.DestroyImmediate(game.gameObject);
        }

        private void Run(PetInput input, int frames) { for (int i = 0; i < frames; i++) game.Step(Dt, input); }

        private bool RunUntil(System.Func<bool> cond, int maxFrames)
        {
            for (int i = 0; i < maxFrames; i++) { if (cond()) return true; game.Step(Dt, PetInput.None); }
            return cond();
        }

        private PetCamp CampNamed(string name) => game.Camps.Find(c => c.Name == name);

        [Test]
        public void Map_Builds_WithCampsWildlifeAndExtraction_PlayerCanWalk()
        {
            Assert.AreEqual(3, game.Camps.Count);
            Assert.AreEqual(9, game.Camps.ConvertAll(c => c.Members.Count).TrueForAll(n => n == 3) ? 9 : -1, "每個聚落 3 隻");
            Assert.AreEqual(6, game.Enemies.FindAll(e => e.Kind == EnemyKind.Grazer).Count, "野生草食獸");
            Assert.AreEqual(4, game.World.Crates.Length);
            var p0 = game.Player.transform.position;
            Run(new PetInput { Move = new Vector2(0f, 1f) }, 60);
            Assert.Greater(game.Player.transform.position.z - p0.z, 4f, "從營地往北走得動");
            Assert.IsFalse(game.AnyFighting, "一開始沒有怪在打你");
        }

        [Test]
        public void Camp_IgnoresYouOutside_AlertsWholeCampWhenYouEnterTerritory()
        {
            var camp = CampNamed("衝撞怪聚落");
            game.Player.Teleport(camp.Center + new Vector3(0f, 0.05f, -camp.Radius - 6f), 0f);
            Run(PetInput.None, 120);
            Assert.IsTrue(camp.Members.TrueForAll(m => !m.Aggro), "在地盤外：牠們只是在家附近晃");
            game.Player.Teleport(camp.Center + new Vector3(0f, 0.05f, -camp.Radius + 2f), 0f);
            Assert.IsTrue(RunUntil(() => camp.Members.Exists(m => m.State == EnemyState.Alert), 30), "走進地盤：「？」");
            Assert.IsTrue(RunUntil(() => camp.Members.TrueForAll(m => m.Aggro), 90), "整個聚落一起開打");
            var other = CampNamed("遠程怪巢穴");
            Assert.IsTrue(other.Members.TrueForAll(m => !m.Aggro), "別的聚落不受影響");
        }

        [Test]
        public void Camp_GivesUpWhenYouRunFarAway_WalksHomeAndHeals()
        {
            var camp = CampNamed("衝撞怪聚落");
            var e = camp.Members[0];
            e.Hurt(20f, e.transform.position + Vector3.back);
            Assert.IsTrue(camp.Members.TrueForAll(m => m.Aggro || m.State == EnemyState.Alert), "打一隻：整群都被惹到");
            game.Player.Teleport(game.Map.PlayerStart, 0f);   // 跑回營地（很遠）
            Assert.IsTrue(RunUntil(() => camp.Members.TrueForAll(m => !m.Aggro), 240), "跑遠了：放棄");
            Run(PetInput.None, 600);
            Assert.Less(PetPhys.FlatDist(e.transform.position, e.Home), 3.5f, "走回家（到家後會在附近閒晃，留一點誤差）");
            Assert.AreEqual(PetEnemy.ChargerHp, e.Health.Current, 0.5f, "回家路上回血");
        }

        [Test]
        public void Grazer_FleesFromYou_OnlyFightsBackWhenHit()
        {
            var g = game.Enemies.Find(e => e.Kind == EnemyKind.Grazer);
            Run(PetInput.None, 30);
            var gp = g.transform.position;
            game.Player.Teleport(gp + new Vector3(2.5f, 0f, 0f), 270f);
            Run(PetInput.None, 60);
            Assert.Greater(PetPhys.FlatDist(g.transform.position, game.Player.transform.position), 4f, "你靠近：牠跑開");
            Assert.AreEqual(0, game.Player.Hits, "沒惹牠就不會打你");
            game.Player.Teleport(g.transform.position + new Vector3(1.5f, 0f, 0f), 270f);
            g.Hurt(5f, game.Player.transform.position);
            Assert.IsTrue(g.Aggro, "被打：生氣");
            Assert.IsTrue(RunUntil(() => game.Player.Hits > 0, 240), "生氣了會頂你");
        }

        [Test]
        public void Extraction_StandThreeSeconds_Wins_ButNotWhilePetIsDown()
        {
            game.World.Crates[3].Open();   // 直接當作開過（測試用）
            game.Player.Teleport(game.World.ExitPos + new Vector3(0f, 0.05f, 0f), 0f);
            game.Pet.Hurt(999f, game.Pet.transform.position);
            Run(PetInput.None, 240);
            Assert.IsFalse(game.Won, "毛球倒下時不能撤離");
            game.Pet.Revive();
            Run(PetInput.None, 60);
            Assert.IsFalse(game.Won, "要站滿 3 秒");
            Assert.IsTrue(RunUntil(() => game.Won, 160), "站 3 秒撤離成功");
        }

        [Test]
        public void Materials_FromKillsAndCrates_LostOnDeath()
        {
            var g = game.Enemies.Find(e => e.Kind == EnemyKind.Grazer);
            g.Hurt(999f, g.transform.position);
            Assert.AreEqual(2, game.Materials, "打倒草食獸 +2");
            var crate = game.World.Crates[3];   // 森林深處的小箱子
            game.Player.Teleport(crate.Pos + new Vector3(0f, 0.05f, -1.2f), 0f);
            Run(new PetInput { GrabHeld = true }, 100);
            Assert.IsTrue(crate.Opened);
            Assert.AreEqual(5, game.Materials, "小物資箱 +3");
            for (int i = 0; i < 8 && !game.Player.Dead; i++) { game.Player.TryHurt(30f, Vector3.zero); Run(PetInput.None, 40); }
            Assert.IsTrue(game.Lost);
            StringAssert.Contains("材料全部掉了", game.BannerText);
        }
    }
}
