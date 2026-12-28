using UnityEngine;

namespace PetProto.ToyFactory
{
    public sealed partial class GiftShelfStudy
    {
        const float KnockTime=.39f, ImpactAt=.68f;
        float pocketOpen;
        SpriteRenderer lining, drape, glimmer, contactShadow;

        void BuildPocket(Sprite shaft)
        {
            // Carry the stack into the wall. The upper freight route stays sealed.
            Solid("Fabric store",17.08f,.90f,7.52f,1.8f);
            Solid("End of bolt",20.65f,3,.49f,5);
            Solid("Inside ceiling",17.45f,4.83f,6.92f,.8f);
            Rail(17.64f,3.1f,7.42f,4.68f,Ink,-26);
            Piece(Cut(Resources.Load<Texture2D>("Cozy/ParcelLoft"),.774f,.32f,.226f,.68f),
                  1,-24,18.18f,3.39f,4.65f,3.9f,new Color(.53f,.5f,.73f));
            Piece(shaft,1,-23,17.32f,5.28f,7.15f,3.55f,new Color(.52f,.52f,.71f));
            Rail(17.53f,5.49f,7.08f,2.16f,Ink,-17);
            Piece(bundles,1,-15,17.1f,1.02f,7.65f,1.64f,Color.white);
            Piece(rafters,1,-14,17.29f,4.29f,6.79f,.58f,new Color(.64f,.57f,.79f));
            Piece(bundles,1,-13,17.72f,5.5f,7.3f,2.34f,new Color(.51f,.48f,.7f));
            Piece(shaft,1,-12,21.62f,3.88f,4.54f,5.73f,new Color(.67f,.61f,.79f));
            Piece(shaft,1,-25,15.91f,3.71f,4.19f,5.64f,new Color(.45f,.41f,.64f));
            Board(TinX-.2f,TinTop,2.62f);
            Rail(18.96f,2.04f,2.34f,.63f,Plank,-21);
            pantryTin=CookieTin(TinX,TinTop);
            OnSurface(blooms,-6,17.04f,1.8f,.6f,.44f,Color.white);
            OnSurface(streamers,-6,19.91f,TinTop,.31f,.44f,Color.white);
            Shine(18.93f,3.16f,Lilac,2.64f);
            lining=Piece(glint,1,-3,17.62f,3.22f,7.28f,3.19f,Ink);
            drape=Piece(Cut(Resources.Load<Texture2D>("Cozy/LoomShaft"),.01f,.024f,.3f,.96f),
                        1,-2,14.56f,3.26f,1.37f,3.72f,Color.white);
            Piece(quilt,1,5,14.51f,5.35f,1.72f,1.31f,Color.white);
            glimmer=Piece(glint,1,-1,13.98f,1.99f,1.12f,.6f,Lilac);
            glimmer.sharedMaterial=haze;
        }

        void AnimatePocket()
        {
            lining.color=new Color(Ink.r,Ink.g,Ink.b,1-pocketOpen);
            drape.transform.localPosition=new Vector3(14.56f,3.77f+.16f*seal.hits+1.85f*pocketOpen+.045f*Mathf.Sin(clock*2),0);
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
