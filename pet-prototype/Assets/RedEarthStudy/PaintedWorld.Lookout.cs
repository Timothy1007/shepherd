using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;
using C = UnityEngine.Color;

namespace PetProto.Study
{
    // Painted dressing for 01/02: the cave mouth rocks, lookout rim and hoof trail (owner: Claude, see AGENTS.md 2.1).
    public sealed partial class PlateauStudy
    {
        void DressLookout()
        {
            var camp=AtGround(-23.52f,9.76f);
            int start=verts.Count;
            Jar(0,0,.78f);Jar(-.44f,-.12f,.53f);
            Place(start,camp,Quaternion.identity);
            PetArt.SolidCylinder(transform,"CampJars",camp,.31f,.72f);
            for(int i=0;i<10;i++)
            {
                float x=-17-i*.45f;
                var p=AtGround(x,4.19f);
                Form(p-U*.15f,R(.19f,.48f),R(.18f,.35f),R(.23f,.47f),Paint(0xc8784a),.6f,0,9);
            }
            for(int j=0;j<8;j++)
            {
                var p=AtGround(-16.95f,4.5f+j*.78f);
                if(Abs(p.z-6.25f)<1.15f)continue;
                Form(p-U*.1f,.27f,.41f,R(.24f,.48f),Paint(0xd18256),.67f,0,9);
            }
            var mouth=PetRedEarth.MouthC+U*PetRedEarth.MouthFloor;
            foreach(float side in new[]{-1f,1f})
            {
                for(int j=0;j<4;j++)
                {
                    V basePt=mouth+P(side*(1.9f+.09f*Sin(j*4)),j*.73f-.25f,.08f);
                    Form(basePt,.89f,.69f,1.02f,Paint(j%2==0?0xa95337:0xbd6842),.46f,0,12,.065f);
                }
                Form(mouth+P(side*2.69f,-.26f,.16f),.98f,.87f,1.53f,Paint(0xb45939),.53f);
                PetArt.Solid(transform,"Sandstone jamb",mouth+P(side*2.23f,1.1f,.03f),P(2.13f,2.6f,1.09f));
            }
            Form(mouth+P(0,2.35f,.09f),2.6f,.81f,.74f,Paint(0xc06b44),.38f,0,17,.04f);
            Form(mouth+P(-.65f,3.17f,.42f),2.02f,.73f,1.21f,Paint(0xa85439),.48f,0,15,.045f);
            Form(mouth+P(-2.02f,-.24f,-.47f),.83f,.49f,.93f,Paint(0xaf5738),.44f);
            Form(mouth+P(-1.09f,3.83f,.77f),1.68f,.8f,1.41f,Paint(0x9e5137),.55f,0,13,.045f);
            Flush("D4 • Lookout rim");
            V foot=PetRedEarth.Waystone;
            start=verts.Count;
            Form(P(0,-.13f,0),.98f,.59f,.41f,Paint(0x914335));
            Form(P(0,.18f,0),.69f,.35f,1.32f,Paint(0xbf6a44),.36f,0,14,.04f);
            Form(P(0,1.41f,0),.78f,.48f,.22f,Paint(0xe1975d),.49f);
            for(int i=-1;i<=1;i++)
                for(int side=-1;side<=1;side+=2)
                    Form(P(i*.33f+side*.055f,.72f+.1f*i,-.375f),.048f,.045f,.22f,Paint(0xffde92),.9f,0,8);
            Place(start,foot,PetMural.WallRot);
            PetArt.Solid(transform,"Waystone",foot+U*.76f,P(1.46f,1.62f,.83f),PetMural.WallYaw);
            for(int i=0;i<15;i++)
            {
                var p=AtGround(-22.85f+.22f*Sin(i),-6.45f-.49f*i);
                Form(p-U*.075f,.22f,.17f,.2f,Paint(0xecac67),.72f,i,8);
            }
            Flush("D4 • Hoof trail");
        }
    }
}
