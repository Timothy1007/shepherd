using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PetProto.ToyFactory;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace PetProto.Tests
{
    /// <summary>包裝間的氣流，以及粉寶前後都有小東西。</summary>
    public sealed class SideAirTests
    {
        private const float Dt = 1f / 60f;
        private GiftShelfStudy game;

        private float X => game.Player.transform.position.x;

        private void Run(float seconds, float x = 0f)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                game.Travel(new SideInput(x), Dt);
                game.SendMessage("FrameSide", Dt);
            }
        }

        private static SpriteRenderer[] Drawings(string art) => Object.FindObjectsOfType<SpriteRenderer>()
            .Where(piece => piece.sprite && piece.sprite.texture && piece.sprite.texture.name == art).ToArray();

        // 進播放模式會重新載入，測試本體裡不能用抓區域變數的 lambda，所以獨立出來
        private static void CheckBothSides()
        {
            // 前面的小東西要矮，不能擋到臉；後面也要有
            var hero = GameObject.Find("SidePillow").GetComponent<SpriteRenderer>().sortingOrder;
            var small = Drawings("Button").Concat(Drawings("Bobbin")).Concat(Drawings("Thimble")).ToArray();
            Assert.IsTrue(small.Any(piece => piece.sortingOrder > hero), "粉寶前面沒有東西");
            Assert.IsTrue(small.Any(piece => piece.sortingOrder < hero), "粉寶後面沒有東西");
            foreach (var piece in small.Where(piece => piece.sortingOrder > hero))
                Assert.Less(piece.bounds.max.y, 0.45f, piece.sprite.texture.name + " 太高，會擋到臉");
        }

        [UnityTest]
        public IEnumerator HeroStirsTheAirAndStandsBetweenSmallThings()
        {
            Assume.That(Application.isBatchMode, "只在批次模式執行，避免動到玩家的存檔");
            EditorSceneManager.OpenScene("Assets/Scenes/SideBySide.unity");
            yield return new EnterPlayMode();
            game = Object.FindObjectOfType<GiftShelfStudy>();
            yield return null;
            game.enabled = false;
            game.ChooseTitle(1);
            game.RestoreProgress(new HashSet<string> { "spool" }, false);
            Assert.AreEqual(0, game.Room);
            Run(1f);

            // 環境的風只往右吹，所以往左跑時的反向氣流一定是粉寶帶出來的
            Assert.GreaterOrEqual(game.AirAt(X, 0f), -0.02f);
            Run(0.5f, -1f);
            Assert.Less(game.AirAt(X, 0f), -0.2f, "跑過去沒有帶動空氣");
            Assert.GreaterOrEqual(game.AirAt(X, -8f), -0.02f, "樓下不該被樓上帶動");
            Run(4f);
            Assert.GreaterOrEqual(game.AirAt(X, 0f), -0.02f, "停下來之後空氣要平靜");

            CheckBothSides();

            // 前面的東西一樣打得到
            for (int i = 0; i < 240 && X < -7.3f; i++) game.Travel(new SideInput(1f), Dt);
            game.Travel(new SideInput(0f), Dt, true);
            Run(1.5f);
            Assert.IsFalse(Drawings("Bobbin").Any(piece => piece.enabled), "揮袖沒有打掉線軸");
            yield return new ExitPlayMode();
        }
    }
}