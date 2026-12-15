using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

namespace PetProto.Study
{
    public static class PlateauEntry
    {
        const string Folder="Assets/RedEarthStudy";
        const string Scene=Folder+"/RedEarthStudy.unity";
        [MenuItem("PetProto/手繪大世界 D4/從洞口俯瞰赤土高原")]
        public static void PlayVista(){
            if(EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            EditorSceneManager.OpenScene(Folder+"/PlateauVista.unity");
            EditorApplication.isPlaying=true;
        }
        [MenuItem("PetProto/手繪大世界 D 版/從壁畫谷開始遊玩")]
        public static void PlayWorld(){
            if(EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            EditorSceneManager.OpenScene(Folder+"/PaintedWorld.unity");
            EditorApplication.isPlaying=true;
        }
        [MenuItem("PetProto/赤土高原建模測試/開啟壁畫谷並播放")]
        public static void Open(){
            if(EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            if(File.Exists(Scene))EditorSceneManager.OpenScene(Scene);
            else Create();
            EditorApplication.isPlaying=true;
        }
        static void Create(){
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("赤土高原 • 壁畫谷試景",typeof(PlateauStudy));
            if(!EditorSceneManager.SaveScene(scene,Scene))throw new IOException(Scene);
        }
    }
}
