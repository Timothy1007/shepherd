using UnityEngine;

namespace PetProto
{
    public static partial class PetRiver
    {
        // A falling front follows y = gt² / 2. After impact the same clock drives
        // the expanding pool and the downstream colour front.
        sealed class Sheet
        {
            readonly Vector3[] vertices;
            readonly Color[] colours;
            readonly Mesh mesh;
            readonly int columns, rows;
            readonly GameObject go;
            readonly MaterialPropertyBlock surface=new MaterialPropertyBlock();
            readonly Vector3[] normals;
            public Sheet(Transform root,string label,int width,int length)
            {
                columns=width; rows=length;
                vertices=new Vector3[(width+1)*(length+1)];
                colours=new Color[vertices.Length];
                normals=new Vector3[vertices.Length];
                for(int i=0;i<normals.Length;i++) normals[i]=label.StartsWith("Spring") ? Vector3.left : Vector3.up;
                int[] indices=new int[length*width*12];
                int q=0;
                for(int i=0;i<length;i++)
                    for(int j=0;j<width;j++)
                    {
                        int a=i*(width+1)+j,b=a+1,c=a+width+1,d=c+1;
                        foreach(int n in new[]{a,b,c,c,b,d,c,b,a,d,b,c}) indices[q++]=n;
                    }
                mesh=new Mesh{name=label};
                mesh.MarkDynamic();mesh.vertices=vertices;mesh.triangles=indices;mesh.normals=normals;
                go=new GameObject(label);go.transform.SetParent(root,false);
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial=rockMat;
                surface.SetFloat("_RiverWater",1);
                go.GetComponent<Renderer>().SetPropertyBlock(surface);
            }

            public void Draw(float clock,float elapsed,int fall,float start,float end,bool low)
            {
                bool curtain=fall>=0;
                bool feeder=fall==-2;
                if(!curtain)
                {
                    surface.SetFloat("_ShelfAsh",feeder ? (elapsed<0 ? 1 : 0) : 0);
                    go.GetComponent<Renderer>().SetPropertyBlock(surface);
                }
                float time=elapsed-.17f*fall;
                if(curtain && time<=0){go.SetActive(false);return;}
                if(!go.activeSelf) go.SetActive(true);

                float drop=Mathf.Min(8.08f-1.53f*Mathf.SmoothStep(0,1,(elapsed-1.1f)/1.2f),9.4f*time*time);
                for(int i=0;i<=rows;i++)
                {
                    float t=(float)i/rows;
                    float upstreamX=Mathf.Lerp(start,end,t);
                    float line=feeder ? SpringLine(upstreamX) : 0;
                    float ford=Ford(upstreamX);
                    float center=FordLine(upstreamX);
                    for(int k=0;k<=columns;k++)
                    {
                        int n=i*(columns+1)+k;
                        float u=2f*k/columns-1;
                        if(feeder)
                        {
                            float edge=Mathf.Abs(u);
                            float swell=Mathf.Sin(upstreamX*6+clock*4+u*3);
                            vertices[n]=new Vector3(upstreamX,SpringLevel(upstreamX)+.025f*swell,
                                line+u*(1.33f+.09f*Mathf.Sin(upstreamX*2)));
                            colours[n]=Color.Lerp(new Color(.08f,.52f,.58f),new Color(.84f,.96f,.92f),
                                .12f+.13f*swell+.46f*Mathf.Pow(edge,6));
                        }
                        else if(curtain)
                        {
                            float y=t*drop;
                            float phase=clock*6-4*Mathf.Sqrt(y+.01f)+fall*2;
                            float flare=Mathf.Exp(-2*(drop-y));
                            float width=(fall==0?.69f:.285f)*(1-.24f*t+.35f*flare);
                            float z=(fall==0?0:fall==1?.93f:-.97f)+u*width+.065f*Mathf.Sin(phase+u*3);
                            float x=Length-.77f-.16f*Mathf.Sqrt(y)-.38f*flare+.09f*Mathf.Sin(phase+u*5);
                            vertices[n]=new Vector3(x,7.64f-y,z);
                            float foam=Mathf.Pow(Mathf.Abs(u),5)+flare+.14f*Mathf.Sin(phase*2+u*9)+.22f*Mathf.Pow(Mathf.Abs(Mathf.Sin(phase*.57f+u*10)),8);
                            colours[n]=Color.Lerp(new Color(.23f,.69f,.76f),new Color(.92f,1,.95f),.24f+foam);
                        }
                        else
                        {
                            float x=Mathf.Lerp(start,end,t),z=u*(HalfW+.04f);
                            float d=Mathf.Sqrt((Extension+19.56f-x)*(Extension+19.56f-x)+z*z*.62f);
                            float wave=Mathf.Sin(5*x+3*z+clock*2.5f)+.55f*Mathf.Sin(11*z-4*x+clock*3.3f);
                            float front=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,1.2f,elapsed-.93f-d*.25f));
                            float tint=front;
                            if(low && start>PoolA-1) tint=Mathf.Max(tint,.34f*Mathf.Clamp01(1-d/6));
                            float ripple=Mathf.Sin(11*d-clock*5+wave);
                            float froth=front*Mathf.Clamp01((1.75f-d)*.82f+.28f*ripple+.18f*wave);
                            float bank=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.86f,1,Mathf.Abs(u)));
                            froth+=bank*(.14f+.12f*wave)+front*.14f*Mathf.Max(0,ripple);
                            float shore=ford*Mathf.Clamp01(1-Mathf.Abs(Mathf.Abs(z-center)-.83f)*6);
                            float height=Mathf.Lerp(WaterY,FloodY,front)+.026f*wave+.16f*froth;
                            froth+=shore*.64f*(1-front)+.35f*bank;
                            if(start>7 && end<=PoolA) height-=(1-front)*(1-ford)*.6f;
                            vertices[n]=new Vector3(x,height,z);
                            var body=Color.Lerp(new Color(.205f,.255f,.31f),new Color(.09f,.55f,.64f),tint);
                            colours[n]=Color.Lerp(body,new Color(.89f,.97f,.94f),froth+Mathf.Max(0,wave-1.21f)*.6f+.04f*wave);
                        }
                    }
                }
                mesh.vertices=vertices;mesh.colors=colours;mesh.RecalculateBounds();
            }
        }

        static Sheet[] sheets;
        static Transform[] spray;
        static void BuildFlow(Transform root)
        {
            sheets=new Sheet[8];
            for(int i=0;i<3;i++) sheets[i]=new Sheet(root,"Spring veil "+i,8,32);
            sheets[3]=new Sheet(root,"Quiet first pool",24,18);
            sheets[4]=new Sheet(root,"Waterfall basin",32,32);
            sheets[5]=new Sheet(root,"Runoff",28,136);
            sheets[6]=new Sheet(root,"Outflow",20,14);
            sheets[7]=new Sheet(root,"Headwater",18,73);
            spray=new Transform[42];
            for(int i=0;i<spray.Length;i++)
            {
                var b=new Masonry();
                b.Block(Vector3.zero,new Vector3(.048f,.105f,.048f),0xD9F6EE,37*i);
                spray[i]=b.Finish(root,"Spindrift",Vector3.zero).transform;
            }
            Flow(0,-1,false);
        }
        public static void Flow(float clock,float elapsed,bool low)
        {
            for(int i=0;i<3;i++) sheets[i].Draw(clock,elapsed,i,0,0,low);
            sheets[3].Draw(clock,elapsed,-1,Chasm1A-.3f,Chasm1B+.3f,low);
            sheets[4].Draw(clock,elapsed,-1,PoolA-.3f,Length,low);
            sheets[5].Draw(clock,elapsed,-1,Chasm1B+.3f,PoolA-.3f,low);
            sheets[7].Draw(clock,elapsed,-2,Length-.82f,Length+19,low);
            if(elapsed>0) sheets[6].Draw(clock,elapsed,-1,0,Chasm1A-.3f,low);
            for(int i=0;i<spray.Length;i++)
            {
                var p=spray[i];
                bool visible=elapsed>1+i*.009f;
                if(p.gameObject.activeSelf!=visible)p.gameObject.SetActive(visible);
                if(!visible)continue;
                float t=Mathf.Repeat(clock*(.9f+.1f*(i%6))+i*.615f,1);
                float surface=Mathf.Lerp(WaterY,FloodY,Mathf.SmoothStep(0,1,(elapsed-1)/1.2f));
                p.localPosition=new Vector3(Extension+19.34f-t*(.8f+i%4*.42f),surface+4*t*(1-t)*(.36f+.15f*(i%6)),Mathf.Sin(i*75)*(1.2f+t*.65f));
                p.localScale=Vector3.one*(1-t*t);
            }
        }
    }
}
