using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;
using C = UnityEngine.Color;

namespace PetProto.Study
{
    // 獨立美術試景。所有頂點都使用場景座標，避免修改正式高原的地形或互動。
    public sealed partial class PlateauStudy : MonoBehaviour
    {
        readonly System.Random random = new System.Random(1826);
        float R(float a=0, float b=1) => Mathf.Lerp(a,b,(float)random.NextDouble());
        static V P(float x,float y,float z) => new V(x,y,z);
        static readonly V U=V.up, X=V.right, Z=V.forward;
        static C Paint(int hex,float gain=1,float alpha=1) {
            C c=new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
            c=c.linear*gain; c.a=alpha;return c;
        }
        static C Tone(C c,float f){float a=c.a;c*=f;c.a=a;return c;}
        readonly List<V> verts=new List<V>(), normals=new List<V>();
        readonly List<C> colors=new List<C>();
        readonly List<int> tris=new List<int>();
        readonly List<Mesh> generated = new List<Mesh>();
        Material mat;
        Camera cam;
        Light sun;
        V aim;
        float zoom;
        void Face(V a,V b,V c,C col,C end,V? fourth=null) {
            int j=verts.Count;V n=V.Cross(b-a,c-a).normalized;
            verts.Add(a);verts.Add(b);verts.Add(c);
            normals.Add(n);normals.Add(n);normals.Add(n);
            colors.Add(col);colors.Add(col);colors.Add(end);
            tris.Add(j);tris.Add(j+1);tris.Add(j+2);
            if(fourth.HasValue){verts.Add(fourth.Value);normals.Add(n);colors.Add(end);
                tris.Add(j);tris.Add(j+2);tris.Add(j+3);}
        }
        // Fourth UV channel is shared by colour, contours, depth and shadow passes.
        readonly List<Vector4> motion=new List<Vector4>();
        void MarkWind(int start,V root,float height,bool tree)
        {
            if(!world || large)return;
            while(motion.Count<start)motion.Add(Vector4.zero);
            for(int i=start;i<verts.Count;i++)
            {
                float h=Clamp01((verts[i].y-root.y)/height);
                motion.Add(new Vector4(root.x,root.z,tree ? SmoothStep(0,1,InverseLerp(.35f,1,h)) : h*h,tree?72:71));
            }
        }
        void Flush(string name) {
            var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            g.transform.SetParent(transform,false);
            var m=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            generated.Add(m);
            m.SetVertices(verts);m.SetNormals(normals);m.SetColors(colors);m.SetTriangles(tris,0);
            if(motion.Count>0)
            {
                while(motion.Count<verts.Count)motion.Add(Vector4.zero);
                m.SetUVs(3,motion);
                motion.Clear();
                var bounds=m.bounds;bounds.Expand(.6f);m.bounds=bounds;
            }
            g.GetComponent<MeshFilter>().sharedMesh=m;
            g.GetComponent<MeshRenderer>().sharedMaterial=mat;
            verts.Clear();normals.Clear();colors.Clear();tris.Clear();
        }
        // 不規則圓角輪廓，每層沿用前一圈的切角，避免山頂往中心放射。
        static float Round(float a,float power)=>Sign(a)*Pow(Abs(a),power);
        void Form(V p,float rx,float rz,float height,C color,float power=.69f,float rot=0,int count=11,float rough=.1f) {
            V[] edge=new V[count],prev=new V[count],row=new V[count];
            float[] wave=new float[count];
            for(int i=0;i<count;i++){
                float t=2*PI*(i+R(-.22f,.22f))/count;
                float x=Round(Cos(t),power)*rx,z=Round(Sin(t),power)*rz;
                edge[i]=P(x*Cos(rot)-z*Sin(rot),0,z*Cos(rot)+x*Sin(rot))*R(1-rough,1+rough);
                wave[i]=R(-rough,rough);
            }
            float lean=R(-.13f,.13f),slope=R(-.09f,.09f);
            for(int k=0;k<4;k++){
                float y=k==0?0:k==1?.19f:k==2?.81f:1;
                float w=k==0?.86f:k==1?1:k==2?.96f:.78f;
                for(int i=0;i<count;i++)row[i]=p+edge[i]*w+P(lean*rx*y,(y+wave[i]*.52f+slope*edge[i].x/rx)*height,0);
                if(k>0)for(int i=0;i<count;i++){
                    int j=(i+1)%count;C col=Tone(color,R(.94f,1.06f));
                    Face(prev[j],prev[i],row[i],Tone(col,k==1?.47f:k==2?.72f:1),Tone(col,k==3?1.19f:1),row[j]);
                }
                var swap=prev;prev=row;row=swap;
            }
            C top=Tone(color,1.16f);
            for(int i=2;i<count;i++) Face(prev[0],prev[i],prev[i-1],top,top);
        }
        void Ridge(float x,float z,float rx,float rz,float h,bool landing=false){
            float y=-.46f,angle=R(-.42f,.42f);
            int[] hues={0x98483b,0xb45940,0xc36847,0xda8153,0xe69862};
            while(y<h-.04f){
                float t=Max(0,y/h),w=(1-.22f*t)*R(.96f,1.05f);
                float dy=Min(h-y,R(.38f,1.25f));
                V pos=P(x,y,z);
                Form(pos,rx*w,rz*w,dy+.075f,Paint(hues[(int)(t*4)],R(.87f,1.1f)),.55f,angle,15,.085f);
                if(dy>.6f)Form(pos+U*dy*.68f,rx*w*1.015f,rz*w*1.015f,dy*.18f,Paint(0xe18b59),.56f,angle,15,.06f);
                x+=R(-.08f,.08f);z+=.055f;y+=dy;
            }
            Form(P(x,h-.08f,z),rx*.85f,rz*.85f,.31f,Paint(0xe89d6d),.54f,angle,15);
            // Keep the walking surface clear of pebble and grass colliders.
            if(landing)return;
            var saved=new System.Random((int)((x+19)*452+z*32));
            for(int i=0;i<9;i++){
                float s=R(.08f,.33f);
                float dx=R(-.53f,.53f),dz=R(-.43f,.43f);
                if(i<4){dx=dx*.46f-.27f;dz=dz*.45f+.19f;}
                s*=i==0?1.93f:i<4?.88f:.37f;
                Form(P(x+dx*rx,h+.18f,z+dz*rz),s*1.55f,s,s*.75f,Paint(0xc67c51,R(.76f,1.15f)),.74f,angle+.4f);
            }
            for(int i=0;i<7;i++){
                float d=(float)saved.NextDouble();
                V a=P(x+rx*(.12f+.43f*d),h+.235f,z+rz*(.31f-.12f*d));
                Tuft(a,.18f+.26f*d,false,false);
            }
        }
        static float Noise(float x,float z){
            float Cell(int a,int b){
                uint h=unchecked((uint)(a*374761393+b*668265263));
                h=unchecked((h^(h>>13))*1274126177u);
                return ((h^(h>>16))&65535)/65535f;
            }
            int ix=FloorToInt(x),iz=FloorToInt(z);
            float t=SmoothStep(0,1,x-ix);
            return SmoothStep(Lerp(Cell(ix,iz),Cell(ix+1,iz),t),Lerp(Cell(ix,iz+1),Cell(ix+1,iz+1),t),z-iz);
        }
        static float Stream(float z)=>6.1f+Sin(z*.53f)*.93f+z*.14f;
        static float Trail(float z)=>-1.4f+Sin(z*.6f)*1.5f;
        static float H(float x,float z){
            float bank=SmoothStep(0,1,Clamp01((Abs(x-Stream(z))-1.18f)/1.35f));
            return -.64f+bank*(.67f+.13f*Sin(x*.84f+z*.38f)+.11f*Sin(z*1.2f)*Cos(x*.47f)+.3f*Noise(x*.4f+10,z*.4f));
        }
        static V Ground(float x,float z)=>P(x,H(x,z),z);
        static C Soil(V p){
            float x=p.x,z=p.z;
            float road=Clamp01(1.65f-Abs(x-Trail(z))+.34f*Sin(z*2.1f+x));
            float grain=Noise(20+x*.68f,10+z*.78f);
            C c=C.Lerp(Paint(0xad5038),Paint(0xe49356),grain);
            c=C.Lerp(c,Paint(0xf4b778),road*.83f);
            c=C.Lerp(c,Paint(0x8b653a),Clamp01((1.5f-p.y*4)*.49f));
            return Tone(c,.84f+.23f*grain);
        }
        void Land(){
            for(int i=-84;i<84;i++)for(int j=-60;j<96;j++){
                float x=i*.25f,z=j*.25f;
                V a=Ground(x,z),b=Ground(x,z+.25f),c=Ground(x+.25f,z+.25f),d=Ground(x+.25f,z);
                Face(a,b,c,Soil(a),Soil(c),d);
            }
            Flush("赤土 • 砂徑與沖積岸");
            for(int i=-75;i<110;i++)for(int j=-15;j<15;j++){
                V Water(int l,int k)=>P(Stream(l*.2f)+k*.15f,-.225f,l*.2f);
                C Pool(int k)=>C.Lerp(Paint(0x256875,1,.5f),Paint(0x91d7af,1,.5f),Pow(Abs(k/12f),2));
                Face(Water(i,j),Water(i+1,j),Water(i+1,j+1),Pool(j),Pool(j+1),Water(i,j+1));
            }
            Flush("復色後 • 碧水");
        }
        void Branch(V a,V b,float r,float tip,C color,int sides=7){
            V axis=(b-a).normalized;
            V u=V.Cross(axis,Abs(axis.z)>.85f?X:Z).normalized,v=V.Cross(axis,u);
            V Dir(float t)=>u*Cos(t)+v*Sin(t);
            for(int i=0;i<sides;i++){
                V d=Dir(i*2*PI/sides),e=Dir((i+1)*2*PI/sides);
                Face(a+d*r,a+e*r,b+e*tip,Tone(color,.75f),color,b+d*tip);
            }
        }
        void Acacia(float x,float z,float s){
            int first=verts.Count;
            V root=(world ? AtGround(x,z) : Ground(x,z))-U*.18f;
            bool grove=world && !large && PetGame.VistaPreview;
            float seed=Repeat(x*.337f-z*.72f,1);
            int leaf=0x98a441;
            if(grove)
                leaf=PetRedEarth.RiverDist(root)<5.5f ? 0x558463 :
                    seed<.24f ? 0xb29a43 : seed<.57f ? 0x808e3c : seed<.85f ? 0x9fa842 : 0x697e47;
            C wood=Paint(0x683832);
            V elbow=root+P(.42f,1.45f,.07f)*s,fork=root+P(.16f,2.29f,0)*s;
            Branch(root,elbow,.27f*s,.175f*s,wood);
            Branch(elbow,fork,.18f*s,.145f*s,wood);
            for(int i=0;i<7;i++){
                float t=i*2.4f+(grove ? seed*6 : 0);
                V dir=P(Cos(t),0,Sin(t));
                Branch(root+U*s*.6f,root+dir*.81f*s,.16f*s,.03f*s,wood);
                V start=i==0?elbow:fork;
                V joint=start+(dir*R(.67f,1.22f)+U*R(.22f,.82f))*s;
                Branch(start,joint,.128f*s,.078f*s,wood);
                for(int j=-1;j<=1;j++){
                    V end=joint+(dir*R(.56f,1.1f)+V.Cross(dir,U)*j*.64f+U*R(.54f,.97f))*s;
                    Branch(joint,end,.079f*s,.027f*s,wood);
                    if(grove && s<.64f && i%3==1)continue;
                    C green=grove ? Paint(leaf,R(.78f,1.14f)) : Paint(i%3==0?0x799343:0x98a441,R(.86f,1.06f));
                    Form(end-U*.14f*s,1.18f*s,.9f*s,.48f*s,Tone(green,.56f),.91f,t,11,.21f);
                    for(int m=0;m<5;m++){
                        V a=end+P(R(-.69f,.69f),R(.09f,.3f),R(-.54f,.54f))*s;
                        Form(a,.64f*s,.49f*s,R(.19f,.39f)*s,Tone(green,R(.81f,1.3f)),.88f,t,8,.24f);
                    }
                }
            }
            MarkWind(first,root,s*3.65f,true);
        }
        void Tuft(V p,float s,bool reed,bool flower){
            // Planted pockets replace generic scatter only on the workshop descent.
            if(world && !large && PetGame.VistaPreview && !reed && OnDescent(p))return;
            int first=verts.Count;
            C shade=Paint(reed?0x346758:0x925131);
            C tip=Paint(reed?0xafd262:0xf7c356,R(.71f,1.31f));
            if(world && !large && PetGame.VistaPreview && !reed)
            {
                float patch=Noise(p.x*.18f+6,p.z*.19f+12);
                shade=C.Lerp(Paint(0x8e4726),Paint(0x817335),patch);
                tip=C.Lerp(Paint(0xffcb6c),Paint(0xabb450),SmoothStep(0,1,InverseLerp(.38f,.76f,patch)));
                tip=Tone(tip,R(.76f,1.17f));
            }
            for(int i=0;i<10;i++){
                float t=R(0,6.28f);
                V dir=P(Cos(t),0,Sin(t)),w=V.Cross(dir,U)*s*.072f;
                V a=p+dir*s*R(0,.21f),b=a+(dir*.19f+U*R(.3f,.61f))*s;
                V c=b+(dir*R(.16f,.57f)+U*R(.06f,.54f))*s;
                Face(a-w,a+w,b+w*.66f,shade,tip,b-w*.66f);
                Face(b-w*.66f,b+w*.66f,c,tip,Tone(tip,1.19f));
            }
            if(flower){
                V bud=p+P(.07f,s*1.27f,.06f);
                Branch(p,bud,.013f,.009f,shade,4);
                Form(bud,.081f,.079f,.086f,Paint(0xffcb40,1,.12f),1,0,6);
            }
            MarkWind(first,p,s,false);
        }
        void Dress(){
            for(int i=0;i<2700;i++){
                float x=R(-13,13),z=R(-10,12),dist=Abs(x-Stream(z));
                if(new Vector2(x+3.55f,z+1.26f).sqrMagnitude<1.25f ||
                   new Vector2(x-1.4f,z+3.31f).sqrMagnitude<1.32f ||
                   new Vector2(x-3.28f,z+.9f).sqrMagnitude<1.5f)continue;
                if(z>1&&z<5&&x>-3&&x<4)continue;
                V p=Ground(x,z);
                if(p.y<-.31f)continue;
                bool path=Abs(x-Trail(z))<1.07f;
                if(i%4==0){
                    float r=R(.054f,.37f)*(path?.32f:1);
                    Form(p-U*r*.16f,r*1.24f,r*.9f,r*R(.4f,1.1f),Paint(dist<2.4f?0x7c6351:0xb36241,R(.74f,1.43f)),.75f,R(0,6),7);
                }
                if(path||Noise(x*.68f+12,z*.68f+10)<.49f)continue;
                bool reed=dist<2.38f;
                for(int k=0;k<4;k++){
                    V q=Ground(x+R(-.34f,.34f),z+R(-.33f,.33f));
                    Tuft(q-U*.043f,R(.14f,reed?.69f:.45f),reed,R()<.09f);
                }
            }
            Flush("岸草 • 金穗與碎石");
            Acacia(-6.15f,1.23f,.93f);Acacia(9.8f,5,.91f);Acacia(-1,10,1);
            Acacia(10,-5,.78f);Acacia(-10,-6,.74f);
            Flush("金合歡 • 傘形樹冠");
        }
        // 岩面上的赭色底繪、太陽及遷徙中的角獸。
        void Painting(){
            V origin=world ? P(-.22f,.24f,-.626f) : P(.68f,.36f,1.76f);
            V A(float x,float y,float depth=0)=>origin+P(x,y,-depth);
            C chalk=Paint(0xffdb91),ink=Paint(0x683436),red=Paint(0xb04429),blue=Paint(0x267477);
            void Dot(float x,float y,float r,C c,float depth=.055f){
                for(int i=0;i<24;i++){
                    float a=i*PI/12,b=(i+1)*PI/12;
                    Face(A(x,y,depth),A(x+Cos(b)*r,y+Sin(b)*r,depth),A(x+Cos(a)*r,y+Sin(a)*r,depth),c,c);
                }
            }
            void Line(float x,float y,float a,float b,float r,C c,float depth=.038f){
                V l=A(x,y,depth),h=A(a,b,depth),w=V.Cross(h-l,Z).normalized*r;
                Face(l+w,l-w,h-w,c,c,h+w);
            }
            for(int i=-28;i<28;i++){
                float x=i*.1f,low=.12f+R(0,.1f)+.23f*Pow(x/2.8f,6),top=2.39f+R(0,.11f)-.36f*Pow(x/2.8f,6);
                C sand=Paint(0xf1b879,R(.94f,1.04f));
                Face(A(x,low),A(x,top),A(x+.102f,top),sand,sand,A(x+.102f,low));
            }
            Dot(0,1.67f,.44f,red);Dot(0,1.67f,.335f,chalk,.063f);Dot(0,1.67f,.245f,red,.071f);
            for(int i=0;i<16;i++){
                float a=i*PI/8;
                Line(.48f*Cos(a),1.67f+.48f*Sin(a),.61f*Cos(a),1.67f+.61f*Sin(a),.028f,red);
            }
            for(int i=0;i<52;i++){
                float x=-2.6f+.1f*i;
                float River(float u)=>.58f+.105f*Sin(3*u);
                Line(x,River(x),x+.1f,River(x+.1f),.049f,blue);
                Line(x,River(x)-.132f,x+.1f,River(x+.1f)-.132f,.018f,ink);
                if(i%3==0&&Abs(x)>.77f)Dot(x,2.03f,.043f,red);
            }
            foreach(float x in new[]{-2.12f,-1.14f,1.1f,2.05f}){
                float y=1.12f+.09f*Sin(3*x),d=Sign(-x);
                Line(x-.25f,y,x+.25f,y+.04f*d,.111f,ink);
                Line(x+.19f*d,y,x+.36f*d,y+.36f,.064f,ink);
                Line(x+.32f*d,y+.35f,x+.51f*d,y+.32f,.058f,ink);
                for(int j=0;j<2;j++){
                    Line(x+.36f*d,y+.36f,x+(.06f+j*.17f)*d,y+.63f,.022f,ink);
                    Line(x-.17f+j*.34f,y,x-.25f+j*.48f,y-.29f,.029f,ink);
                }
            }
            if(world)Place(0,PetMural.WallC,PetMural.WallRot);
            Flush("長影族 • 逐水壁畫");
        }
        void Jar(float x,float z,float scale){
            V p=(world ? P(x,0,z) : Ground(x,z));
            float[] w={.18f,.34f,.36f,.36f,.34f,.32f,.21f,.22f,.25f,.24f,.18f,.17f,0};
            float[] y={-.06f,.24f,.43f,.49f,.56f,.62f,.72f,.78f,.8f,.85f,.85f,.76f,.735f};
            int[] hue={0x924631,0xbd5c34,0xffce86,0x2d6a69,0xffce86,0xb95d32,0x8c3d2b,0xe39252,0xc67544,0xf6a861,0x68372e,0x442531};
            for(int k=0;k<hue.Length;k++)for(int i=0;i<16;i++){
                V At(int a,int b)=>p+P(Cos(a*PI/8)*w[b],y[b],Sin(a*PI/8)*w[b])*scale;
                C c=Paint(hue[k]);
                Face(At(i+1,k),At(i,k),At(i,k+1),c,c,At(i+1,k+1));
            }
        }
        void Valley(){
            for(int i=-4;i<=4;i++)Ridge(i*4,17.5f+R(-1,1),R(2.4f,4),3,R(3,8));
            Ridge(-8.4f,5,3,3,5.5f);Ridge(-5.8f,6.5f,2.15f,2.6f,3.6f);
            Ridge(-9,-1,2.35f,2.1f,2.6f);Ridge(-7.4f,-5.8f,2,2,1.4f);
            Ridge(-2.6f,6.7f,2.22f,2.2f,4.9f);Ridge(.32f,6,2.46f,2,5.4f);
            Ridge(2.7f,5.68f,1.77f,2,3.92f);
            Ridge(10.5f,1,2.3f,2,3.1f);Ridge(11.6f,10,2.48f,2.6f,5.3f);
            Ridge(8,-7,2.1f,2,1.8f);Ridge(-3,-9,2.72f,1.8f,1.14f);
            Ridge(-2.61f,3.26f,1,1.22f,2.91f);Ridge(3.8f,3.31f,.88f,1.22f,2.41f);
            for(int i=0;i<4;i++)Form(P(.64f,i*.78f,3.37f),3.42f,1.29f,.89f,Paint(0xb85a39),.29f,0,18,.04f);
            Form(P(.57f,3.02f,3.1f),3.52f,1.6f,.42f,Paint(0xde8151),.36f,.035f,20,.06f);
            Flush("紅砂岩 • 風蝕層與崖台");
            Painting();
            Jar(-2.03f,.9f,.87f);Jar(-1.55f,.61f,.51f);Jar(3.25f,1.14f,.72f);
            for(int j=0;j<6;j++){
                float xx=-1.12f-j*.29f,zz=-.65f-j*.72f;
                Form(Ground(xx,zz)-U*.069f,.44f,.24f,.13f,Paint(0xe9a26a),.71f,.24f,9);
            }
            for(int i=0;i<3;i++){
                float x=i==0?-3.55f:i==1?1.4f:3.28f,z=i==0?-1.26f:i==1?-3.31f:-.9f;
                V a=Ground(x,z);
                int hue=i==0?0xc83b21:i==1?0xf8a528:0x2264c7;
                Form(a-U*.17f,.89f,.74f,.31f,Paint(0x994e36));
                Form(a+U*.09f,.73f,.57f,.119f,Paint(hue,1,.44f),.9f);
                for(int j=0;j<10;j++){
                    float t=j*.628f,s=R(.08f,.21f);
                    V pos=Ground(x+.84f*Cos(t),z+.7f*Sin(t));
                    Form(pos-U*.042f,s*1.3f,s,s*1.22f,Paint(j%3==0?hue:0xd98b56),.69f,t,7);
                    if(i==1&&j>2)Tuft(pos,.4f,false,true);
                }
            }
            Flush("紅黃藍 • 天然顏料窪");
        }
        public void View(int number){
            aim=number==2?P(.5f,1.42f,1.5f):number==3?P(5,.48f,-1.6f):P(.2f,1.32f,.45f);
            zoom=number==2?3.25f:number==3?3.94f:6.45f;
            Position();
        }
        void Position(){
            cam.orthographicSize=zoom*Max(1,1.64f/cam.aspect);
            cam.transform.position=aim-cam.transform.forward*29;
        }
        public void Build(){
            mat=new Material(Resources.Load<Shader>("PlateauGouache"));
            cam=new GameObject("固定斜俯視").AddComponent<Camera>();
            cam.transform.SetParent(transform,false);cam.orthographic=true;
            cam.transform.rotation=Quaternion.Euler(34,18,0);
            cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Paint(0xffcf99);
            cam.nearClipPlane=.2f;cam.farClipPlane=80;cam.allowMSAA=true;
            sun=new GameObject("午後 • 日光").AddComponent<Light>();
            sun.transform.SetParent(transform,false);sun.type=LightType.Directional;
            sun.shadows=LightShadows.Soft;sun.shadowBias=.042f;sun.shadowNormalBias=.19f;
            sun.transform.rotation=Quaternion.Euler(42,56,0);
            RenderSettings.sun=sun;
            ink=new InkPass(mat,generated,transform);
            OnEnable();
            SetStyle(style);
            Land();Valley();Dress();View(1);
        }

        // Same meshes, sun and camera for all three treatments.
        int style=3;
        bool showControls=true;
        InkPass ink;
        sealed class InkPass : ScriptableRenderPass {
            readonly Material paint;
            readonly List<Mesh> meshes;
            readonly Transform root;
            static readonly int DepthId=Shader.PropertyToID("_ValleyDepth");
            public InkPass(Material material,List<Mesh> geometry,Transform parent){
                meshes=geometry;root=parent;
                paint=material;
                renderPassEvent=RenderPassEvent.BeforeRenderingPostProcessing;

            }
            public override void Execute(ScriptableRenderContext context,ref RenderingData data){
                var cmd=CommandBufferPool.Get("Plateau • contact and contours");
                var desc=data.cameraData.cameraTargetDescriptor;
                cmd.GetTemporaryRT(DepthId,desc.width,desc.height,24,FilterMode.Point,
                    paint.GetFloat("_Style")>2.5f ? RenderTextureFormat.ARGBFloat : RenderTextureFormat.RFloat);
                cmd.SetRenderTarget(DepthId);
                cmd.ClearRenderTarget(true,true,Color.white*80);
                foreach(var mesh in meshes)cmd.DrawMesh(mesh,root.localToWorldMatrix,paint,0,2);
                var renderer=data.cameraData.renderer;
                CoreUtils.SetRenderTarget(cmd,renderer.cameraColorTargetHandle,renderer.cameraDepthTargetHandle,ClearFlag.None,Color.clear);
                cmd.DrawProcedural(Matrix4x4.identity,paint,1,MeshTopology.Triangles,3);
                cmd.ReleaseTemporaryRT(DepthId);
                context.ExecuteCommandBuffer(cmd);
                CommandBufferPool.Release(cmd);
            }
        }
        void QueueInk(ScriptableRenderContext context,Camera target){
            if(world || !cam || target!=cam || style==0 || ink==null)return;
            cam.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(ink);
        }
        void OnEnable(){
            RenderPipelineManager.beginCameraRendering-=QueueInk;
            RenderPipelineManager.beginCameraRendering+=QueueInk;
        }
        void OnDisable(){RenderPipelineManager.beginCameraRendering-=QueueInk;}
        public void SetStyle(int value){
            style=Clamp(value,0,3);
            mat.SetFloat("_Style",style);
        }
        void OnGUI(){
            if(world || !cam || !showControls)return;
            GUILayout.BeginArea(new Rect(12,12,415,64),GUI.skin.box);
            int next=GUILayout.Toolbar(style,new[]{"F1   A  Original","F2   B  Painted","F3   C  Ink","F4   D  Local Ink"});
            if(next!=style)SetStyle(next);
            GUILayout.Label("  1–3   View     WASD   Pan     Scroll   Zoom     H   Hide");
            GUILayout.EndArea();
        }
        void Start(){if(!world && !cam)Build();}
        void Update(){
            if(world || !cam)return;
            if(Input.GetKeyDown(KeyCode.F1))SetStyle(0);
            if(Input.GetKeyDown(KeyCode.F2))SetStyle(1);
            if(Input.GetKeyDown(KeyCode.F3))SetStyle(2);
            if(Input.GetKeyDown(KeyCode.F4))SetStyle(3);
            if(Input.GetKeyDown(KeyCode.H))showControls=!showControls;
            if(Input.GetKeyDown(KeyCode.Alpha1))View(1);
            if(Input.GetKeyDown(KeyCode.Alpha2))View(2);
            if(Input.GetKeyDown(KeyCode.Alpha3))View(3);
            var move=new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));
            aim+=Quaternion.Euler(0,18,0)*P(move.x,0,move.y)*Time.deltaTime*zoom;
            aim.x=Clamp(aim.x,-5,7);aim.z=Clamp(aim.z,-4,5);
            zoom=Clamp(zoom-Input.mouseScrollDelta.y*.48f,2,7.7f);Position();
        }
        void OnDestroy(){
            if(!mat)return;
            foreach(var mesh in generated)if(mesh)Destroy(mesh);
            foreach(var extra in worldMaterials)Destroy(extra);
            Destroy(mat);
        }
    }
}

