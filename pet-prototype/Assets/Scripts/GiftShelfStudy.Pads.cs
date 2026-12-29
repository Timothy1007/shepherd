using UnityEngine;

namespace PetProto.ToyFactory
{
    // The two spring pads lie on the floor like the crates do, and the hero stands on top of them.
    // Low sloped sides let her walk over without jumping.
    public sealed partial class GiftShelfStudy
    {
        // PadSeat is where the feet rest: a little below the drawn dome, so the cloth looks soft.
        // The slope from PadHalf to PadFlat stays near 40 degrees, under the 45 the player can walk.
        const float PadSeat=.3f, PadHalf=.72f, PadFlat=.36f;
        const float PadArtWidth=1.44f, PadArtHeight=.46f;
        // Empty share of the drawing below the pad, so its hem rests exactly on the floor line.
        const float PadHemMargin=16f/240;
        BoxCollider[] lowerPadBody, upperPadBody;

        BoxCollider[] PadBody(float x,float floor)
        {
            const float thick=.1f;
            float run=PadHalf-PadFlat;
            float length=Mathf.Sqrt(run*run+PadSeat*PadSeat);
            float angle=Mathf.Atan2(PadSeat,run)*Mathf.Rad2Deg;
            BoxCollider Side(int side)
            {
                // Centre of the slope, moved half its thickness inward.
                var normal=new Vector2(side*PadSeat,run)/length;
                float middle=(PadHalf+PadFlat)*.5f*side;
                return Solid("Pad side",x+middle-normal.x*thick*.5f,floor+PadSeat*.5f-normal.y*thick*.5f,length,thick,-side*angle);
            }
            return new[]{Solid("Pad seat",x,floor+PadSeat*.5f,PadFlat*2,PadSeat),Side(-1),Side(1)};
        }

        static float PadHeight(float fromCentre)
            => PadSeat*Mathf.Clamp01((PadHalf-Mathf.Abs(fromCentre))/(PadHalf-PadFlat));

        bool OnSpring(float x,float floor)
        {
            var p=Player.transform.position;
            return Player.Grounded && Mathf.Abs(p.x-x)<.68f && p.y>floor-.16f && p.y<floor+PadSeat+.16f;
        }

        // The upper pad is crossed from below on the way up, so it only becomes solid once the feet clear it.
        void OpenUpperPad(bool solid)
        {
            foreach(var part in upperPadBody) part.enabled=solid;
        }

        bool AboveUpperPad(Vector3 feet) => feet.y>=ClothLevel+PadHeight(feet.x-UpperSpring)-.04f;

        // The camera follows the floor, not the small bump of the pad.
        float FloorUnderPad(float x,float y)
        {
            const float reach=PadHalf+.5f;
            if(Mathf.Abs(x-LowerSpring)<reach && y>MillFloor && y<MillFloor+PadSeat+.03f) return MillFloor;
            if(Mathf.Abs(x-UpperSpring)<reach && y>ClothLevel && y<ClothLevel+PadSeat+.03f) return ClothLevel;
            return y;
        }

        void AnimatePad(Transform pad,float x,float floor)
        {
            // Stretch from the hem up, so the pad never leaves the floor.
            float swell=1+.02f*Mathf.Sin(clock*4);
            if(Mathf.Abs(floor-springFloor)<.1f && padPulse>0)
                swell+=.45f*Mathf.Sin(padPulse/PadPulseSeconds*Mathf.PI);
            float height=PadArtHeight*swell;
            var scale=pad.localScale;
            scale.y=height/padArtUnits;
            pad.localScale=scale;
            pad.localPosition=new Vector3(x,floor+height*(.5f-PadHemMargin),0);
        }

        // Unscaled height of the pad drawing.
        float padArtUnits;
    }
}
