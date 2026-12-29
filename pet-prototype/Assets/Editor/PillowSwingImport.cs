using UnityEditor;
using UnityEngine;

namespace PetProto.ToyFactory
{
    // The original painted swing sheet includes a second, cream-coloured slash just beyond
    // the extended cuff. Clip only that crescent before mipmaps are built, keeping the pivot.
    sealed class PillowSwingImport : AssetPostprocessor
    {
        void OnPostprocessTexture(Texture2D texture)
        {
            if(assetPath!="Assets/Resources/Cozy/PillowSwing.png") return;
            const float sheetSize=1254f;
            var pixels=texture.GetPixels32();
            for(int y=0;y<texture.height;y++)
            {
                float top=(texture.height-y-.5f)*sheetSize/texture.height;
                if(top<245 || top>455) continue;
                // Trace the gap above, alongside and below the curved sleeve seam.
                float edge=top<300?1138:top<390?1197:Mathf.Lerp(1197,1160,(top-390)/50);
                int start=Mathf.CeilToInt(edge*texture.width/sheetSize);
                for(int x=start;x<texture.width;x++) pixels[y*texture.width+x]=default;
            }
            texture.SetPixels32(pixels);
            texture.Apply();
        }
    }
}
