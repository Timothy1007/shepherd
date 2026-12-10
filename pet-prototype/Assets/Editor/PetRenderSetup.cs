using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PetProto.EditorTools
{
    /// <summary>
    /// 一次性的畫質設定（選單 PetProto/Render Setup，或 batch -executeMethod）：
    /// 打開後製資料（Bloom、色彩、抗鋸齒要用）、柔和陰影、兩層陰影、環境光遮蔽（SSAO，角落和物體底下比較有立體感）。
    /// </summary>
    public static class PetRenderSetup
    {
        private const string UrpPath = "Assets/Settings/PetProto_URP.asset";
        private const string RendererPath = "Assets/Settings/PetProto_Renderer.asset";
        private const string PostDataPath = "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset";

        [MenuItem("PetProto/Render Setup")]
        public static void Apply()
        {
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpPath);
            if (urp != null)
            {
                var so = new SerializedObject(urp);
                so.FindProperty("m_SoftShadowsSupported").boolValue = true;
                so.FindProperty("m_ShadowCascadeCount").intValue = 2;
                so.FindProperty("m_ShadowDistance").floatValue = 40f;
                var msaa = so.FindProperty("m_MSAA"); if (msaa != null) msaa.intValue = 4;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(urp);
            }
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (data != null)
            {
                var post = AssetDatabase.LoadAssetAtPath<PostProcessData>(PostDataPath);
                if (post != null) data.postProcessData = post;
                bool hasSsao = false;
                foreach (var f in data.rendererFeatures) if (f != null && f.GetType().Name == "ScreenSpaceAmbientOcclusion") hasSsao = true;
                if (!hasSsao)
                {
                    var type = typeof(UniversalRendererData).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion");
                    if (type != null)
                    {
                        var feature = (ScriptableRendererFeature)ScriptableObject.CreateInstance(type);
                        feature.name = "SSAO";
                        AssetDatabase.AddObjectToAsset(feature, data);
                        var so = new SerializedObject(data);
                        var list = so.FindProperty("m_RendererFeatures");
                        var map = so.FindProperty("m_RendererFeatureMap");
                        list.arraySize++;
                        list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = feature;
                        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long localId);
                        map.arraySize++;
                        map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
                EditorUtility.SetDirty(data);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("PetRenderSetup done");
        }
    }
}
