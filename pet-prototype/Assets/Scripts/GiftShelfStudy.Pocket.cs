using UnityEngine;

namespace PetProto.ToyFactory
{
    public sealed partial class GiftShelfStudy
    {
        const float KnockTime=.39f, ImpactAt=.68f;
        float pocketOpen;
        SpriteRenderer lining, foldedCover, drape, glimmer, contactShadow;

        void BuildPocket()
        {
            Solid("Linen ceiling",14.87f,MillFloor+2.88f,4.5f,.42f);
            Rail(14.95f,MillFloor+4.11f,4.72f,2.93f,Ink,-25);
            Piece(bundles,1,-20,14.88f,MillFloor+3.51f,4.71f,1.74f,new Color(.51f,.46f,.67f));
            Piece(rafters,1,-15,14.88f,MillFloor+2.72f,4.68f,.48f,Rim);
            Board(TinX-.18f,TinTop,2.34f);
            pantryTin=CookieTin(TinX,TinTop);
            OnSurface(taggedArt,-13,TagX,MillFloor,.63f,.78f,Color.white);
            Shine(TinX,MillFloor+1.35f,Lilac,2.08f);
            lining=Piece(glint,1,-3,14.92f,MillFloor+1.32f,4.65f,2.82f,Ink);
            var trim=Resources.Load<Texture2D>("Cozy/MillTrimmings");
            foldedCover=Piece(Cut(trim,1f/3,0,1f/3,.5f),1,-2,15.07f,MillFloor+1.3f,4.57f,3.06f,Color.white);
            foldedCover.flipX=true;
            drape=Piece(Cut(Resources.Load<Texture2D>("Cozy/LoomShaft"),.01f,.024f,.3f,.96f),
                        1,-2,SealX,MillFloor+1.69f,1.23f,3.4f,Color.white);
            glimmer=Piece(glint,1,-1,SealX-.41f,MillFloor+.23f,1.1f,.59f,Lilac);
            glimmer.sharedMaterial=haze;
        }

        void AnimatePocket()
        {
            lining.color=new Color(Ink.r,Ink.g,Ink.b,1-pocketOpen);
            foldedCover.color=new Color(.46f,.4f,.6f,1-pocketOpen);
            drape.transform.localPosition=new Vector3(SealX,MillFloor+1.69f+.16f*seal.hits+1.85f*pocketOpen+.045f*Mathf.Sin(clock*2),0);
            drape.transform.localRotation=Quaternion.Euler(0,0,2*Mathf.Sin(clock*1.6f)+8*pocketOpen);
            glimmer.color=new Color(.77f,.62f,1,(.67f+.18f*Mathf.Sin(clock*3))*(1-pocketOpen));
            drape.enabled=pocketOpen<1;
            pantryTin.enabled=!pantry && pocketOpen>.05f;
        }

        void BuildPresent()
        {
            var cotton=Cut(Resources.Load<Texture2D>("Cozy/RibbonClippings"),.535f,.169f,.41f,.242f);
            for(int i=0;i<fluff.Length;i++)
            {
                float size=.063f+.026f*(i%5);
                fluff[i]=Piece(cotton,1,3,FirstX,0,size,size*.73f,Color.white).transform;
            }
            contactShadow=Piece(glint,1,-13,FirstX,.014f,1.53f,.18f,Ink);
            contactShadow.sharedMaterial=haze;
            openBox=OnSurface(openArt,-11,FirstX,0,1.34f,.64f,Color.white);
            shutBox=OnSurface(closedArt,-10,FirstX,0,1.4f,.51f,Color.white);
        }

        void AnimatePresent(float dt)
        {
            float last=DropSeconds-dropTime;
            dropTime=Mathf.Max(0,dropTime-dt);
            shake=Mathf.Max(0,shake-dt);
            reveal=Mathf.Max(0,reveal-dt);
            float age=unwrapped?DropSeconds:DropSeconds-dropTime;
            if(last<ImpactAt && age>=ImpactAt && !unwrapped) Route.Feedback(FactorySound.PutDown);
            float fall=Mathf.Clamp01(age/ImpactAt);
            float bounce=Mathf.Clamp01((age-ImpactAt)/.36f);
            float height=4.4f*(1-fall*fall)+.14f*Mathf.Max(0,Mathf.Sin((bounce-.18f)*4.6f));
            float compression=.17f*Mathf.Sin(bounce*2*Mathf.PI)*(1-bounce);
            float spring=1-shake/KnockTime;
            float push=unwrapped?0:Mathf.Pow(Mathf.Sin(spring*Mathf.PI),2);
            int side=knocks%2==0?-1:1;
            float angle=-7*(1-fall)+side*push*(3+knocks);
            var basePoint=new Vector3(FirstX-.21f*(1-fall),height+.01f*Mathf.Abs(angle),0);
            var turn=Quaternion.Euler(0,0,angle);
            openBox.transform.localPosition=basePoint+turn*Vector3.up*(.296f-compression*.31f);
            openBox.transform.localRotation=turn;
            openBox.transform.localScale=new Vector3(1.34f*(1+compression*.48f)/openArt.bounds.size.x,
                .64f*(1-compression)/openArt.bounds.size.y,1);
            contactShadow.color=new Color(.1f,.04f,.13f,.7f/(1+height*3));
            float t=unwrapped?1-reveal/RevealTime:0;
            float lid=Mathf.Clamp01(t*1.46f);
            shutBox.enabled=lid<1;
            shutBox.transform.localPosition=basePoint+turn*Vector3.up*(.508f-compression*.56f+push*.16f)
                +new Vector3(-lid*1.27f,1.32f*4*lid*(1-lid)-lid*.38f,0);
            shutBox.transform.localRotation=Quaternion.Euler(0,0,angle+side*push*9+lid*153);
            shutBox.color=new Color(1,1,1,Mathf.Clamp01((1-lid)*4));
            if(reveal>0)
            {
                float jump=Mathf.Clamp01((t-.075f)/.925f);
                character.enabled=pinkHalo.enabled=jump>0;
                character.transform.position+=new Vector3(.53f*Mathf.Sin(jump*Mathf.PI),.36f*(1-jump)+4*jump*(1-jump),0);
                character.transform.localScale*=Mathf.SmoothStep(.45f,1,jump*3);
                character.transform.Rotate(0,0,-14*Mathf.Sin(jump*6.28f));
                pinkHalo.transform.position=character.transform.position;
            }
            for(int i=0;i<fluff.Length;i++)
            {
                float p=(t-i%4*.037f)*1.21f;
                var tuft=fluff[i];
                tuft.gameObject.SetActive(unwrapped && p>0 && p<1);
                if(p<=0 || p>=1) continue;
                tuft.localPosition=new Vector3(FirstX+(i%2==0?-1:1)*p*(.68f+i*.087f),
                    .54f*(1-p)+4*p*(1-p)*(.47f+i%5*.24f),0);
                tuft.localRotation=Quaternion.Euler(0,0,i*31+210*p);
                tuft.GetComponent<SpriteRenderer>().color=new Color(1,1,1,Mathf.Clamp01((1-p)*5));
            }
        }
    }
}
