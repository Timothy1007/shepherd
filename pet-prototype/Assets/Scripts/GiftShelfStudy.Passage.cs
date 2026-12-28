using UnityEngine;

namespace PetProto.ToyFactory
{
    public sealed partial class GiftShelfStudy
    {
        // One edge list drives both the silhouette and the walkable surface.
        void BuildPassage()
        {
            var atlas=Resources.Load<Texture2D>("Cozy/BoltVault");
            var vault=Cut(atlas,0,0,1,1);
            var deep=new Color(.41f,.39f,.56f);
            void Bank(float left,float right,float top,Sprite material,float thickness)
            {
                float x=(left+right)*.5f, width=right-left;
                Solid("Cloth bank",x,(top-3)*.5f,width,top+3);
                Rail(x,(top-3)*.5f,width+.01f,top+3,Ink,-25);
                Piece(material,1,-19,x,top-thickness*.481f,width*1.014f,thickness,new Color(.87f,.87f,.98f));
            }
            Solid("West wall",-22.6f,5,.4f,14);
            Bank(-22.4f,-18.05f,0,quilt,1.27f);
            Bank(-18.05f,-15.84f,.55f,bundles,.83f);
            Bank(-15.84f,-13.12f,1.09f,rafters,.83f);
            Bank(-13.12f,-11.33f,.54f,quilt,.64f);
            Bank(-11.33f,-7.9f,0,bundles,1.08f);
            Bank(-7.9f,-2,0,rafters,1.04f);
            Bank(-2,.72f,.58f,quilt,.94f);
            Bank(.72f,3.86f,1.09f,bundles,1.16f);
            Bank(3.86f,5.66f,.53f,rafters,.63f);
            Bank(5.66f,8.44f,0,quilt,.91f);
            Bank(8.44f,14,0,rafters,1.13f);

            // Open the ceiling only above the landing well and the moving carriage.
            Piece(vault,1,-12,-14.13f,4.11f,10.43f,4.52f,deep);
            Rail(-14.13f,8.67f,10.39f,6.15f,Ink,-13);
            Piece(vault,1,-16,-24.31f,3.54f,5.8f,4.66f,deep);
            Piece(vault,1,-33,9.82f,10.51f,10.14f,4.2f,deep);
            Piece(vault,1,-16,1.7f,11.68f,11.55f,4.98f,deep);
            Piece(vault,1,-17,-5.9f,11.28f,7.34f,4.5f,deep);
            Piece(vault,1,8,-17.16f,-1.69f,10.3f,3.24f,deep,180);
            Piece(vault,1,8,1.08f,-1.59f,8.27f,3.14f,deep,180);
            // The gallery lip hides the winding drums beneath, leaving the takeoff edge clear.
            Piece(vault,1,-26,10.12f,6.31f,10.28f,2.22f,deep);
            Piece(vault,1,8,9.34f,5.38f,7.33f,3.25f,deep,180);
            Shine(-15.13f,2.13f,Lilac,3.47f);
            Shine(2.11f,2.48f,Lilac,3.15f);
        }
    }
}
