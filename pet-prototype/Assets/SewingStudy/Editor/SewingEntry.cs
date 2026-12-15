using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

namespace PetProto.Study
{
    public static class SewingEntry
    {
        const string Folder="Assets/SewingStudy";
        const string Scene=Folder+"/SewingStudio.unity";
        [MenuItem("PetProto/縫紉機比較/開啟並播放")]
        public static void Open(){
            if(EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            if(File.Exists(Scene))EditorSceneManager.OpenScene(Scene);
            else Create();
            EditorApplication.isPlaying=true;
        }
        static void Create(){
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("Sewing Studio",typeof(SewingStudio));
            if(!EditorSceneManager.SaveScene(scene,Scene))throw new IOException(Scene);
        }
    }
}

