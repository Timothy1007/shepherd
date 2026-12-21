using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;
using C = UnityEngine.Color;

namespace PetProto.Study
{
    // Painted backdrop beyond the playable rim: salt basin and distant escarpments.
    public sealed partial class PlateauStudy
    {
        void SaltBasin()
        {
            // A distant, non-walkable catchment. Fade into the base of the east cliff.
            float Shore(float x,float z)
            {
                float u=(x-57)/16, v=(z-14)/10;
                return u*u+v*v+.39f*(Noise(x*.22f,z*.21f)-.5f);
            }
            V Point(float x,float z)
            {
                float d=Shore(x,z);
                float rise=SmoothStep(0,1,InverseLerp(1,1.8f,d));
                float relief=Noise(x*.078f,z*.094f)*1.55f+Noise(x*.32f,z*.29f)*.22f;
                return P(x,-12.48f+rise*relief*SmoothStep(0,1,InverseLerp(25,34,x)),z);
            }
            C Sand(float x,float z)
            {
                float d=Shore(x,z);
                var ochre=C.Lerp(Paint(0x98543d),Paint(0xdaa057),Noise(x*.16f,z*.19f));
                var pink=C.Lerp(Paint(0xc77d77),Paint(0xffcea3),Clamp01(d));
                return C.Lerp(pink,ochre,SmoothStep(0,1,InverseLerp(1,1.25f,d)));
            }
            for(int x=23;x<108;x++)
                for(int z=-62;z<86;z++)
                {
                    Face(Point(x,z),Point(x,z+1),Point(x+1,z+1),Sand(x,z),Sand(x+1,z+1),Point(x+1,z));
                    colors[colors.Count-3]=Sand(x,z+1);
                    colors[colors.Count-1]=Sand(x+1,z);
                }
            for(int i=0;i<195;i++)
            {
                var p=Point(R(31,74),R(-30,45));
                if(Shore(p.x,p.z)<1.35f)continue;
                float s=R(.42f,1.2f);
                Branch(p-U*.2f,p+U*s,.12f*s,.06f*s,Paint(0x764e38));
                Form(p+U*s,1.2f*s,.88f*s,.48f*s,Paint(0x87813d),.8f,0,7,.23f);
            }
            Flush("D • Salt basin");
        }

        void DressHorizon()
        {
            SaltBasin();
            // Recessive stepped silhouettes beyond the playable rim. No gameplay colliders.
            // The V4.2 greybox moves the west rim 40 m out and slants the south rim; the silhouettes follow both.
            float west=PetRedEarth.WestShift.x;
            for(int i=PetRedEarth.WestV42 ? -6 : 0;i<11;i++)
            {
                float x=-35+i*6.4f;
                float rim=PetRedEarth.WestV42 ? PetRedEarth.SouthLimit(x)-8.5f : -29;
                var south=AtGround(x,rim-R(0,3));
                if(PetRedEarth.RiverDist(south)>6)
                {
                    var channel=PetRiver.Lc(south);
                    float side=channel.z-PetRiver.Bend(channel.x);
                    if(Abs(side)<8)
                    {
                        channel.z=PetRiver.Bend(channel.x)+Mathf.Sign(side)*8;
                        var site=PetRiver.W(channel);
                        south=AtGround(site.x,site.z);
                    }
                    Mesa(south-U*.8f,R(3,5),3,R(2,5));
                }
                if(i<0)continue;
                var westSite=AtGround(west-36-R(0,2),-28+i*5.3f);
                Mesa(westSite-U*1.2f,4,R(3,5),R(3,7));
            }
            // Lowland shelves and isolated flat-topped hills on the way to the salt lake.
            for(int i=0;i<16;i++)
            {
                var p=P(R(32,41),-12.61f,-34+i*5.6f);
                Form(p,R(4,8),R(3,6),R(.6f,1.6f),Paint(0xb56542),.76f,R(-.5f,.5f),13);
                if(i%3==1) Mesa(p,R(2,4),R(2,4),R(3,6));
            }
            if(PetGame.VistaPreview)
            {
                // Curved outer escarpment hides the straight edges of the lowland.
                for(int i=0;i<31;i++)
                {
                    float angle=-1.52f+i*.106f;
                    float range=R(53,60);
                    var at=P(Cos(angle)*range,-13,Sin(angle)*range);
                    float h=R(10,18);
                    Form(at,10,9,h,Paint(0x995343),.68f,angle,13);
                    Form(at+U*(h-.4f),8,7,1.1f,Paint(0xcc8551),.64f,angle,13);
                }
            }
            Flush("D • Distant escarpments");
        }
    }
}
