using UnityEditor;

namespace PetProto.EditorTools
{
    /// <summary>
    /// KayKit 模型（CC0，Kay Lousberg）的匯入設定：騎士用 Legacy 動畫（程式直接播，不用 Animator 控制器）；
    /// 場景物件不匯入動畫、不要碰撞（碰撞由程式自己放）。
    /// </summary>
    public sealed class PetKayKitImport : AssetPostprocessor
    {
        private void OnPreprocessModel()
        {
            if (assetPath.Contains("/Resources/Cozy/"))
            {
                // 自己做的模型：顏色在頂點色，材質由程式給（PetProto/CozyToon）。
                var ci = (ModelImporter)assetImporter;
                ci.addCollider = false;
                ci.materialImportMode = ModelImporterMaterialImportMode.None;
                // 幼獸尾巴和粉寶的袖子由程式驅動，需保留蒙皮權重與骨架。
                ci.animationType = assetPath.EndsWith("/CozyLightPup.fbx") || assetPath.EndsWith("/PinkWorkshop.fbx")
                    || assetPath.EndsWith("/PinkCushion.fbx") || assetPath.EndsWith("/PinkGhost.fbx")
                    ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
                ci.importAnimation = false;
                ci.importNormals = ModelImporterNormals.Import;
                return;
            }
            if (!assetPath.Contains("/KayKit/")) return;
            var mi = (ModelImporter)assetImporter;
            mi.addCollider = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            if (assetPath.Contains("/Characters/Knight"))
            {
                mi.animationType = ModelImporterAnimationType.Legacy;
                mi.importAnimation = true;
            }
            else
            {
                mi.animationType = ModelImporterAnimationType.None;
                mi.importAnimation = false;
            }
        }
    }
}
