using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;
using C = UnityEngine.Color;

namespace PetProto.Study
{
    // Painted dressing for the whole-region greybox (PetGreybox).
    public sealed partial class PlateauStudy
    {
        void DressRegion(Transform map)
        {
            var start=PetGreybox.StartPos;
            for(int i=0;i<14;i++)
            {
                float a=i*2.4f;
                V p=AtGround(start.x+Cos(a)*R(5,19),start.z+Sin(a)*R(5,19));
                if(Abs(p.y-start.y)>2 || (p-PetGreybox.WorkshopC).sqrMagnitude<36) continue;
                if(i%3==0)Acacia(p.x,p.z,.86f);
                else Form(p-U*.13f,R(.55f,1.39f),.65f,R(.45f,1.1f),Paint(0xd98152));
            }
            Flush("D • Upper plateau");
            // Tile the larger route study to keep off-screen vegetation culled.
            for(int x=-160;x<160;x+=40)for(int z=-125;z<125;z+=42)
            {
                for(int i=0;i<155;i++)
                {
                    V p=AtGround(x+R(0,40),z+R(0,42));
                    if(p.y<-.25f)continue;
                    Tuft(p-U*.05f,R(.25f,.68f),false,R()<.11f);
                    if(i%5==0)Gravel(p);
                }
                Flush("D • Regional grass");
            }
            foreach(Transform t in map)
            {
                if(t.name=="TreeCol"||t.name=="BaobabCol")
                {
                    Acacia(t.position.x,t.position.z,t.name=="BaobabCol"?1.55f:R(.8f,1.18f));
                    if(verts.Count>60000) Flush("D • Regional grove");
                }
                if(t.name=="WorkshopRock"){
                    t.GetComponent<Renderer>().enabled=false;
                    Mesa(t.position-U*7,9,5,15);
                }
            }
            Flush("D • Regional cliffs");
            // Scattered ledges rooted on steep terrain. Never block flat routes or bridge decks.
            for(int x=-155;x<156;x+=24)for(int z=-120;z<120;z+=24)
            {
                for(int i=0;i<16;i++){
                    V p=AtGround(x+R(0,23),z+R(0,23));
                    float dy=Max(AtGround(p.x+1.6f,p.z).y,AtGround(p.x,p.z+1.6f).y)-p.y;
                    if(dy>2.4f) Mesa(p-U*.35f,1.36f,1.35f,Min(5f,dy));
                }
                if(verts.Count>20000)Flush("D • Regional ledges");
            }
            if(verts.Count>0)Flush("D • Regional ledges");
        }
    }
}
