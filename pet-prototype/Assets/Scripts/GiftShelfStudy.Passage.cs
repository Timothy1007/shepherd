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
            var gallery=Cut(atlas,0,.5f,1,.25f);
            Sprite Profile(int index) => Cut(atlas,index/3f,.75f,1f/3,.25f);
            var cushion=Profile(0);
            var rolls=Profile(1);
            var bench=Profile(2);
            void Bank(float left,float right,float top,Sprite material,float thickness)
            {
                float x=(left+right)*.5f, width=right-left;
                Solid("Cloth bank",x,(top-3)*.5f,width,top+3);
                Rail(x,(top-3)*.5f,width+.01f,top+3,Ink,-25);
                // Split long benches at a leg so the fasteners keep their round silhouette.
                const float maximumSpan=3.6f;
                int count=material==bench && width>maximumSpan ? 2 : 1;
                float span=width/count;
                for(int i=0;i<count;i++)
                    Piece(material,1,-19,left+span*(i+.5f),top-thickness*.495f,span*1.009f,thickness,Color.white).flipX=i==1;
            }
            Solid("West wall",-22.6f,5,.4f,14);
            Bank(-22.4f,-18.05f,0,cushion,1.83f);
            Bank(-18.05f,-15.84f,.55f,rolls,1.86f);
            Bank(-15.84f,-13.12f,1.09f,bench,2.06f);
            Bank(-13.12f,-11.33f,.54f,cushion,1.83f);
            Bank(-11.33f,-7.9f,0,rolls,1.86f);
            Bank(-7.9f,-2,0,bench,2.06f);
            Bank(-2,.72f,.58f,cushion,1.83f);
            Bank(.72f,3.86f,1.09f,rolls,1.86f);
            Bank(3.86f,5.66f,.53f,bench,2.06f);
            Bank(5.66f,8.44f,0,cushion,1.83f);
            Bank(8.44f,14,0,bench,2.06f);

            // Leave the drop shaft clear and lift the fabric above the two highest steps.
            Piece(canopy,1,-12,-14.13f,4.12f,10.43f,2.76f,Color.white);
            Rail(-14.13f,8.67f,10.39f,6.55f,Ink,-13);
            Piece(canopy,1,-12,-24.31f,4.12f,5.8f,2.76f,Color.white).flipX=true;
            // A bound post closes the cut end of the fabric when the camera follows the ladder.
            Piece(trussArt,1,-12,-13.91f,6.28f,9.9f,2.48f,new Color(.74f,.7f,.88f)).flipX=true;
            Rail(-9.08f,7.92f,.42f,7.29f,Ink,-11);
            Rail(-9.08f,7.95f,.33f,7.18f,new Color(.24f,.16f,.29f),-10);
            Rail(-8.96f,7.94f,.033f,7.1f,new Color(.48f,.3f,.4f),-9);
            foreach(float y in new[]{4.58f,5.06f,7.5f,10.38f})
                Piece(packingWheel,1,-8,-9.08f,y,.54f,.54f,new Color(.75f,.62f,.78f));
            Piece(trussArt,1,-16,-4.1f,11.51f,10.2f,2.54f,Color.white);
            Piece(trussArt,1,-16,6.8f,11.48f,11.65f,2.7f,Color.white).flipX=true;
            Piece(canopy,1,-15,12.6f,11.48f,6.2f,2.5f,Color.white);
            Piece(gallery,1,-26,9.52f,6.02f,9.19f,2.36f,Color.white);
            Piece(bench,1,-19,7.17f,6.53f,4.49f,1.98f,Color.white);
            Piece(cushion,1,-19,11.72f,6.57f,4.77f,1.91f,Color.white);
            Shine(-15.13f,2.13f,Lilac,3.47f);
            Shine(2.11f,2.48f,Lilac,3.15f);
        }
    }
}
