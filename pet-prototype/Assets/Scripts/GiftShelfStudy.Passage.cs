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
            Bank(-22.4f,-18.05f,0,true);
            Bank(-18.05f,-15.84f,.55f,false);
            Bank(-15.84f,-13.12f,1.09f,true);
            Bank(-13.12f,-11.33f,.54f,false);
            // Leave the drop shaft clear and lift the fabric above the two highest steps.
            Piece(canopy,1,-12,-14.13f,4.12f,10.43f,2.76f,Color.white);
            Rail(-14.13f,8.67f,10.39f,6.55f,Ink,-13);
            Piece(canopy,1,-12,-24.31f,4.12f,5.8f,2.76f,Color.white).flipX=true;
            var cuff=StudioCut(1064,0,435,610);
            Piece(cuff,1,-9,-21.67f,4.07f,1.29f,3.36f,Color.white);
            Piece(cuff,1,-9,-19.07f,4.1f,1.34f,3.43f,Color.white).flipX=true;
            // A bound post closes the cut end of the fabric at the passage exit.
            Piece(trussArt,1,-12,-13.91f,6.28f,9.9f,2.48f,new Color(.74f,.7f,.88f)).flipX=true;
            Rail(-9.08f,7.92f,.42f,7.29f,Ink,-11);
            Rail(-9.08f,7.95f,.33f,7.18f,new Color(.24f,.16f,.29f),-10);
            Rail(-8.96f,7.94f,.033f,7.1f,new Color(.48f,.3f,.4f),-9);
            foreach(float y in new[]{4.58f,5.06f,7.5f,10.38f})
                Piece(packingWheel,1,-8,-9.08f,y,.54f,.54f,new Color(.75f,.62f,.78f));

        }
    }
}
