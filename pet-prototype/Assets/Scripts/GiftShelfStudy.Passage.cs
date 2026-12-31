using UnityEngine;

namespace PetProto.ToyFactory
{
    public sealed partial class GiftShelfStudy
    {
        // One edge list drives both the silhouette and the walkable surface.
        void BuildPassage()
        {
            var atlas=Resources.Load<Texture2D>("Cozy/Selvage");
            var lip=Resources.Load<Texture2D>("Cozy/ChuteLip");
            var receiver=Cut(lip,0,.625f,.3125f,.375f);
            const float beltStart=392f/2048f;
            var conveyor=Cut(lip,beltStart,0,1-beltStart,.625f);
            var gallery=Cut(lip,.3125f,.625f,.6875f,.375f);
            var trussArt=Cut(atlas,0,.25f,1,.25f);
            plainEdge=BoardCut(0,0,1024,420);
            patchedEdge=BoardCut(0,420,1024,420);
            splitEdge=BoardCut(0,840,1024,420);
            void Bank(float left,float right,float top,bool patch)
            {
                float x=(left+right)*.5f, width=right-left;
                Solid("Cloth bank",x,(top-3)*.5f,width,top+3);
                Rail(x,(top-3)*.5f,width+.01f,top+3,Ink,-25);
                PaintBench(left,right,top,patch);
            }
            Solid("West wall",-22.6f,5,.4f,14);
            // The shipping pad sits between the retaining lip and the first sorting bench.
            Bank(-22.4f,-21.66f,.46f,false);
            Solid("Receiving pad",-20.02f,-1.5f,3.28f,3);
            Rail(-20.02f,-1.68f,3.28f,2.64f,Ink,-25);
            Bank(-18.38f,-15.84f,.55f,false);
            Bank(-15.84f,-13.12f,1.09f,true);
            Bank(-13.12f,-11.33f,.54f,false);
            // Leave the drop shaft clear and lift the fabric above the two highest steps.
            // The empty corner beside the roller now holds the two hanging folds.
            const float beltSpan=10.93f;
            Piece(conveyor,1,-12,-14.42f+beltSpan*beltStart*.5f,4.66f,beltSpan*(1-beltStart),3.42f,Color.white);
            Piece(receiver,1,-12,-23.12f,3.76f,3.64f,2.18f,Color.white);
            outerHem=HangCanvas(Cut(lip,0,0,248f/2048,.6f),-22.14f,1.43f,3.11f,-13);
            insideFold=HangCanvas(Cut(lip,248f/2048,0,144f/2048,.6f),-22.33f,.85f,3.28f,-14);
            const float galleryRate=.58f;
            Piece(gallery,galleryRate,-73,-17.3f*galleryRate,6.1f,13.9f,3.79f,new Color(1,1,1,.7f)).sharedMaterial=distanceInk;
            // Back the closed workshop only. The open end exposes the rollers above the first step.
            Rail(-12.42f,8.67f,6.97f,6.55f,Ink,-36);
            // The truss behind the belt supports the return run.
            Piece(trussArt,1,-28,-11.92f,6.28f,6.24f,2.48f,new Color(.74f,.7f,.88f)).flipX=true;
            Hang(Piece(BenchArt("Wrap"),1,-8,-9.02f,4.54f,1.928f,4.49f,Color.white),.55f,.2f,.04f);

        }

        Transform outerHem, insideFold;
        float clothAge;
        bool clothPassed;
        const float SettleSeconds=1.35f;

        Transform HangCanvas(Sprite drawing,float x,float width,float height,int order)
        {
            const float buckleY=4.55f;
            var cloth=Piece(drawing,1,order,x,buckleY-height*.5f,width,height,Color.white).transform;
            var hook=new GameObject("Canvas buckle").transform;
            hook.SetParent(cloth.parent,false);
            hook.localPosition=new Vector3(x,buckleY,0);
            cloth.SetParent(hook,false);
            cloth.localPosition=Vector3.down*(height*.5f);
            return hook;
        }

        void StirCanvas(float dt)
        {
            // Air from the falling pillow pushes the loose ends away from the opening only once.
            const float gustHeight=5.28f;
            if(enteringChute && !clothPassed && Route.Position.y<=gustHeight)
            {
                clothAge=0;
                clothPassed=true;
            }
            float Bend(float delay,float swing,float frequency)
            {
                float t=Mathf.Max(0,clothAge-delay);
                float fade=1-Mathf.SmoothStep(0,1,clothAge/SettleSeconds);
                return -swing*Mathf.Sin(t*frequency)*Mathf.Exp(-2.4f*t)*fade;
            }
            outerHem.localRotation=Quaternion.Euler(0,0,Bend(0,7.5f,10.5f));
            insideFold.localRotation=Quaternion.Euler(0,0,Bend(.063f,9,12));
            clothAge=Mathf.Min(SettleSeconds,clothAge+dt);
        }

        void DressChute()
        {
            var art=Resources.Load<Texture2D>("Cozy/FreightChute");
            var window=Cut(art,0,0,.5f,.75f);
            var belt=Cut(art,.5f,0,.25f,.75f);
            var rollers=Cut(art,.75f,0,.25f,.75f);
            var pad=Cut(art,0,.75f,.5f,.25f);
            // Project each layer at the west camera stop.
            const float westView=-19.34f;
            void Layer(Sprite image,float rate,int order,float x,float y,float w,float h,float angle=0)
            {
                var layer=Piece(image,rate,order,x-westView*(1-rate),y-Rise(rate,8),w,h,Color.white,angle);
                if(order<=-70) layer.sharedMaterial=distanceInk;
            }
            Layer(window,.5f,-76,-19.64f,6.63f,13.8f,20);
            var arches=Cut(art,.5f,.75f,.5f,.25f);
            Layer(arches,.39f,-75,-19.42f,7.12f,14.45f,7.69f);
            Layer(SalvagePanel(1,2),.72f,-52,-20.48f,12.86f,9.84f,4.9f,-9);
            Layer(belt,.89f,-29,-23.7f,8.26f,4.53f,14.13f,-3);
            Layer(rollers,.95f,-26,-15.09f,10.29f,3.63f,10.26f,3);
            Layer(SalvagePanel(1,2),1.24f,11,-23.86f,10.62f,5.55f,2.78f,21);
            Layer(Silhouette(0,768,768,768),1.27f,12,-13.97f,8.16f,4.56f,4.56f);
            Layer(SalvagePanel(1,0),1.19f,10,-23.82f,6.74f,4.98f,4.27f,-14);
            Piece(pad,1,-18,-20.02f,-.795f,3.55f,1.75f,Color.white);
        }
    }
}
