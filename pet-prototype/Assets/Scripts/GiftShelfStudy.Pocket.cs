using UnityEngine;

namespace PetProto.ToyFactory
{
    public sealed partial class GiftShelfStudy
    {
        float pocketOpen;
        SpriteRenderer lining, foldedCover, glimmer;

        void BuildPocket()
        {
            Solid("Linen ceiling",14.87f,MillFloor+2.88f,4.5f,.42f);
            Rail(14.95f,MillFloor+4.07f,4.38f,2.34f,Ink,-25);
            var folded=MillCut(0,1430,1024,618);
            Piece(folded,1,-20,14.88f,MillFloor+4.18f,4.79f,2.41f,BenchTint);
            Piece(patchedEdge,1,-15,14.81f,MillFloor+2.56f,4.92f,1.38f,BenchTint);
            Board(TinX-.18f,TinTop,2.34f);
            pantryTin=CookieTin(TinX,TinTop);
            OnSurface(taggedArt,-13,TagX,MillFloor,.63f,.78f,Color.white);
            Shine(TinX,MillFloor+1.35f,Lilac,2.08f);
            lining=Piece(glint,1,-3,14.92f,MillFloor+1.32f,4.65f,2.82f,Ink);
            foldedCover=Piece(LoftCut(1440,1728,608,320),1,-2,15.08f,MillFloor+1.35f,4.63f,2.92f,Color.white);
            glimmer=Piece(glint,1,-1,SealX-.17f,MillFloor+1.26f,1.17f,2.54f,Lilac);
            glimmer.sharedMaterial=haze;
        }

        void AnimatePocket()
        {
            lining.color=new Color(Ink.r,Ink.g,Ink.b,1-pocketOpen);
            foldedCover.color=new Color(.71f,.64f,.83f,1-pocketOpen);
            glimmer.color=new Color(1,.56f,.29f,(.38f+.08f*Mathf.Sin(clock*2))*(1-pocketOpen));
            pantryTin.enabled=!pantry && pocketOpen>.05f;
        }

        // Only a vertical arrival gets a blind cut. Walking in through the east door uses the room fade.
        const float ChuteBlack=.1f, ChuteFade=.2f, FallFrameSeconds=.083f;
        float chuteAge, descentTime;
        readonly Sprite[] fallDrawings=new Sprite[12];

        void BuildChute()
        {
            DressChute();
            var cloth=Resources.Load<Texture2D>("Cozy/PillowFall");
            for(int i=0;i<fallDrawings.Length;i++)
                fallDrawings[i]=Cut(cloth,(i%4)*.25f,(i/4)/3f,.25f,1f/3);
            var cotton=Cut(Resources.Load<Texture2D>("Cozy/RibbonClippings"),.535f,.169f,.41f,.242f);
            for(int i=0;i<fluff.Length;i++)
            {
                float size=.12f+.032f*(i%3);
                fluff[i]=Piece(cotton,1,3,FirstX,0,size,size*.73f,Color.white).transform;
            }
        }

        const float LintSeconds=.55f;

        void DescendChute(float dt)
        {
            chuteAge+=dt;
            if(chuteAge<ChuteBlack) return;
            Player.Step(dt,Vector3.zero,false);
            if(!Player.Grounded) return;
            enteringChute=false;
            landingLint=LintSeconds;
            Route.Feedback(FactorySound.PutDown);
        }

        void DrawDescent(Vector3 foot,bool landing)
        {
            // The first three drawings open the sleeves. Then alternate the hem in the slipstream.
            int index=(int)(descentTime/FallFrameSeconds);
            if(index>=9) index=3+(index-3)%6;
            if(enteringChute && foot.y<1.25f) index=9;
            if(landing) index=landingLint>LintSeconds-.083f?10:11;
            const float frameWidth=1.12f, soleOffset=.375f;
            character.sprite=fallDrawings[index];
            character.flipX=facing<0;
            character.transform.localScale=Vector3.one*(frameWidth/character.sprite.bounds.size.x);
            character.transform.position=foot+Vector3.up*(frameWidth*soleOffset);
        }

        void AnimateChute(float dt)
        {
            landingLint=Mathf.Max(0,landingLint-dt);
            float t=1-landingLint/LintSeconds;
            for(int i=0;i<fluff.Length;i++)
            {
                var tuft=fluff[i];
                tuft.gameObject.SetActive(t<1);
                if(t>=1) continue;
                float arc=4*t*(1-t);
                tuft.localPosition=new Vector3(FirstX+(i%2==0?-1:1)*(.21f+t*(.57f+i*.145f)),
                    .04f+arc*(.22f+.12f*(i%3)),0);
                tuft.localRotation=Quaternion.Euler(0,0,i*42+t*100);
            }
        }
    }
}
