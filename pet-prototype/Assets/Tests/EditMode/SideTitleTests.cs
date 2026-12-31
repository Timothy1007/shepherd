using System.Collections;
using NUnit.Framework;
using PetProto.ToyFactory;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace PetProto.Tests
{
    /// <summary>開始畫面：選「開始遊戲」後線先鬆開、粉寶掉下去、全黑，才進遊戲。</summary>
    public sealed class SideTitleTests
    {
        private const float Dt = 1f / 60f;

        private static float Leave(GiftShelfStudy game, bool skip = false)
        {
            float t = 0f;
            for (; game.AtTitle && t < 6f; t += Dt) game.StepLeaving(Dt, skip);
            return t;
        }

        [UnityTest]
        public IEnumerator StrandsLetGoBeforeTheGameBegins()
        {
            Assume.That(Application.isBatchMode, "只在批次模式執行，避免動到玩家的存檔");
            EditorSceneManager.OpenScene("Assets/Scenes/SideBySide.unity");
            yield return new EnterPlayMode();
            var game = Object.FindObjectOfType<GiftShelfStudy>();
            yield return null;
            game.enabled = false;

            game.PickTitle(0);
            Assert.IsFalse(game.LeavingTitle, "沒有存檔不能繼續");
            game.PickTitle(2);
            Assert.IsFalse(game.LeavingTitle, "開設定不能讓粉寶掉下去");
            Assert.IsTrue(game.AtTitle);
            game.ChooseTitle(1);

            game.PickTitle(1);
            Assert.IsTrue(game.LeavingTitle && game.AtTitle, "要先演完才進遊戲");
            game.PickTitle(4);
            float seconds = Leave(game);
            Assert.That(seconds, Is.InRange(2f, 3.2f), "太短看不到，太長會煩");
            Assert.IsFalse(game.LeavingTitle);
            Assert.AreEqual(GiftShelfStudy.BoxRoom, game.Room, "新遊戲要從禮盒開場");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator AKeySkipsTheFall()
        {
            Assume.That(Application.isBatchMode, "只在批次模式執行，避免動到玩家的存檔");
            EditorSceneManager.OpenScene("Assets/Scenes/SideBySide.unity");
            yield return new EnterPlayMode();
            var game = Object.FindObjectOfType<GiftShelfStudy>();
            yield return null;
            game.enabled = false;
            game.PickTitle(1);
            Assert.Less(Leave(game, true), 1.1f, "再按一次要能跳過");
            Assert.AreEqual(GiftShelfStudy.BoxRoom, game.Room);
            yield return new ExitPlayMode();
        }
    }
}