using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using PetProto.ToyFactory;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace PetProto.Tests
{
    /// <summary>升降井：單獨進來、救出毛球、飛出去。只用玩家按得到的鍵走。</summary>
    public sealed class SideRescueTests
    {
        private const float Dt = 1f / 60f, Left = GiftShelfStudy.WellLeft;
        private GiftShelfStudy game;

        private Vector3 Foot => game.Player.transform.position;

        private void Step(float x = 0f, bool jump = false, bool hold = false, bool attack = false)
        {
            game.HoldJump(hold);
            game.Travel(new SideInput(x, 0f, jump), Dt, attack);
        }

        private void Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt) Step();
        }

        private void WalkTo(float x)
        {
            for (int i = 0; i < 400 && Mathf.Abs(Left + x - Foot.x) > 0.06f; i++) Step(Mathf.Sign(Left + x - Foot.x));
            Assert.AreEqual(Left + x, Foot.x, 0.1f, "走不到 X " + x);
        }

        private void Hop(float x, bool hold = false)
        {
            Step(0f, true, hold);
            for (int i = 0; i < 200; i++)
            {
                float gap = Left + x - Foot.x;
                Step(Mathf.Abs(gap) < 0.08f ? 0f : Mathf.Clamp(gap * 3f, -1f, 1f), false, hold);
                if (i > 5 && game.Player.Grounded) break;
            }
        }

        private void Swing(float side)
        {
            Step(side);
            Step(0f, false, false, true);
            Wait(1.2f);
        }

        // 升降井和後面六間共用這種光。包裝間（0 起）和禮盒房（320 起）有自己的光，不能被換掉
        private static void CheckRoomLight()
        {
            int lit = 0;
            foreach (var art in Object.FindObjectsOfType<SpriteRenderer>(true))
            {
                if (art.sharedMaterial == null || art.sharedMaterial.shader.name != "PetProto/RoomPaper") continue;
                float x = art.transform.position.x;
                Assert.That(x, Is.InRange(31f, 300f).Or.GreaterThan(GiftShelfStudy.Town - 10f), art.name);
                if (x > Left - 11f && x < Left + GiftShelfStudy.WellWidth + 14f) lit++;
            }
            Assert.Greater(lit, 20, "升降井沒有套到室內的光");
        }

        // 進 Play 會重載程式，全部放在同一個測試裡，才不用重載很多次
        [UnityTest]
        public IEnumerator FreeMofuThenFlyOutAndKeepItAsCompanion()
        {
            // 編輯器裡手動跑會寫到玩家的存檔，只在批次模式跑
            Assume.That(Application.isBatchMode, "只在批次模式執行，避免動到玩家的存檔");
            EditorSceneManager.OpenScene("Assets/Scenes/SideBySide.unity");
            yield return new EnterPlayMode();
            game = Object.FindObjectOfType<GiftShelfStudy>();
            game.enabled = false;

            CheckRoomLight();
            Assert.IsFalse(game.MofuPresent, "開場只有粉寶");
            game.RestoreProgress(new HashSet<string> { "spool" }, false);
            Assert.IsFalse(game.MofuPresent, "走過分揀桌不等於遇見毛球");

            game.EnterWell();
            Wait(0.3f);
            Assert.IsTrue(game.MofuPresent);
            Assert.IsFalse(game.Rescued);
            WalkTo(1.4f);
            Hop(2.35f);
            Hop(0.9f);
            Assert.AreEqual(1.2f, Foot.y, 0.1f, "跳不到左邊拉線的台子");
            Hop(1f, true);
            Assert.AreEqual(1.2f, Foot.y, 0.1f, "救出毛球前不能飛");

            Swing(-1f);
            WalkTo(5.2f);
            Hop(6.6f);
            Hop(8.1f);
            Swing(1f);
            WalkTo(5.3f);
            Wait(0.5f);
            for (int i = 0; i < 3; i++) Swing(-1f);
            Assert.IsTrue(game.Rescued, "兩條線和線結都打開，毛球就自由");

            WalkTo(3.6f);
            Hop(2.35f);
            Hop(0.8f);
            foreach (float ledge in new[] { 1.2f, 4.5f, 7.8f, 1.7f, 4.6f, 9.7f })
            {
                Hop(ledge, true);
                Wait(0.1f);
            }
            Assert.AreEqual(GiftShelfStudy.WellExit, Foot.y, 0.1f, "一段一段飛到出口");
            for (int i = 0; i < 200 && game.Room == GiftShelfStudy.WellRoom; i++) Step(1f);
            Assert.AreEqual(1, game.Room, "上面的門通往配重房");
            Assert.IsTrue(game.MofuPresent, "離開升降井後毛球繼續同行");

            game.RestoreProgress(new HashSet<string> { "spool", "mofu" }, false);
            Assert.IsTrue(game.Rescued, "讀檔後毛球還在");
            game.RestoreProgress(new HashSet<string> { "spool", "curtain" }, false);
            Assert.IsTrue(game.Rescued, "舊存檔已經走過後面的房間，視為救過");
            yield return new ExitPlayMode();
        }
    }
}
