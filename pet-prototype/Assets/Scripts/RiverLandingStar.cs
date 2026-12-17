using UnityEngine;
using UnityEngine.Rendering;

namespace PetProto
{
    // One marker per river, with no collider or shadow to interfere with jumping.
    sealed class RiverLandingStar : MonoBehaviour
    {
        Material paint;

        public static RiverLandingStar Create(Transform parent)
        {
            var marker=new GameObject("蓄力落點");
            marker.transform.SetParent(parent,false);
            var star=marker.AddComponent<RiverLandingStar>();
            marker.AddComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var renderer=marker.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            star.paint=new Material(Resources.Load<Shader>("Cozy/RiverLandingStar"));
            renderer.sharedMaterial=star.paint;
            return star;
        }

        void OnDestroy()
        {
            if(Application.isPlaying) Destroy(paint);
            else DestroyImmediate(paint);
        }
    }
}
