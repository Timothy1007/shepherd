using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    // Built in mural-local space. PetMural transforms the batch once, alongside its painted slots.
    internal static class ValleyArt
    {
        public static void BuildCliff(Transform root, List<Vector3> v, List<Color> colors, List<int> triangles)
        {
            var rng = new System.Random(1826);
            float floor = PetMural.Floor;
            float Jitter() => (float)rng.NextDouble() - .5f;
            void Face(Vector3 a, Vector3 b, Vector3 c, Color tint)
            {
                int start = v.Count;
                v.Add(a); v.Add(b); v.Add(c);
                triangles.Add(start); triangles.Add(start+1); triangles.Add(start+2);
                colors.Add(tint); colors.Add(tint); colors.Add(tint);
            }

            // Chamfered ledges with a darker seam and a sun-bleached lip.
            void Ledge(float x, float z, float bottom, float w, float d, float h, Color tint)
            {
                float cut = Mathf.Min(.62f, Mathf.Min(w,d)*.23f);
                float a=w*.5f, b=d*.5f;
                var corners = new [] {
                    new Vector2(-a+cut,-b), new Vector2(a-cut,-b), new Vector2(a,-b+cut),
                    new Vector2(a,b-cut), new Vector2(a-cut,b), new Vector2(-a+cut,b),
                    new Vector2(-a,b-cut), new Vector2(-a,-b+cut)
                };
                var origin = new Vector3(x,floor+bottom,z);
                var lower = new Vector3[8];
                var upper = new Vector3[8];
                for (int i=0; i<8; i++)
                {
                    var p=corners[i];
                    if (bottom > PetMural.WallH || z > 1)
                        p+=new Vector2(Jitter()*w*.095f,Jitter()*d*.095f);
                    lower[i]=origin + new Vector3(p.x*.97f,0,p.y*.96f);
                    upper[i]=origin + new Vector3(p.x,h*.85f,p.y);
                }
                var cap=origin+Vector3.up*h;
                for (int i=0;i<8;i++)
                {
                    int j=(i+1)%8;
                    var left=Vector3.Lerp(upper[i],cap,.075f);
                    var right=Vector3.Lerp(upper[j],cap,.075f);
                    left.y=right.y=cap.y;
                    var side=tint*(.90f+.09f*Jitter());
                    Face(lower[i],upper[i],upper[j],side);
                    Face(lower[i],upper[j],lower[j],side);
                    Face(upper[i],left,right,tint);
                    Face(upper[i],right,upper[j],tint);
                    Face(left,cap,right,tint*1.08f);
                }
            }
            Color shade = new Color32(145,62,43,255), sun = new Color32(226,133,76,255);
            float step=PetMural.WallH/5;
            for(int i=0;i<5;i++)
                Ledge(0,.03f,i*step-.02f,PetMural.WallW+Jitter()*.22f,PetMural.WallD+.04f,
                    step+.04f,Color.Lerp(shade,sun,.15f+i*.13f));
            Ledge(.04f,0,PetMural.WallH-.04f,7.46f,1.65f,.32f,sun);

            // Solid backing stays behind the paintable face and leaves the northern entry clear.
            void Mesa(float x,float z,float w,float d,float h,int layers)
            {
                float y=-.28f;
                for(int i=0;i<layers;i++)
                {
                    float k=(float)i/layers;
                    float thickness=(h-y)/(layers-i)*(i==layers-1 ? 1 : 1+.6f*Jitter());
                    float width=w*(1-.23f*k+.18f*Jitter());
                    Ledge(x+.27f*Jitter(),z,y,width,d*(1-.16f*k+.08f*Jitter()),thickness+.05f,
                        Color.Lerp(shade,sun,.19f+.67f*k+.18f*Jitter()));
                    y+=thickness;
                }
                Ledge(x,z,h-.04f,w*.84f,d*.88f,.23f,sun);
                for(int i=0;i<4;i++)
                    Ledge(x+Jitter()*w*.55f,z+Jitter()*d*.5f,h+.12f,.22f+.18f*i,.24f+.09f*i,.13f+.045f*i,sun*.86f);
                PetArt.Solid(root,"ValleySandstone",PetMural.ToWorld(new Vector3(x,floor+h*.5f,z)),
                    new Vector3(w*.95f,h,d*.94f),PetMural.WallYaw);
            }
            Mesa(-2.15f,1.83f,3.1f,2.65f,3.45f,5);
            Mesa(-.15f,2.1f,3.17f,3.25f,4.12f,6);
            Mesa(2.38f,1.62f,2.55f,2.35f,3.23f,5);
            // Low worn stepping stones keep the middle of the three pits open.
            for(int i=0;i<6;i++)
                Ledge(-.35f-i*.27f,-1.84f-i*.61f,-.045f,.64f+.12f*Jitter(),.36f,.075f,
                    new Color32(217,142,91,255));
        }
    }
}
