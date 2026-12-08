using System.IO;
using Shepherd.Exploration.Lantern;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Shepherd.Exploration.Editor
{
    /// <summary>
    /// 一樓第一輪試玩回饋 QA（2026-12-08）：獨立場景，從正式房子的客廳開始（幼年）。
    /// 扶手椅正面起身、廚房小凳子放杯子（下凳子時長成成人）跟正式遊戲是同一套；
    /// 只有「互動容錯＋靠近時準心微變」這個新視覺回饋只在這裡打開（LanternActions.GuidanceAssist），正式遊戲不變。
    /// </summary>
    public static class GroundFloorFeedbackQABuilder
    {
        public const string ScenePath = "Assets/Exploration/Scenes/Case01GroundFloorFeedbackQA.unity";

        [MenuItem("Shepherd/一樓試玩回饋 QA（引導＋起身＋凳子）")]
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
            new GameObject("LanternPrototypeQA").AddComponent<LanternPrototypeQA>().GroundFloorFeedbackQA = true;
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
        }
    }
}
