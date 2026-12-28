using UnityEngine;

namespace PetProto.ToyFactory
{
    public sealed partial class GiftShelfStudy
    {
        void BuildMill()
        {
            var atlas=Resources.Load<Texture2D>("Cozy/DormantMill");
            Sprite Region(float x,float y,float w,float h)=>Cut(atlas,x/1600,y/1600,w/1600,h/1600);
            var enamel=Region(0,0,1600,699);
            var drum=Region(0,700,440,440);
            var shears=Region(450,700,284,440);
            var timber=Region(735,700,865,440);
            var silk=Region(0,1145,798,455);
            var cab=Region(800,1145,450,455);
            var lamp=Region(1260,1145,340,455);
            var dim=new Color(.72f,.69f,.86f);
            var distant=new Color(.57f,.55f,.74f);
            var near=new Color(.26f,.22f,.4f);
            var frame=Resources.Load<Texture2D>("Cozy/Selvage");
            var beam=Cut(frame,0,.25f,1,.25f);
            var cushion=Cut(frame,0,.75f,1f/3,.25f);
            var rolls=Cut(frame,1f/3,.75f,1f/3,.25f);
            var details=Resources.Load<Texture2D>("Cozy/MillTrimmings");
            var bolts=Cut(details,1f/3,0,1f/3,.5f);
            var basket=Cut(details,2f/3,0,1f/3,.5f);
            var joist=Cut(details,0,.5f,1,.5f);
            Piece(bolts,1,-35,-9.27f,.49f,2.65f,1.57f,distant);
            Piece(bolts,1,-44,-2.59f,-6.87f,4.62f,3.17f,distant);
            Piece(basket,1,-42,-.54f,-7.41f,2.18f,1.55f,distant);
            Piece(bolts,1,-33,15.25f,-7.04f,3.5f,2.51f,distant);
            Piece(basket,1.18f,9,17.77f,-.88f,2.62f,2.16f,near,-12);
            Piece(joist,.83f,-63,12.46f,-1.54f,11.7f,2.76f,distant);
            Piece(joist,.87f,-64,3.43f,5.95f,13,3.5f,distant);
            // The needle is recessed behind the walkable bench. Neither wheel has collision.
            Piece(enamel,.94f,-58,-1.2f,2.67f,13.7f,5.4f,dim);
            flywheel=Piece(drum,.94f,-54,4.12f,1.85f,4.55f,4.55f,dim).transform;
            foreach(float side in new[]{-1f,1f})
            {
                float x=MotorX+side*1.32f;
                Rail(x,-2.89f,.145f,10.06f,Ink,-56,null,-side*7.7f);
                for(int i=0;i<8;i++)
                {
                    var tab=Piece(glint,1,-54,x,0,.17f,.066f,new Color(.59f,.38f,.44f));
                    beltTabs.Add(tab.transform);
                }
                Rail(x+.04f,-2.89f,.023f,10.06f,new Color(.43f,.29f,.41f),-55,null,-side*7.7f);
            }

            Piece(beam,.84f,-64,11,5.3f,11,2.7f,distant).flipX=true;
            Piece(joist,.78f,-67,.4f,-2.73f,14.9f,3.34f,distant);
            Piece(shears,1.18f,10,-8.64f,-1.46f,2.9f,4.38f,near,26);
            Piece(drum,1.18f,9,-4.7f,-8.23f,4.1f,4.1f,near);
            Piece(silk,1.18f,9,-.66f,-9.49f,4.8f,2.12f,near,5);
            Piece(drum,1.18f,9,14.9f,5.2f,3.6f,3.6f,near);
            Piece(beam,1.18f,9,15,-9.68f,7,2.6f,near,180);

            void ShelfSlab(float left,float right,float y,Sprite art,float depth)
            {
                float mid=(left+right)*.5f;
                Solid("Mill bench",mid,y-.24f,right-left,.48f);
                Piece(art,1,-20,mid,y-depth*.48f,right-left,depth,dim);
            }
            ShelfSlab(-11.33f,TableEnd,0,timber,3.82f);
            ShelfSlab(CarRight,17,0,timber,3.18f);
            Solid("Silk catch",(-4.16f+ClothEnd)/2,ClothLevel-.13f,4.56f,.26f);
            landingSilk=Group("Silk catch fringe",-1.88f,ClothLevel);
            Piece(silk,1,-18,0,-1.02f,4.6f,2.28f,Color.white).transform.SetParent(landingSilk,false);
            foreach(float x in new[]{-4.01f,.19f})
            {
                Rail(x,-1.96f,.07f,3,Ink,-31);
                Piece(drum,1,-29,x,-.61f,.43f,.43f,dim);
            }
            Solid("Inside left leg",-4.32f,-4.9f,.38f,9.5f);
            Piece(timber,1,-39,-6,-5.02f,8.02f,3.72f,distant,77);
            ShelfSlab(-4.18f,-.66f,MillFloor,rolls,2.04f);
            ShelfSlab(-.66f,2.5f,MillFloor,cushion,1.64f);
            ShelfSlab(2.5f,5.5f,Pit,timber,1.97f);
            ShelfSlab(5.5f,CarLeft,MillFloor,rolls,1.73f);
            ShelfSlab(CarLeft,CarRight,MillFloor,timber,1.4f);
            ShelfSlab(CarRight,13.3f,MillFloor,cushion,1.58f);
            ShelfSlab(13.3f,17.2f,MillFloor,rolls,1.8f);
            Rail(6.4f,-10.15f,22,2.4f,Ink,-35);
            Piece(joist,1,-32,8.52f,-9.61f,11.75f,2.24f,distant);
            Piece(joist,1,-33,-1.49f,-9.49f,8.69f,2.12f,distant);
            Piece(basket,1,-33,12.88f,-3.19f,1.98f,1.57f,distant);
            Piece(bolts,1,-34,15.09f,-2.99f,3.87f,2.39f,distant);
            Rail(18.95f,-2,4,25,Ink,-44);
            Solid("East wall",17.25f,-2,.5f,23);
            Piece(archArt,1,-32,16.2f,1.4f,2.79f,2.93f,dim);
            Shine(16.2f,2.43f,Lilac,1.9f);

            motor=Piece(drum,1,-17,MotorX,Pit+.68f,1.48f,1.48f,dim).transform;
            knot=Piece(Cut(details,0,0,1f/3,.5f),1,-7,MotorX,Pit+.66f,1.88f,1.46f,Color.white);
            foreach(float x in new[]{CarLeft+.14f,CarRight-.14f})
            {
                Rail(x,-1.6f,.12f,13.2f,Ink,-38);
                Rail(x,-1.6f,.047f,13.2f,new Color(.52f,.36f,.46f),-37);
                Piece(drum,1,-35,x,3.45f,.74f,.74f,dim);
            }
            cage=Group("Mill cage",0,0);
            Piece(cab,1,-14,CarCentre,.69f,2.48f,2.4f,Color.white).transform.SetParent(cage,false);
            indicator=Piece(lamp,1,-14,7.44f,MillFloor+.49f,.62f,1.04f,Color.white);
            carDeck=Solid("Mill lift",CarCentre,-.1f,CarRight-CarLeft,.2f);
            leftGate=Solid("Bridge gate",CarLeft-.06f,.92f,.12f,1.88f);
            rightGate=Solid("Exit gate",CarRight+.06f,.92f,.12f,1.88f);
            clothBridge=Solid("Return ribbon",(TableEnd+CarLeft)/2,-.11f,CarLeft-TableEnd,.22f);
            road=Group("Unrolling fabric",CarLeft,0);
            float span=(CarLeft-TableEnd)/3;
            for(int i=0;i<3;i++)
                Piece(silk,1,-18,-span*(i+.5f),-.44f,span+.04f,1,dim).transform.SetParent(road,false);
            foreach(float x in new[]{CarLeft,CarRight})
            {
                var bar=Group("Station rail",x,0);
                Rail(0,.64f,.11f,1.28f,Ink,-9,bar);
                Rail(0,.64f,.063f,1.28f,new Color(.75f,.41f,.33f),-8,bar);
                Piece(drum,1,-7,0,1.29f,.28f,.28f,dim).transform.SetParent(bar,false);
                stationRails.Add(bar);
            }
            localGlow=Halo("Reflected light",new Color(1,.43f,.52f,.18f),3.8f);
            localGlow.sortingOrder=-4;
        }
    }
}
