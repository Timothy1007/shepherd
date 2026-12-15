using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Shepherd.Exploration.Editor
{
    /// <summary>
    /// 牧羊人主角（Tripo 生成、Blender 清理後的減面版）匯入設定：
    /// FBX 不匯入材質與動畫；法線貼圖設為 Normal Map；金屬度／平滑度貼圖為線性；
    /// 建立 Standard 材質 M_SHP_Protagonist。只做 Demo 的靜態佔位測試。
    /// </summary>
    public static class ShepherdModelImport
    {
        public const string Folder = "Assets/Exploration/Art/ShepherdProtagonist";
        public const string ModelPath = Folder + "/SHP_Protagonist_LOD.fbx";
        public const string MaterialPath = Folder + "/M_SHP_Protagonist.mat";
        public const string BaseColorPath = Folder + "/T_SHP_Protagonist_BaseColor.png";
        public const string NormalPath = Folder + "/T_SHP_Protagonist_Normal.png";
        public const string MetallicPath = Folder + "/T_SHP_Protagonist_MetallicSmoothness.png";

        [MenuItem("Shepherd/Exploration/重新設定牧羊人主角模型匯入")]
        public static void SetupFromMenu()
        {
            Setup();
        }

        /// <summary>套用匯入設定並建立（或更新）材質；回傳模型與材質。</summary>
        public static bool Setup(out GameObject model, out Material material)
        {
            ConfigureTexture(BaseColorPath, TextureImporterType.Default, true);
            ConfigureTexture(NormalPath, TextureImporterType.NormalMap, false);
            ConfigureTexture(MetallicPath, TextureImporterType.Default, false);

            var mi = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            if (mi != null)
            {
                bool dirty = mi.materialImportMode != ModelImporterMaterialImportMode.None
                             || mi.animationType != ModelImporterAnimationType.None || mi.importAnimation
                             || mi.importCameras || mi.importLights || mi.addCollider || !mi.useFileScale;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.animationType = ModelImporterAnimationType.None;
                mi.importAnimation = false;
                mi.importCameras = false;
                mi.importLights = false;
                mi.addCollider = false;
                mi.useFileScale = true;
                mi.globalScale = 1f;
                mi.importNormals = ModelImporterNormals.Import;
                if (dirty) mi.SaveAndReimport();
            }

            material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard")) { name = "M_SHP_Protagonist" };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            material.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(BaseColorPath));
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(NormalPath));
            material.SetFloat("_BumpScale", 1f);
            material.EnableKeyword("_NORMALMAP");
            material.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(MetallicPath));
            material.EnableKeyword("_METALLICGLOSSMAP");
            material.SetFloat("_GlossMapScale", 1f);
            material.SetFloat("_SmoothnessTextureChannel", 0f);
            material.color = Color.white;
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();

            model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            return model != null && material != null;
        }

        public static void Setup()
        {
            GameObject m;
            Material mat;
            Setup(out m, out mat);
        }

        private static void ConfigureTexture(string path, TextureImporterType type, bool srgb)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) return;
            if (ti.textureType == type && ti.sRGBTexture == srgb && ti.maxTextureSize == 2048) return;
            ti.textureType = type;
            ti.sRGBTexture = srgb;
            ti.maxTextureSize = 2048;
            ti.SaveAndReimport();
        }

        /// <summary>batchmode 診斷：輸出模型尺寸、法杖在哪一側、提燈位置（決定朝向修正與提燈光源位置）。</summary>
        public static void Diagnose()
        {
            Setup();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var go = Object.Instantiate(model);
            try
            {
                var mf = go.GetComponentsInChildren<MeshFilter>();
                var verts = mf.SelectMany(f => f.sharedMesh.vertices.Select(v => f.transform.TransformPoint(v))).ToArray();
                var lo = new Vector3(verts.Min(v => v.x), verts.Min(v => v.y), verts.Min(v => v.z));
                var hi = new Vector3(verts.Max(v => v.x), verts.Max(v => v.y), verts.Max(v => v.z));
                Debug.Log("[ShepherdModel] bounds " + lo.ToString("F3") + " ~ " + hi.ToString("F3") + " meshes=" + mf.Length
                          + " tris=" + mf.Sum(f => f.sharedMesh.triangles.Length / 3));
                // 法杖頂端彎鉤：高於肩膀、比頭髮更外側。
                var staff = verts.Where(v => v.y > 1.55f && Mathf.Abs(v.x) > 0.25f).ToArray();
                if (staff.Length > 0)
                {
                    var c = new Vector3(staff.Average(v => v.x), staff.Average(v => v.y), staff.Average(v => v.z));
                    Debug.Log("[ShepherdModel] staff-top count=" + staff.Length + " mean=" + c.ToString("F3")
                              + " minx=" + staff.Min(v => v.x).ToString("F3") + " maxx=" + staff.Max(v => v.x).ToString("F3"));
                }
                float side = staff.Length > 0 && staff.Average(v => v.x) < 0f ? -1f : 1f;
                var lantern = verts.Where(v => v.y > 1.48f && v.y < 1.68f && v.x * side > 0.24f && v.x * side < 0.36f).ToArray();
                if (lantern.Length > 0)
                {
                    var c = new Vector3(lantern.Average(v => v.x), lantern.Average(v => v.y), lantern.Average(v => v.z));
                    Debug.Log("[ShepherdModel] lantern count=" + lantern.Length + " mean=" + c.ToString("F3"));
                }
                // 披肩往後飄：比較胸口高度以上、身體外側的頂點偏 +z 還是 -z。
                var torso = verts.Where(v => v.y > 1.0f && v.y < 1.4f).ToArray();
                Debug.Log("[ShepherdModel] torso z min/max " + torso.Min(v => v.z).ToString("F3") + " / " + torso.Max(v => v.z).ToString("F3"));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
