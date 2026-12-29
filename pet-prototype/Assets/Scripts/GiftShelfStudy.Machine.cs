using UnityEngine;

namespace PetProto.ToyFactory
{
    public sealed partial class GiftShelfStudy
    {
        // Keep the casting, its feet and all the moving parts in one parallax plane.
        const float MachineRate=.94f, NeedleX=-6.535f;
        const float SewingSpeed=216f, LiftSpeed=264f, StartAcceleration=190f;
        const float CrankThrow=.238f;
        float shaftSpeed;
        Transform needleBar, takeUp, crank, tension, relay, threadRun, eyeThread, farPulley, eastPulley;
        Sprite highSpeedWheel;
        readonly SpriteRenderer[] lint=new SpriteRenderer[13];
        readonly SpriteRenderer[] stitchGlints=new SpriteRenderer[3];

        void AssembleMachine()
        {
            var art=Resources.Load<Texture2D>("Cozy/MillMotion");
            Sprite Part(float x,float y,float w,float h) => Cut(art,x/2048,y/2048,w/2048,h/2048);
            SpriteRenderer Metal(Sprite image,int order,float x,float y,float w,float h)
            {
                var part=Piece(image,MachineRate,order,x,y,w,h,Color.white);
                part.sharedMaterial=enamelInk;
                return part;
            }

            // The base spans the open shaft even with the return ribbon completely rolled up.
            var stand=Metal(Part(0,0,1040,1580),-60,2.82f,-4.27f,6.05f,8.85f);
            stand.color=new Color(.83f,.8f,.9f);
            // Keep the far parcel line above the drive, leaving clear space around the mechanism.
            const float lowerView=-6.57f, galleryRate=.52f, stockRate=.76f;
            Piece(Part(1060,610,848,439),galleryRate,-72,3.2f*galleryRate,-5.34f-Rise(galleryRate,lowerView),
                11.6f,5.98f,new Color(.85f,.88f,1,.68f));
            var stock=Part(1625,0,418,352);
            Piece(stock,stockRate,-65,1.62f*stockRate,-7.19f-Rise(stockRate,lowerView),
                3.24f,2.72f,new Color(.82f,.8f,.97f,.86f));
            Piece(stock,stockRate,-65,8.9f*stockRate,-6.63f-Rise(stockRate,lowerView),
                4.22f,3.55f,new Color(.73f,.69f,.86f)).flipX=true;
            var farCloth=Part(1050,1080,990,953);
            Piece(farCloth,.61f,-71,-2.25f,-4.18f,4.65f,5.34f,new Color(.7f,.63f,.81f));
            Piece(farCloth,.71f,-69,5.64f,-2.59f,2.88f,4.23f,new Color(.6f,.55f,.74f)).flipX=true;

            // The hand wheel turns the eccentric on the arm; its pin pulls the take-up lever.
            var hub=Part(1216,0,402,406);
            crank=Metal(hub,-51,-5.14f,3.42f,1.05f,1.06f).transform;
            tension=Metal(hub,-50,-6.74f,3.48f,.52f,.52f).transform;
            highSpeedWheel=Part(1897,545,150,150);
            relay=Metal(highSpeedWheel,-57,1.56f,-2.03f,1.34f,1.34f).transform;
            // The small idler is driven by the inner race, behind the wide belt.
            var upper=new Vector3(4.12f,1.85f,0);
            var lower=relay.localPosition;
            Vector3 axis=(upper-lower).normalized;
            var normal=new Vector3(-axis.y,axis.x,0);
            const float smallRadius=.57f, largeRadius=smallRadius*3;
            float slope=(largeRadius-smallRadius)/(upper-lower).magnitude;
            for(int side=-1;side<=1;side+=2)
            {
                var tangent=normal*(side*Mathf.Sqrt(1-slope*slope))-axis*slope;
                var band=Piece(SoftStrip(false),MachineRate,-58,0,0,1,.11f,new Color(.28f,.21f,.32f));
                Span(band.transform,lower+smallRadius*tangent,upper+largeRadius*tangent,0);
            }
            takeUp=Metal(Part(1226,420,388,176),-49,-5.78f,3.44f,1.49f,.64f).transform;
            threadRun=Piece(SoftStrip(false),MachineRate,-48,-6,4,1,.042f,new Color(.96f,.58f,.64f)).transform;
            eyeThread=Piece(SoftStrip(false),MachineRate,-51,0,0,1,.042f,new Color(.99f,.61f,.62f)).transform;
            needleBar=Metal(Part(1058,0,156,554),-59,NeedleX,1.13f,.57f,2.25f).transform;
            Metal(Part(0,1600,1022,442),-52,NeedleX,.31f,1.53f,.65f);
            var mote=Part(1650,390,125,125);
            for(int i=0;i<stitchGlints.Length;i++)
                stitchGlints[i]=Piece(mote,MachineRate,-47,0,0,.15f,.15f,Color.clear);
            var tuft=Part(1810,385,162,150);
            for(int i=0;i<lint.Length;i++)
            {
                float size=.047f+i%4*.014f;
                lint[i]=Piece(tuft,.82f,-38,0,0,size,size,Color.clear);
            }
        }

        void RunStitches(float turn)
        {
            float power=Mathf.Clamp01(shaftSpeed/SewingSpeed);
            float phase=turn*Mathf.Deg2Rad;
            float lift=CrankThrow*(1+Mathf.Cos(phase));
            needleBar.localPosition=new Vector3(NeedleX,1.13f+lift,0);
            crank.localRotation=Quaternion.Euler(0,0,-turn);
            tension.localRotation=Quaternion.Euler(0,0,turn*2);
            relay.localRotation=Quaternion.Euler(0,0,-turn*3);
            // The rope drums are a slower pair. Use whole turns to keep the 360 degree wrap seamless.
            farPulley.localRotation=Quaternion.Euler(0,0,turn);
            eastPulley.localRotation=Quaternion.Euler(0,0,-turn);
            Span(eyeThread,new Vector3(-6.76f,1.53f,0),new Vector3(NeedleX-.014f,.32f+lift,0),0);
            Vector3 pivot=new Vector3(-6.41f,3.46f,0);
            Vector3 pin=new Vector3(-5.14f+CrankThrow*Mathf.Sin(phase),3.42f+CrankThrow*Mathf.Cos(phase),0);
            Span(takeUp,pivot,pin,.40f);
            Span(threadRun,new Vector3(-4.42f,4.75f,0),pin,0);

            enamelInk.SetFloat("_Drive",power);
            for(int i=0;i<stitchGlints.Length;i++)
            {
                float t=Mathf.Repeat(turn/360-.5f-i*.035f,1)*4;
                var glintArt=stitchGlints[i];
                glintArt.enabled=t<1 && power>.2f;
                glintArt.transform.localPosition=new Vector3(NeedleX+(i-1)*t*.26f,.16f+t*(.29f+.08f*i),0);
                glintArt.color=new Color(1,.87f,.68f,power*Mathf.Clamp01(1-t));
            }
            for(int i=0;i<lint.Length;i++)
            {
                var fleck=lint[i];
                float f=Mathf.Repeat(i*.38197f+clock*(.056f+.009f*(i%4)),1);
                float x=-4.9f+Mathf.Repeat(i*3.16f,11.4f)+.32f*Mathf.Sin(clock*.87f+i);
                float y=-.22f-8.13f*f+.23f*power*Mathf.Sin(phase+i);
                fleck.transform.localPosition=new Vector3(x,y,0);
                fleck.transform.localRotation=Quaternion.Euler(0,0,i*71+f*243);
                fleck.color=new Color(.95f,.83f,1,(.28f+.36f*power)*Mathf.Sin(f*Mathf.PI));
            }
        }

        static void Span(Transform strip,Vector3 a,Vector3 b,float overhang)
        {
            var delta=b-a;
            strip.localPosition=(a+b)*.5f;
            strip.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
            var scale=strip.localScale;
            scale.x=(delta.magnitude+overhang)/strip.GetComponent<SpriteRenderer>().sprite.bounds.size.x;
            strip.localScale=scale;
        }
    }
}
