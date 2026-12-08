using System.IO;
using Shepherd.Exploration.Lantern;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Shepherd.Exploration.Editor
{
    /// <summary>
    /// 提燈能量 QA（2026-12-08）：獨立場景，從一間暗房開始（能量消耗／恢復／耗盡、細微呼吸、放在地上／桌上也能開關、
    /// 記憶顯形的便條、細部操作、沒錨定／錨定的記憶平台、三個年齡）。正式遊戲仍是「Shepherd/提燈原型（正式遊戲）」，那裡不耗能。
    /// </summary>
    public static class LanternEnergyQABuilder
    {
        public const string ScenePath = "Assets/Exploration/Scenes/Case01LanternEnergyQA.unity";

        [MenuItem("Shepherd/提燈能量 QA（能量＋雙態互動）")]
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
            new GameObject("LanternPrototypeQA").AddComponent<LanternPrototypeQA>().LanternEnergyQA = true;
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
        }
    }
}
