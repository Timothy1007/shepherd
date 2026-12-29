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
            var conveyor=Cut(lip,0,0,1,.625f);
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
            // Roller and clamped chute share one plane. Keep the torn edges clear of FirstX.
            Piece(conveyor,1,-12,-14.42f,4.66f,10.93f,3.42f,Color.white);
            Piece(receiver,1,-12,-23.12f,3.76f,3.64f,2.18f,Color.white);
            const float galleryRate=.58f;
            Piece(gallery,galleryRate,-73,-17.3f*galleryRate,6.1f,13.9f,3.79f,new Color(1,1,1,.7f)).sharedMaterial=distanceInk;
            // Back the closed workshop only. The open end exposes the rollers above the first step.
            Rail(-12.42f,8.67f,6.97f,6.55f,Ink,-36);
            // The folded cloth overlaps both the cut end of the canopy and its dark backing.
            Piece(trussArt,1,-28,-11.92f,6.28f,6.24f,2.48f,new Color(.74f,.7f,.88f)).flipX=true;
            Piece(Silhouette(1550,0,496,1024),1,-8,-9.02f,4.54f,1.66f,4.49f,Color.white);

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
