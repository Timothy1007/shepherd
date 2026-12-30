using System.Collections;
using NUnit.Framework;
using PetProto.ToyFactory;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace PetProto.Tests
{
    /// <summary>塞東西的試驗房：空中換身體、重砸，以及打怪、收集、強化、回頭拿寶物的一整輪。只用玩家按得到的鍵。</summary>
    public sealed class SideStuffingTests
    {
        private const float Dt = 1f / 60f, Left = GiftShelfStudy.StuffLeft;
        private GiftShelfStudy game;

        private Vector3 Foot => game.Player.transform.position;
        private float X => Foot.x - Left;

        private void Step(float x = 0f, bool jump = false, bool hold = false, bool use = false)
        {
            game.HoldJump(hold);
            game.Travel(new SideInput(x, 0f, jump, use), Dt);
        }

        private void Run(float seconds, bool hold = false)
        {
            for (float t = 0f; t < seconds; t += Dt) Step(0f, false, hold);
        }

        private void WalkTo(float x)
        {
            for (int i = 0; i < 900 && Mathf.Abs(x - X) > 0.06f; i++) Step(Mathf.Sign(x - X));
            Assert.AreEqual(x, X, 0.1f, "走不到 X " + x);
            Run(0.2f);
        }

        private void Swap(Stuffing expected)
        {
            game.SwapStuffing();
            Run(0.35f);   // 重砸落地會停頓一下，再加上毛球丟過來的時間
            Assert.AreEqual(expected, game.Inside);
        }

        /// <summary>跳起來一直按住，先升高再往目標靠過去，落地才停。回傳最高點。</summary>
        private float FlyTo(float x)
        {
            Step(0f, true, true);
            float top = Foot.y;
            for (int i = 0; i < 500; i++)
            {
                float gap = x - X;
                Step(i < 45 || Mathf.Abs(gap) < 0.06f ? 0f : Mathf.Clamp(gap * 3f, -1f, 1f), false, true);
                top = Mathf.Max(top, Foot.y);
                if (i > 5 && game.Player.Grounded) break;
            }
            Run(0.2f);
            return top;
        }

        /// <summary>原地飛一段時間後在空中變重，砸到落地為止。</summary>
        private void Slam(float seconds)
        {
            Step(0f, true, true);
            Run(seconds, true);
            game.SwapStuffing();
            for (int i = 0; i < 120 && !(game.Inside == Stuffing.Button && game.Player.Grounded); i++) Step(0f, false, true);
            Assert.AreEqual(Stuffing.Button, game.Inside);
        }

        // 進 Play 會重載程式，全部放在同一個測試裡，才不用重載很多次
        [UnityTest]
        public IEnumerator FightCollectUpgradeAndReachWhatWasOutOfReach()
        {
            Assume.That(Application.isBatchMode, "只在批次模式執行，避免動到玩家的存檔");
            EditorSceneManager.OpenScene("Assets/Scenes/SideBySide.unity");
            yield return new EnterPlayMode();
            game = Object.FindObjectOfType<GiftShelfStudy>();
            game.enabled = false;
            game.EnterStuffRoom();
            Run(0.5f);
            Assert.AreEqual(Stuffing.Cotton, game.Inside);

            // 空中換成鈕扣會砸開箱子，落地馬上換回棉花會彈得比跳還高
            WalkTo(4f);
            Slam(0.7f);
            game.SwapStuffing();
            float top = 0f;
            for (int i = 0; i < 90; i++) { Step(); top = Mathf.Max(top, Foot.y); }
            Assert.AreEqual(Stuffing.Cotton, game.Inside);
            Assert.Greater(top, 1.7f, "重砸後變輕要彈得比平常跳更高");
            Assert.AreEqual(1, game.Scraps, "箱子要砸得開，裡面有布章");

            // 沒強化時砸不破厚木板，布章不夠也不能縫
            WalkTo(2.2f);
            Step(0f, false, false, true);
            Assert.IsFalse(game.SlamUpgraded);
            WalkTo(14.6f);
            Slam(0.9f);
            Assert.IsFalse(game.LidBroken, "沒強化砸不破厚木板");
            Swap(Stuffing.Cotton);
            Run(1f);

            // 平台上的布章一路飛上去撿
            WalkTo(6.3f);
            FlyTo(6.3f);
            Assert.AreEqual(2.4f, Foot.y, 0.1f);
            FlyTo(9.9f);
            Assert.AreEqual(4.6f, Foot.y, 0.1f);
            WalkTo(12f);
            Run(1f);
            WalkTo(16.8f);
            FlyTo(19.2f);
            Assert.AreEqual(3f, Foot.y, 0.1f);
            FlyTo(24.4f);
            Assert.AreEqual(5f, Foot.y, 0.1f);
            Assert.AreEqual(5, game.Scraps);
            Assert.Less(FlyTo(24.4f), GiftShelfStudy.TreasureTop, "沒強化飛不到最高處");

            // 從高處對準發條鼠砸下去，一次打倒，會掉布章
            int before = game.Scraps;
            for (int i = 0; i < 6 && game.Scraps == before; i++)
            {
                WalkTo(26.6f);
                Run(0.4f);
                Slam(0.7f);
                Swap(Stuffing.Cotton);
                for (float x = 27f; x > 23.4f && game.Scraps == before; x -= 1f) WalkTo(x);
            }
            Assert.Greater(game.Scraps, before, "打倒發條鼠要掉布章");

            // 回縫紉台強化，厚木板就破了，下面有第二輪要的布章
            WalkTo(2.2f);
            Step(0f, false, false, true);
            Assert.IsTrue(game.SlamUpgraded);
            WalkTo(14.6f);
            Slam(0.9f);
            Run(1f);
            Assert.IsTrue(game.LidBroken, "強化後要砸得破");
            Assert.AreEqual(-2.4f, Foot.y, 0.1f);
            Swap(Stuffing.Cotton);
            WalkTo(11.2f);
            WalkTo(18.8f);
            WalkTo(14.6f);
            Assert.GreaterOrEqual(game.Scraps, 5);
            FlyTo(16.6f);
            Assert.AreEqual(0f, Foot.y, 0.1f, "飛得出地窖");
            // 還差的從地上的箱子補
            WalkTo(22f);
            Slam(0.5f);
            Swap(Stuffing.Cotton);
            Run(1.2f);
            WalkTo(16.8f);
            FlyTo(12.4f);   // 中間是剛砸開的洞
            WalkTo(2.2f);
            Step(0f, false, false, true);
            Assert.IsTrue(game.FlightUpgraded);

            // 開始就看得到、一直到不了的最高處，現在到得了
            WalkTo(12.4f);
            FlyTo(16.8f);
            FlyTo(19.2f);
            FlyTo(24.8f);
            FlyTo(31f);
            Assert.IsTrue(game.StuffDone, "強化後要拿得到最高處的寶物，現在在 " + X + "," + Foot.y);

            Assert.IsTrue(game.Vitals.Progress.Empty, "試驗房不能寫進存檔");
            yield return new ExitPlayMode();
        }
    }
}