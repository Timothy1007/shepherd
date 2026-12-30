using UnityEngine;

namespace PetProto.ToyFactory
{
    // Trial: the packing room without its even fill, so the hero's own glow is what shows the way. F2 compares it with
    // the present look on the spot; arriving from the F3 opening starts with it on. No art or collision changes.
    public sealed partial class GiftShelfStudy
    {
        // Globals, because the room is painted with several copies of the MillPaper material. Zero leaves it as it was.
        static readonly int MillDark=Shader.PropertyToID("_MillDark"), MillHero=Shader.PropertyToID("_MillHero");
        const float DarkenSeconds=.35f;
        bool heroLitMill;
        float millDark;

        public bool HeroLitMill => heroLitMill;
        public void CompareMillLight() => heroLitMill=!heroLitMill;

        void LightMill(float dt)
        {
            // Already dark when the picture comes back after the drop, and gradual when compared by hand.
            millDark=Room==0 && !enteringChute
                ? Mathf.MoveTowards(millDark,heroLitMill?1:0,dt/DarkenSeconds) : heroLitMill?1:0;
            Shader.SetGlobalFloat(MillDark,Room==0?millDark:0);
            Vector3 foot=Player.transform.position;
            Shader.SetGlobalVector(MillHero,new Vector4(foot.x,foot.y+.45f,0,0));
        }
    }
}