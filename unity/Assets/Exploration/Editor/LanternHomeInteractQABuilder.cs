using System.IO;
using Shepherd.Exploration.Lantern;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Shepherd.Exploration.Editor
{
    /// <summary>
    /// 一樓互動 QA（Phase 1，2026-12-08）：獨立場景，從測試道具房開始（冰箱門、抽屜、鐵盒蓋、鍋蓋、拿起放回、近看、
    /// 高處可及性、事件狀態、一次性記憶事件、純文字字幕）。正式遊戲仍是「Shepherd/提燈原型（正式遊戲）」。
    /// </summary>
    public static class LanternHomeInteractQABuilder
    {
        public const string ScenePath = "Assets/Exploration/Scenes/Case01HomeInteractQA.unity";

        [MenuItem("Shepherd/一樓互動 QA（測試道具＋字幕）")]
        public static void Launch()
        {
            BuildScene();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
        }

        public static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null;
            RenderSettings.fog = false;
            new GameObject("LanternPrototypeQA").AddComponent<LanternPrototypeQA>().HomeInteractQA = true;
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
        }
    }
}
