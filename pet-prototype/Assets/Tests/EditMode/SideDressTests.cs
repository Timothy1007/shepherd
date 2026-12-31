using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using PetProto.ToyFactory;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace PetProto.Tests
{
    /// <summary>升降井之後的六間房都有自己的美術，而且只有目前這間在畫。</summary>
    public sealed class SideDressTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly int[] Dressed = { 1, 2, 3, 4, 5, 7 };

        private static object Read(object owner, string field) => owner.GetType().GetField(field, Hidden).GetValue(owner);

        // 每塊可以站的地方，上緣都要有一張圖的錨點對著，不然角色會看起來浮空或陷進去
        private static void CheckFloors(Transform scene, float left, float right, int room)
        {
            var tops = new List<float>();
            foreach (Transform piece in scene)
                if (piece.name.StartsWith("floor") || piece.name.StartsWith("shelf") || piece.name.StartsWith("slab") || piece.name.StartsWith("cellar"))
                    tops.Add(piece.localPosition.y);
            foreach (var box in Object.FindObjectsOfType<BoxCollider>())
            {
                bool ground = box.name == "Timber" || box.name == "Suspended shelf" || box.name == "Trial shelf";
                if (!ground || box.bounds.center.x < left || box.bounds.center.x > right) continue;
                float top = box.bounds.max.y;
                Assert.IsTrue(tops.Exists(y => Mathf.Abs(y - top) < 0.02f), $"房間 {room} 的 {box.name} 上緣 {top:F2} 沒有對應的圖");
            }
        }

        [UnityTest]
        public IEnumerator EveryLaterRoomIsDressedAndOnlyTheCurrentOneIsDrawn()
        {
            Assume.That(Application.isBatchMode, "只在批次模式執行，避免動到玩家的存檔");
            EditorSceneManager.OpenScene("Assets/Scenes/SideBySide.unity");
            yield return new EnterPlayMode();
            var game = Object.FindObjectOfType<GiftShelfStudy>();
            yield return null;
            game.enabled = false;
            game.ChooseTitle(1);
            var scenes = (Dictionary<int, Transform>)Read(game, "roomScenes");
            var middles = (Dictionary<int, float>)typeof(GiftShelfStudy)
                .GetField("RoomMiddles", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            var enter = typeof(GiftShelfStudy).GetMethod("EnterRoom", Hidden);
            var move = typeof(GiftShelfStudy).GetMethod("MoveScenery", Hidden);
            CollectionAssert.AreEquivalent(Dressed, scenes.Keys);
            foreach (int room in Dressed)
            {
                Assert.Greater(scenes[room].childCount, 15, $"房間 {room} 的圖太少");
                foreach (var art in scenes[room].GetComponentsInChildren<SpriteRenderer>(true))
                    Assert.IsNotNull(art.sprite, $"房間 {room} 的 {art.name} 沒有圖");
                enter.Invoke(game, new object[] { room });
                move.Invoke(game, new object[] { new Vector3(middles[room], 2.05f, 0) });
                foreach (var scene in scenes)
                    Assert.AreEqual(scene.Key == room, scene.Value.gameObject.activeSelf, $"在房間 {room} 時，房間 {scene.Key} 的開關不對");
                CheckFloors(scenes[room], middles[room] - 9.5f, middles[room] + 9.5f, room);
            }
            yield return new ExitPlayMode();
        }
    }
}
