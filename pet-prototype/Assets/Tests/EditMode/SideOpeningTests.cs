using System.Collections;
using NUnit.Framework;
using PetProto.ToyFactory;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace PetProto.Tests
{
    /// <summary>開場試作：看完動畫、按 E 拆盒子、走過小房間、掉進包裝間。只用玩家按得到的鍵。</summary>
    public sealed class SideOpeningTests
    {
        private const float Dt = 1f / 60f, Left = GiftShelfStudy.BoxLeft;
        private GiftShelfStudy game;

        private Vector3 Foot => game.Player.transform.position;

        private void Step(float x = 0f, bool jump = false, bool use = false)
        {
            game.Travel(new SideInput(x, 0f, jump, use), Dt);
        }

        private void Run(float seconds, float x = 0f)
        {
            for (float t = 0f; t < seconds; t += Dt) Step(x);
        }

        // 黑幕是開場房裡唯一比近景還前面、又蓋住整個畫面的圖
        private static bool CurtainShown()
        {
            foreach (var art in Object.FindObjectsOfType<SpriteRenderer>())
                if (art.enabled && art.sortingOrder == 60 && art.bounds.size.x > 20f) return true;
            return false;
        }

        [UnityTest]
        public IEnumerator OpenTheGiftAndDropIntoThePackingRoom()
        {
            Assume.That(Application.isBatchMode, "只在批次模式執行，避免動到玩家的存檔");
            EditorSceneManager.OpenScene("Assets/Scenes/SideBySide.unity");
            yield return new EnterPlayMode();
            game = Object.FindObjectOfType<GiftShelfStudy>();
            yield return null;
            game.enabled = false;
            Assert.IsTrue(game.AtTitle);
            game.ChooseTitle(0);
            Assert.IsTrue(game.AtTitle, "沒有存檔不能繼續");
            game.ChooseTitle(1);
            Assert.IsFalse(game.AtTitle);
            Assert.AreEqual(GiftShelfStudy.BoxRoom, game.Room, "新遊戲要直接從禮盒開場");

            // 動畫和盒子裡都不能走動，一直按住方向鍵也一樣
            Run(8f, 1f);
            Assert.IsFalse(game.OpeningFree);
            Assert.AreEqual(5.6f, Foot.x - Left, 0.05f, "還在盒子裡就走掉了");

            // 不限時，每按一下算一次；連點太快不會跳過反應
            for (int i = 1; i <= GiftShelfStudy.GiftPresses; i++)
            {
                Assert.IsFalse(game.OpeningFree, "按不到四下就出來了");
                Step(0f, false, true);
                Step(0f, false, true);
                Run(0.4f);
            }
            Assert.IsTrue(game.OpeningFree);
            Run(1.5f);
            Assert.AreEqual(0f, Foot.y, 0.05f, "跳出來要落回地面");

            // 兩個矮台要跳才過得去
            Run(3f, 1f);
            Assert.Less(Foot.x - Left, 8.9f, "矮台沒有擋住，就練不到跳");
            for (int i = 0; i < 1800 && game.Room == GiftShelfStudy.BoxRoom; i++)
                Step(1f, i % 40 == 0 && Foot.x - Left < 30f);
            Assert.AreEqual(0, game.Room, "走到盡頭要掉進包裝間");
            Run(2.5f);
            Assert.AreEqual(0, game.Room, "掉進包裝間以後不能又被送回來");
            Assert.AreEqual(-20.5f, Foot.x, 0.3f);
            game.enabled = true;
            yield return null;
            game.enabled = false;
            Assert.IsFalse(CurtainShown(), "黑幕蓋住了包裝間");
            Assert.IsTrue(game.Vitals.Progress.Empty, "開場不能寫進存檔");

            // 看過的人按一個鍵就能跳過動畫
            game.EnterOpening();
            Run(1f);
            Step(0f, false, true);
            Run(0.4f);
            for (int i = 0; i < GiftShelfStudy.GiftPresses; i++) { Step(0f, false, true); Run(0.4f); }
            Assert.IsTrue(game.OpeningFree, "跳過動畫後要直接能拆盒子");
            yield return new ExitPlayMode();
        }
    }
}