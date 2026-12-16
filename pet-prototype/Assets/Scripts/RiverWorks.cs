using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    public static partial class PetRiver
    {
        // All geometry is in trench coordinates. Moving inlays ride the piston.
        sealed class Masonry
        {
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<Color> c = new List<Color>();
            readonly List<int> t = new List<int>();
            public void Block(Vector3 p, Vector3 size, int tint, float yaw = 0)
                => PetGlade.AddBox(v,c,t,p,size,Quaternion.Euler(0,yaw,0),Hex(tint));

            public void Face(Vector3 a,Vector3 b,Vector3 d,Vector3 e,int colour)
            {
                int n=v.Count;
                v.Add(a); v.Add(b); v.Add(d); v.Add(e);
                for(int i=0;i<4;i++) c.Add(Hex(colour));
                t.Add(n); t.Add(n+1); t.Add(n+2);
                t.Add(n); t.Add(n+2); t.Add(n+3);
            }

            public void Ring(float inner,float outer,float y,float height,int tint,int steps=24,float gap=0)
            {
                Vector3 P(float i,float r) => Quaternion.Euler(0,i*360/steps,0)*Vector3.forward*r+Vector3.up*y;
                var u=Vector3.up*height;
                for(int i=0;i<steps;i++)
                {
                    var a=P(i+gap,inner); var b=P(i+gap,outer);
                    var d=P(i+1-gap,outer); var e=P(i+1-gap,inner);
                    Face(a+u,b+u,d+u,e+u,tint);
                    Face(b,d,d+u,b+u,tint);
                    Face(e,a,a+u,e+u,tint);
                    if(gap>0){Face(a,b,b+u,a+u,tint);Face(d,e,e+u,d+u,tint);}
                }
            }

            public GameObject Finish(Transform root,string name,Vector3 pos)
            {
                var go=PetGlade.MeshObject(root,name,v,c,t,rockMat);
                go.transform.localPosition=pos;
                return go;
            }
        }

        public sealed class Press
        {
            readonly Transform piston, ratchet, weight;
            readonly GameObject flow;
            readonly AudioSource clack;
            public float Depth { get; private set; }
            public readonly int Required;
            public const float Travel=.16f;
            public Press(Transform root,Vector3 at,int required,AudioClip sound)
            {
                Required=required;
                var bed=new Masonry();
                bed.Ring(.001f,.94f,-.11f,.122f,0x392C30);
                bed.Ring(.724f,.96f,-.07f,.12f,0x995635,12,.018f);
                bed.Ring(.76f,.90f,.05f,.025f,0xD69353,12,.024f);
                bed.Ring(.694f,.726f,.012f,.06f,0x593629);
                bed.Finish(root,"Sluice • sandstone socket",at);
                var disk=new Masonry();
                disk.Ring(.001f,.677f,-.22f,.20f,0x89432A);
                disk.Ring(.001f,.64f,-.02f,.02f,0x216365);
                disk.Ring(.57f,.638f,0,.012f,0xE4A24B);
                disk.Ring(.42f,.55f,0,.014f,0xE9BD73,16,.22f);
                disk.Ring(.283f,.325f,0,.014f,0xFFDA85);
                for(int j=0;j<required;j++)
                    disk.Block(Vector3.right*((j-(required-1)*.5f)*.225f)+Vector3.up*.012f,
                        new Vector3(.147f,.026f,.147f),0xFFE6A5,45);
                piston=disk.Finish(root,"Sun seal • "+required,at+Vector3.up*.19f).transform;
                var col=piston.gameObject.AddComponent<MeshCollider>();
                col.sharedMesh=piston.GetComponent<MeshFilter>().sharedMesh;
                col.convex=true;
                var teeth=new Masonry();
                teeth.Ring(.735f,.935f,.076f,.025f,0xFFE2A1,12,.39f);
                ratchet=teeth.Finish(root,"Index teeth",at).transform;
                var circuit=new Masonry();
                circuit.Ring(.71f,.76f,.08f,.02f,0xFFCF56);
                float sign=Mathf.Sign(DoorX-at.x);
                for(int j=0;j<5;j++)
                    circuit.Block(new Vector3(sign*(1.02f+.13f*j),.033f,0),new Vector3(.10f,.045f,.12f),0xFFC955);
                flow=circuit.Finish(root,"Gate feed",at);
                flow.SetActive(false);
                var lift=new Masonry();
                lift.Ring(.001f,.23f,0,.27f,0x307575,8);
                lift.Ring(.001f,.25f,.27f,.07f,0xFFBD54,8);
                lift.Ring(.001f,.15f,.34f,.12f,0xFFDF8A,8);
                weight=lift.Finish(root,"Counterweight",new Vector3(DoorX,3.78f,
                    Mathf.Sign(at.z)*(DoorHalf+.65f))).transform;
                clack=piston.gameObject.AddComponent<AudioSource>();
                clack.playOnAwake=false; clack.clip=sound; clack.volume=.32f;
                clack.pitch=required==2?.84f:1.12f;
            }

            public bool Step(float dt,int load,bool locked)
            {
                float before=Depth;
                float target=locked ? 1 : Mathf.Clamp01((float)load/Required);
                Depth=Mathf.MoveTowards(Depth,target,dt*(target>Depth?3.5f:1.8f));
                if(before!=Depth)
                {
                    float k=Mathf.SmoothStep(0,1,Depth);
                    var p=piston.localPosition; p.y=.19f-Travel*k; piston.localPosition=p;
                    var w=weight.localPosition; w.y=3.78f+.46f*k; weight.localPosition=w;
                    ratchet.localRotation=Quaternion.Euler(0,30*k,0);
                    if(Depth==1 || Depth==0) clack.Play();
                }
                bool engaged=Depth>=.999f;
                if(flow.activeSelf!=engaged) flow.SetActive(engaged);
                return engaged;
            }
        }

        public static readonly Press[] Presses=new Press[2];
        static AudioClip impact;
        sealed class Shelf
        {
            public GameObject go;
            public Renderer[] stone;
            public readonly MaterialPropertyBlock shade=new MaterialPropertyBlock();
            public float pigment;
            public bool touched;
        }
        static readonly Shelf[] ledges=new Shelf[Route.Length];

        static void BuildClimb(Transform root)
        {
            for(int i=0;i<Route.Length;i++)
            {
                var go=new GameObject("River outcrop "+i);
                go.transform.SetParent(root,false); go.transform.localPosition=Route[i];
                var at=Route[i];
                float size=RadiusAt(i);
                if(i!=0 && i!=Base && i!=Bank)
                {
                    Vector3 Edge(int k,float h,float scale)
                    {
                        float a=k*Mathf.PI/6;
                        float r=size*scale*(1+.105f*Mathf.Sin(k*2.618f+i*4)+.08f*Mathf.Cos(3*a+i));
                        return new Vector3(Mathf.Cos(a)*r,h,Mathf.Sin(a)*r);
                    }
                    // Use the same stratified FBXs as the surrounding plateau.
                    float turn=i*73%180;
                    if(i==1 || i==2)
                    {
                        var pad=new Masonry();
                        pad.Ring(.001f,size*1.04f,-.068f,.068f,0x488A63,23);
                        pad.Ring(size*.94f,size*1.04f,0,.018f,0x95BB66,23);
                        for(int n=0;n<11;n++)
                        {
                            float a=360f*n/11;
                            var spin=Quaternion.Euler(0,a,0);
                            pad.Block(spin*new Vector3(0,.008f,.33f),new Vector3(.018f,.012f,.56f),0x83A65C,a);
                        }
                        for(int n=0;n<8;n++)
                        {
                            var spin=Quaternion.Euler(0,n*45,0);
                            pad.Block(new Vector3(-.38f,.056f,.2f)+spin*Vector3.forward*.09f,
                                new Vector3(.077f,.068f,.145f),n%2==0?0xFFDB83:0xFFF2BE,n*45);
                        }
                        pad.Finish(go.transform,"Waterleaf",Vector3.zero);
                    }
                    else if(i<Low)
                    {
                        Boulder(go.transform,i+1,Vector3.up*.035f,new Vector3(size*2.45f,.45f,size*2.35f),turn,true);
                        Boulder(go.transform,i,Vector3.down*.25f,new Vector3(.73f,at.y+1.12f,.66f),turn+20,true);
                    }
                    else
                    {
                        var bank=at.x>18.6f+Extension ? Vector3.right*(Length-at.x+.32f) :
                            Vector3.forward*(Mathf.Sign(at.z)*(HalfW+.25f)-at.z);
                        float yaw=Quaternion.LookRotation(bank).eulerAngles.y;
                        float extension=i==Exit?0:bank.magnitude;
                        var shift=(i==Exit?Vector3.zero:bank*.37f)+Vector3.up*.04f;
                        Boulder(go.transform,i,shift,new Vector3(size*(2.16f+.16f*Mathf.Sin(i)),.56f,
                            size*2.16f+extension*1.14f),yaw+Mathf.Sin(3*i)*8,true);
                        if(i!=Exit)
                            Boulder(go.transform,i+2,bank*.79f-Vector3.up*.34f,
                                new Vector3(size*1.53f,.84f,extension+.47f),yaw-8,true);
                    }
                    var support=new GameObject("Climb surface "+i);
                    support.transform.SetParent(root,false);
                    support.transform.localPosition=at-Vector3.up*.105f;
                    var cap=support.AddComponent<MeshCollider>();
                    var points=new Vector3[24];
                    for(int k=0;k<12;k++)
                    {
                        points[k]=Edge(k,0,.975f)+Vector3.up*.105f;
                        points[k+12]=points[k]-Vector3.up*.21f;
                    }
                    var hull=new Mesh(); hull.vertices=points;
                    var tris=new int[72];
                    for(int k=0;k<12;k++)
                    {
                        int q=k*6,n=(k+1)%12;
                        tris[q]=k;tris[q+1]=n;tris[q+2]=k+12;
                        tris[q+3]=n;tris[q+4]=n+12;tris[q+5]=k+12;
                    }
                    hull.triangles=tris;
                    cap.convex=true; cap.sharedMesh=hull;
                    support.transform.localRotation=Quaternion.identity;
                    supports[i]=support;
                }
                else
                {
                    // Low natural lips distinguish takeoff areas without painted wayfinding.
                    Boulder(go.transform,i,Vector3.up*.04f,new Vector3(1.55f,.18f,1.36f),i*47);
                }
                ledges[i]=new Shelf{go=go,stone=go.GetComponentsInChildren<Renderer>(),pigment=-1};
            }
            Boulder(root,1,new Vector3(Length+.32f,7.46f,0),new Vector3(5.92f,8.55f,2.26f),90,true);
            foreach(int sign in new[]{-1,1})
            {
                var spur=PetCozy.Spawn(sign<0?"RedCliff0":"RedCliff2",root,
                    W(Length+.63f,-1,sign*4.38f),1,0);
                spur.localRotation=Quaternion.Euler(0,sign*29,0);
                spur.localScale=new Vector3(.93f,sign<0?1.16f:1.05f,1.21f);
                Boulder(root,sign+1,new Vector3(Length+.24f,sign<0?8.58f:7.92f,sign*2.65f),
                    new Vector3(3.08f,10.14f,2.49f),sign*16,true);
            }
            Boulder(root,2,new Vector3(Length+.24f,7.53f,0),new Vector3(4.35f,.78f,1.93f),87,true);
            BuildFlow(root);
            for(int i=0;i<flowers.Length;i++)
            {
                float x=18.6f+i*3.85f,z=FordLine(x);
                var flower=new Masonry();
                for(int k=0;k<7;k++)
                {
                    var rot=Quaternion.Euler(0,k*360f/7,0);
                    flower.Block(rot*new Vector3(0,.045f,.145f),new Vector3(.089f,.075f,.24f),0x6F995A,k*360f/7);
                    flower.Block(rot*new Vector3(0,.13f,.065f),new Vector3(.067f,.06f,.12f),0xFFD561,k*360f/7);
                }
                flowers[i]=flower.Finish(root,"Ford bloom",new Vector3(x,0,z+(i%2==0?.38f:-.38f))).transform;
                flowers[i].localScale=Vector3.zero;
            }
            ShowClimb(0,-1,false,false,0);
        }
        static readonly GameObject[] supports=new GameObject[Route.Length];

        public static void ShowClimb(float playerY,int site,bool low,bool clear,float dt)
        {
            for(int i=0;i<ledges.Length;i++)
            {
                var l=ledges[i];
                if(site==i) l.touched=true;
                bool visible=i==Exit?clear:i<=Low || i==High || (low && Route[i].y<playerY+1.64f) || clear;
                if(l.go.activeSelf!=visible) l.go.SetActive(visible);
                if(supports[i] && supports[i].activeSelf!=visible) supports[i].SetActive(visible);
                float k=Mathf.MoveTowards(Mathf.Max(0,l.pigment),clear || l.touched ? 1 : 0,dt*1.95f);
                if(k==l.pigment) continue;
                l.pigment=k;
                l.shade.SetFloat("_ShelfAsh",1-k);
                l.shade.SetColor("_Tint",i==1 || i==2 ? Color.white : new Color(1.15f,.88f,.72f,1));
                foreach(var r in l.stone) r.SetPropertyBlock(l.shade);
            }
        }

        static void Boulder(Transform parent,int variant,Vector3 top,Vector3 size,float yaw,bool mesa=false)
        {
            var rock=PetCozy.Spawn(mesa?"RedCliff"+(variant%3):"RedBoulder"+(variant%4),parent,Vector3.zero,1,0);
            rock.localPosition=Vector3.zero;
            rock.localRotation=Quaternion.identity;
            var bounds=new Bounds();
            bool first=true;
            foreach(var r in rock.GetComponentsInChildren<Renderer>())
            {
                var box=r.localBounds;
                for(int i=0;i<8;i++)
                {
                    var sign=new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1);
                    var p=parent.InverseTransformPoint(r.transform.TransformPoint(box.center+Vector3.Scale(sign,box.extents)));
                    if(first) {bounds=new Bounds(p,Vector3.zero);first=false;}
                    else bounds.Encapsulate(p);
                }
            }
            rock.localScale=new Vector3(size.x/bounds.size.x,size.y/bounds.size.y,size.z/bounds.size.z);
            rock.localRotation=Quaternion.Euler(0,yaw,0);
            var crown=new Vector3(bounds.center.x,bounds.max.y,bounds.center.z);
            rock.localPosition=top-rock.localRotation*Vector3.Scale(crown,rock.localScale);
        }

        static readonly Transform[] flowers=new Transform[5];
        public static void WakeFlowers(Vector3 feet,bool warm,bool clear,float dt)
        {
            foreach(var f in flowers)
                if(clear || (warm && Vector3.Distance(feet,f.localPosition)<1.42f))
                    f.localScale=Vector3.MoveTowards(f.localScale,Vector3.one,dt*3.2f);
        }

        static Renderer[] arch;
        public static void ClearSight(float x,float view)
        {
            bool hide=view>.5f && x>DoorX-.58f && x<DoorX+5.1f;
            foreach(var r in arch)
                if(r.enabled==hide) r.enabled=!hide;
        }

        static void BuildWorks(Transform root)
        {
            if(!impact)
            {
                var pcm=new float[6400];
                var noise=new System.Random(71);
                for(int i=0;i<pcm.Length;i++)
                {
                    float t=i/24000f;
                    pcm[i]=Mathf.Exp(-24*t)*(.53f*Mathf.Sin(490*t)+.22f*Mathf.Sin(1390*t))
                        +.19f*(float)(noise.NextDouble()-.5)*Mathf.Exp(-95*Mathf.Abs(t-.035f));
                }
                impact=AudioClip.Create("Stone catch",pcm.Length,1,24000,false);
                impact.SetData(pcm,0);
            }
            Presses[0]=new Press(root,PlateA,2,impact);
            Presses[1]=new Press(root,PlateB,1,impact);
            var dam=new Masonry();
            foreach(int s in new[]{-1,1})
            {
                float z=s*(DoorHalf+.65f);
                for(int j=0;j<6;j++)
                {
                    dam.Block(new Vector3(DoorX,.25f+.5f*j,z),new Vector3(1.13f,.47f,1.26f),
                        j%2==0?0xA65738:0xC17142);
                    foreach(int f in new[]{-1,1})
                        dam.Block(new Vector3(DoorX+f*.58f,.25f+.5f*j,z),new Vector3(.075f,.34f,.34f),
                            j%2==0?0xF5B857:0x247378);
                }
                dam.Block(new Vector3(DoorX,3.36f,z),new Vector3(1.42f,.2f,1.51f),0xCC8749);
                dam.Block(new Vector3(DoorX,3.52f,z),new Vector3(1.21f,.14f,1.23f),0x377476);
                for(int j=0;j<4;j++)
                    dam.Block(new Vector3(DoorX,3.62f+j*.13f,z),new Vector3(1-.21f*j,.13f,1-.21f*j),0xD6914B);
            }
            dam.Block(new Vector3(DoorX,3.31f,0),new Vector3(1.26f,.1f,2),0x236565);
            for(int j=-3;j<=3;j++)
                dam.Block(new Vector3(DoorX,3.38f,j*.23f),new Vector3(.16f,.05f,.16f),0xFFCA65,45);
            var trim=dam.Finish(root,"Sun weir • terracotta and turquoise",Vector3.zero);
            arch=new[]{trim.GetComponent<Renderer>(),root.Find("Dam").GetComponent<Renderer>()};
        }
    }
}
