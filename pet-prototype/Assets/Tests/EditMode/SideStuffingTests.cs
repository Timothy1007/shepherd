using System.Collections;
using NUnit.Framework;
using PetProto.ToyFactory;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace PetProto.Tests
{
    /// <summary>塞東西的試驗房：每一關先確認塞錯過不去，再用對的身體走過去。只用玩家按得到的鍵。</summary>
    public sealed class SideStuffingTests
    {
        private const float Dt = 1f / 60f, Left = GiftShelfStudy.StuffLeft;
        private GiftShelfStudy game;

        private Vector3 Foot => game.Player.transform.position;
        private float X => Foot.x - Left;

        private void Step(float x = 0f, bool jump = false, bool hold = false)
        {
            game.HoldJump(hold);
            game.Travel(new SideInput(x, 0f, jump), Dt);
        }

        private void Run(float seconds, float x = 0f, bool hold = false)
        {
            for (float t = 0f; t < seconds; t += Dt) Step(x, false, hold);
        }

        private void WalkTo(float x)
        {
            for (int i = 0; i < 700 && Mathf.Abs(x - X) > 0.06f; i++) Step(Mathf.Sign(x - X));
            Assert.AreEqual(x, X, 0.1f, "走不到 X " + x);
            Run(0.25f);
        }

        private void Swap(Stuffing expected)
        {
            game.SwapStuffing();
            Step();
            Assert.AreEqual(expected, game.Inside);
            Run(0.3f);
        }

        /// <summary>原地跳起來一直按住，回傳最高點。</summary>
        private float FlyUp()
        {
            Step(0f, true, true);
            float top = Foot.y;
            for (int i = 0; i < 240; i++)
            {
                Step(0f, false, true);
                top = Mathf.Max(top, Foot.y);
                if (i > 5 && game.Player.Grounded) break;
            }
            Run(1.5f);
            return top;
        }

        // 進 Play 會重載程式，全部放在同一個測試裡，才不用重載很多次
        [UnityTest]
        public IEnumerator EachObstacleNeedsItsOwnBody()
        {
            Assume.That(Application.isBatchMode, "只在批次模式執行，避免動到玩家的存檔");
            EditorSceneManager.OpenScene("Assets/Scenes/SideBySide.unity");
            yield return new EnterPlayMode();
            game = Object.FindObjectOfType<GiftShelfStudy>();
            game.enabled = false;
            game.EnterStuffRoom();
            Run(0.5f);

            // 矮縫：空的鑽得過，塞了棉花就卡住
            WalkTo(8.4f);
            float empty = FlyUp();
            Assert.Less(empty, 3.4f, "空的不能直接飛上高台");
            Swap(Stuffing.Cotton);
            Run(2f, -1f);
            Assert.Greater(X, 6.6f, "塞了棉花不能鑽縫");

            // 高台：棉花飛得上去
            WalkTo(8.8f);
            Assert.Greater(FlyUp(), empty + 1f, "棉花要明顯飛得更高");
            WalkTo(10.2f);
            Step(0f, true, true);
            Run(1f, 0f, true);
            Run(1.2f, 0.7f, true);
            Run(1.5f);
            Assert.AreEqual(3.6f, Foot.y, 0.1f, "棉花應該飛得上高台");

            // 裂板：走上去和小跳都不破，要拉高再放開
            WalkTo(12.1f);
            Swap(Stuffing.Button);
            WalkTo(14.2f);
            Step(0f, true);
            Run(1f);
            Assert.IsFalse(game.LidBroken, "鈕扣小跳不能踩破");
            Step(0f, true, true);
            Run(1f, 0f, true);
            Run(1.5f);
            Assert.IsTrue(game.LidBroken, "拉高放開要砸破");
            Assert.AreEqual(0f, Foot.y, 0.1f, "砸破後掉到下面");

            // 逆風：吐掉鈕扣就走不過去
            Swap(Stuffing.Empty);
            Run(4f, 1f);
            Assert.Less(X, 19f, "空的會被風擋住");
            WalkTo(16.8f);
            Swap(Stuffing.Button);

            // 壓板：人離開門就關，鈕扣留下來才過得去
            WalkTo(24f);
            Run(2.5f, 1f);
            Assert.Less(X, 27.6f, "帶著鈕扣走，門會先關上");
            WalkTo(24f);
            Swap(Stuffing.Empty);
            WalkTo(28.4f);

            // 寬溝：只飛不滑過不去，掉下去回到溝邊
            Step(1f, true, true);
            for (int i = 0; i < 400 && !game.Gliding; i++) Step(1f, false, true);
            for (int i = 0; i < 300 && !(game.Player.Grounded && X < 30f); i++) Step();
            Assert.Less(X, 29f, "掉下去會回到溝邊");
            WalkTo(28.4f);
            Step(1f, true, true);
            Run(5f, 1f, true);
            Assert.Greater(X, 39.5f, "一直按住，滑翔要到得了對面");
            Assert.AreEqual(0f, Foot.y, 0.1f);

            // 往上吹的風：空的吹不起來，棉花會
            WalkTo(44f);
            Assert.Less(FlyUp(), 5f, "空的到不了最上面");
            WalkTo(41.3f);
            Swap(Stuffing.Cotton);
            WalkTo(43f);
            Run(3.5f, 0.12f);
            Assert.Greater(Foot.y, 5.5f, "棉花要被吹上去");
            Run(3f, 1f, true);
            Assert.IsTrue(game.StuffDone, "吹上去往右就到終點");

            Assert.IsTrue(game.Vitals.Progress.Empty, "試驗房不能寫進存檔");
            yield return new ExitPlayMode();
        }
    }
}