using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using PetProto.ToyFactory;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace PetProto.Tests
{
    /// <summary>包裝間每張圖都有照實際大小重畫的版本，換圖時大小不變。</summary>
    public sealed class SideRedrawTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private GiftShelfStudy game;

        private static object Read(object owner, string field) => owner.GetType().GetField(field, Hidden).GetValue(owner);

        private static void CheckSize(SpriteRenderer art, float width, float height, string what)
        {
            var size = Vector3.Scale(art.sprite.bounds.size, art.transform.localScale);
            Assert.AreEqual(width, size.x, 0.01f, what + " 的寬度變了");
            Assert.AreEqual(height, size.y, 0.01f, what + " 的高度變了");
        }

        // 進播放模式會重新載入，測試本體裡不能用抓區域變數的 lambda，所以獨立出來
        private static void CheckList(GiftShelfStudy game)
        {
            Assert.Greater(game.ArtRequests.Count, 150);
            // 這兩份是點陣圖，畫面上不到 0.6 公尺，沒有可以重畫的原始線稿
            var missing = game.OldDrawings.Where(key => !key.StartsWith("RibbonClippings") && !key.StartsWith("PackingTreat"));
            Assert.IsEmpty(string.Join("\n", missing),
                "有圖還是舊畫法。把 ArtRequests 存進 tools/art/packing/bench/room.txt，再跑 room.py");
        }

        private static void CheckSwaps(GiftShelfStudy game)
        {
            var knot = (SpriteRenderer)Read(game, "knot");
            var ties = typeof(GiftShelfStudy).GetField("tiesCut", Hidden);
            var draw = typeof(GiftShelfStudy).GetMethod("DrawTies", Hidden);
            for (int cut = 0; cut < 3; cut++)
            {
                ties.SetValue(game, cut);
                draw.Invoke(game, null);
                CheckSize(knot, cut == 2 ? 0.91f : 1.88f, cut == 2 ? 0.8f : 1.46f, "毛線結 " + cut);
            }
            ties.SetValue(game, 0);
            draw.Invoke(game, null);

            // 木箱原圖一格是 384 像素，箱子佔 332×304
            var crate = ((IList)Read(game, "packingProps"))[0];
            var show = crate.GetType().GetMethod("Show", Hidden);
            for (int stage = 0; stage < 3; stage++)
            {
                show.Invoke(crate, new object[] { stage });
                CheckSize((SpriteRenderer)Read(crate, "body"), 0.77f * 332 / 384, 0.69f * 304 / 384, "木箱 " + stage);
            }
            show.Invoke(crate, new object[] { 0 });
        }

        [UnityTest]
        public IEnumerator PackingRoomUsesTheRedrawnArtAtTheSameSize()
        {
            Assume.That(Application.isBatchMode, "只在批次模式執行，避免動到玩家的存檔");
            EditorSceneManager.OpenScene("Assets/Scenes/SideBySide.unity");
            yield return new EnterPlayMode();
            game = Object.FindObjectOfType<GiftShelfStudy>();
            yield return null;
            game.enabled = false;
            game.ChooseTitle(1);
            game.RestoreProgress(new HashSet<string> { "spool" }, false);
            CheckList(game);
            CheckSwaps(game);
            yield return new ExitPlayMode();
        }
    }
}