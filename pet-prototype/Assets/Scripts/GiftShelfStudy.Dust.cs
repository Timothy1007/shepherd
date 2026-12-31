using UnityEngine;

namespace PetProto.ToyFactory
{
    // Specks floating in still air. They are hardly there in the dark and catch the light near the hero or in the slit
    // of light, so the air reads as clear with something in it. Three depths move at different speeds.
    public sealed partial class GiftShelfStudy
    {
        const int DustCount=132;
        // Wider than any view of these rooms, so a speck only wraps round while it is out of the picture.
        const float DustWide=24, DustTall=14;
        // How far a passing hero stirs the air, and how long it takes to calm down.
        const float StirRadius=1.5f, StirStrength=.5f, StirCalm=.9f;

        readonly SpriteRenderer[] specks=new SpriteRenderer[DustCount];
        readonly Vector2[] speckHome=new Vector2[DustCount], speckDrift=new Vector2[DustCount];
        Sprite softSpeck;

        void BuildDust()
        {
            softSpeck=Cut(OpeningTexture(32,(x,y) =>
            {
                float edge=Mathf.Clamp01(1-Mathf.Sqrt(x*x+y*y));
                return edge*edge*(3-2*edge);
            },Color.white),0,0,1,1);
            var random=new System.Random(907);
            float Next(float from,float to) => Mathf.Lerp(from,to,(float)random.NextDouble());
            for(int i=0;i<DustCount;i++)
            {
                int depth=SpeckDepth(i);
                float size=depth==0?Next(.045f,.075f):depth==1?Next(.055f,.12f):Next(.13f,.22f);
                specks[i]=Piece(softSpeck,1,depth==0?-46:depth==1?7:18,0,0,size,size,Color.clear);
                speckHome[i]=new Vector2(Next(0,DustWide),Next(0,DustTall));
            }
        }

        // Few close ones: they are large, and more would read as snow.
        static int SpeckDepth(int i) => i%11==0?2:i%3==0?0:1;

        void DriftDust(float dt,Vector3 focus)
        {
            bool here=Room==0 || Room==BoxRoom || Room==WellRoom;
            // The older large flecks are soft discs, which read as blur against the clear shaft.
            foreach(var fleck in dust) fleck.enabled=Room!=WellRoom;
            Vector2 friend=companion.transform.position;
            Vector2 hero=(Vector2)Player.transform.position+Vector2.up*.45f;
            bool glowing=character.enabled;
            for(int i=0;i<DustCount;i++)
            {
                var speck=specks[i];
                speck.enabled=here;
                if(!here) continue;
                int depth=SpeckDepth(i);
                float rate=depth==0?.7f:depth==1?1:1.25f;
                // Slow, uneven and mostly sideways. Only a slight fall, or it would look like snow.
                var wander=new Vector2(.07f*Mathf.Sin(clock*.23f+i*1.7f)+.035f,.06f*Mathf.Sin(clock*.31f+i*2.9f)-.022f);
                speckDrift[i]*=Mathf.Exp(-dt/StirCalm);
                // In the packing room dust rides the same draught as the cloth and thread.
                if(Room==0) wander.x+=.5f*AirAt(speckHome[i].x,focus.y);
                speckHome[i]+=(wander+speckDrift[i])*dt;
                float x=focus.x+Mathf.Repeat(speckHome[i].x-focus.x*rate,DustWide)-DustWide*.5f;
                float y=focus.y+Mathf.Repeat(speckHome[i].y-focus.y*rate,DustTall)-DustTall*.5f;
                var gap=new Vector2(x,y)-hero;
                float near=glowing?Mathf.Exp(-gap.sqrMagnitude*.11f):0;
                if(depth==1 && gap.sqrMagnitude<StirRadius*StirRadius)
                    speckDrift[i]+=(Vector2)Player.Velocity*(StirStrength*dt*(1-gap.magnitude/StirRadius));
                float slit=Room==0?SlitLight(x,y):Room==WellRoom?WindowLight(x,y):0;
                float cool=MofuPresent?Mathf.Exp(-(new Vector2(x,y)-friend).sqrMagnitude*.2f):0;
                float turn=.65f+.35f*Mathf.Sin(clock*(.7f+.13f*(i%5))+i*2.1f);
                float alpha=(.2f+.95f*near+.7f*slit+.7f*cool)*turn*(depth==0?.75f:depth==1?1:.3f);
                speck.transform.localPosition=new Vector3(x,y,0);
                var tint=Color.Lerp(new Color(.68f,.76f,1),new Color(1,.86f,.84f),near/(near+slit+cool+.2f));
                tint=Color.Lerp(tint,new Color(.55f,.86f,1),cool/(near+cool+.2f));
                tint.a=Mathf.Clamp01(alpha);
                speck.color=tint;
            }
        }

        static float WindowLight(float x,float y) =>
            Mathf.SmoothStep(0,1,(y-WellSkyFrom-2)/6)*Mathf.Clamp01(1.4f-Mathf.Abs(x-WellMiddle)/3.4f);

        // The same slit of light that MillPaper.shader paints: from the upper right down to the torn table edge.
        static float SlitLight(float x,float y)
        {
            float ray=Mathf.Abs(x+3.64f-.82f*y);
            return (1-Mathf.SmoothStep(0,1,(ray-.19f)/1.15f))*Mathf.SmoothStep(0,1,(y+1.52f)/1.79f);
        }
    }
}