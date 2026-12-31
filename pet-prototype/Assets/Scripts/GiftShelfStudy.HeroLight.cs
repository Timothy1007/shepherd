using UnityEngine;

namespace PetProto.ToyFactory
{
    // The packing room has no even fill: the hero's glow brings out what is near, and each layer keeps its own faint
    // level so the depth still reads. The levels are in MillPaper.shader. Chosen by the user on 2026-12-31.
    public sealed partial class GiftShelfStudy
    {
        // Globals, because the room is painted with several copies of the MillPaper material. Zero leaves it as painted.
        static readonly int MillDark=Shader.PropertyToID("_MillDark"), MillHero=Shader.PropertyToID("_MillHero");

        void LightMill()
        {
            Shader.SetGlobalFloat(MillDark,Room==0?1:0);
            Vector3 foot=Player.transform.position;
            Shader.SetGlobalVector(MillHero,new Vector4(foot.x,foot.y+.45f,0,0));
            MoveRoomLight();
        }
    }
}