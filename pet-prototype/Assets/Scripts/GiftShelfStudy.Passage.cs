using UnityEngine;

namespace PetProto.ToyFactory
{
    public sealed partial class GiftShelfStudy
    {
        // One edge list drives both the silhouette and the walkable surface.
        void BuildPassage()
        {
            var atlas=Resources.Load<Texture2D>("Cozy/Selvage");
            // Three continuous spans and three floor profiles share the same 1200-unit drawing.
            var canopy=Cut(atlas,0,0,1,.25f);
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
            Piece(canopy,1,-12,-14.13f,4.12f,10.43f,2.76f,Color.white);
            // Back the closed workshop only. The open end exposes the rollers above the first step.
            Rail(-12.42f,8.67f,6.97f,6.55f,Ink,-36);
            Piece(canopy,1,-12,-24.31f,4.12f,5.8f,2.76f,Color.white).flipX=true;
            // The folded cloth overlaps both the cut end of the canopy and its dark backing.
            Piece(trussArt,1,-12,-13.91f,6.28f,9.9f,2.48f,new Color(.74f,.7f,.88f)).flipX=true;
            Piece(Silhouette(1550,0,496,1024),1,-8,-9.02f,4.54f,1.66f,4.49f,Color.white);

        }

        void DressChute()
        {
            var art=Resources.Load<Texture2D>("Cozy/FreightChute");
            var window=Cut(art,0,0,.5f,.75f);
            var belt=Cut(art,.5f,0,.25f,.75f);
            var rollers=Cut(art,.75f,0,.25f,.75f);
            var pad=Cut(art,0,.75f,.5f,.25f);
            var skirt=Cut(art,.5f,.75f,.5f,.25f);
            // Project each layer at the west camera stop. Keep the opening clear of both companions.
            const float westView=-19.34f;
            void Layer(Sprite image,float rate,int order,float x,float y,float w,float h,float angle=0)
            {
                var layer=Piece(image,rate,order,x-westView*(1-rate),y-Rise(rate,8),w,h,Color.white,angle);
                if(order<=-70) layer.sharedMaterial=distanceInk;
            }
            Layer(window,.5f,-76,-19.64f,6.63f,13.8f,20);
            Layer(SalvagePanel(1,2),.72f,-52,-20.48f,12.86f,9.84f,4.9f,-9);
            Layer(belt,.89f,-29,-23.7f,8.26f,4.53f,14.13f,-3);
            Layer(rollers,.95f,-26,-16.85f,9.38f,4.1f,11.98f,3);
            Layer(skirt,1,-10,-16.26f,5.18f,6.34f,2.53f);
            Layer(SalvagePanel(1,3),1,-10,-23.33f,4.29f,3.66f,2.93f,-9);
            Layer(SalvagePanel(1,2),1.24f,11,-23.86f,10.62f,5.55f,2.78f,21);
            Layer(Silhouette(0,768,768,768),1.27f,12,-13.92f,7.57f,4.56f,4.56f);
            Layer(SalvagePanel(1,0),1.19f,10,-23.82f,6.74f,4.98f,4.27f,-14);
            Piece(pad,1,-18,-20.02f,-.795f,3.55f,1.75f,Color.white);
        }
    }
}
