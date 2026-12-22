using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;
using C = UnityEngine.Color;

namespace PetProto.Study
{
    public sealed partial class PlateauStudy
    {
        // Read each FBX stream once; all placements use the same gouache and wind channels as Sunfall.
        Dictionary<string,(V[] points,V[] directions,C[] paint,int[] indices)> westParts;

        void LoadWestGrove()
        {
            var grove=PetCozy.Load("WestGrove");
            var stars=PetCozy.Load("DuskStar");
            if(!grove || !stars || !PetGame.VistaPreview)return;
            westParts=new Dictionary<string,(V[],V[],C[],int[])>();
            foreach(var model in new[]{grove,stars})
            foreach(var part in model.GetComponentsInChildren<MeshFilter>())
            {
                var mesh=part.sharedMesh;
                var paint=mesh.colors;
                for(int i=0;i<paint.Length;i++)paint[i]=paint[i].linear;
                westParts[part.name]=(mesh.vertices,mesh.normals,paint,mesh.triangles);
            }
        }

        static float WestWashEdge(V p)
        {
            if(PetRedEarth.WestV44)
                return Max(Abs(p.x-PetRedEarth.WashAxis44(p.z))-.55f-.32f*Sin(p.z),Max(-3-p.z,p.z-8));
            if(p.x< -29 || p.x> -18 || p.z< -4 || p.z>7)return 10;
            float x=Lerp(-25,-24.5f,InverseLerp(-1,1.5f,p.z))+3.5f*InverseLerp(1.5f,5.5f,p.z);
            return Max(Abs(p.x-x)-.72f,Max(-3-p.z,p.z-5.5f));
        }

        void WestPiece(string name,V foot,Quaternion turn,V size,float windHeight=0,bool leaves=false)
        {
            var data=westParts[name];
            int start=verts.Count;
            for(int i=0;i<data.points.Length;i++)
            {
                var q=V.Scale(data.points[i],size);
                var n=data.directions[i];
                n=P(n.x/size.x,n.y/size.y,n.z/size.z).normalized;
                if(leaves)n=(n+U*1.25f).normalized;
                verts.Add(foot+turn*q);
                normals.Add(turn*n);
                colors.Add(data.paint[i]);
            }
            foreach(int idx in data.indices)tris.Add(start+idx);
            if(windHeight>0)MarkWind(start,foot,windHeight,leaves);
        }

        void WestTree(string species,V site,float scale,float angle)
        {
            if(site.z>0 && site.y<-.46f)return; // Skip submerged sites along the bent river.
            bool old=species=="Old";
            var turn=Quaternion.Euler(0,angle,0);
            // Narrow the lookout crown to keep the northwest bend visible from the trail.
            var size=old?P(.78f,1,.78f)*scale:V.one*scale;
            WestPiece(species+"Wood",site,turn,size);
            WestPiece(species+"Leaves",site,turn,size,(old?7:3.9f)*scale,true);
        }

        void WestFlowers(V center)
        {
            var rand=new System.Random(321);
            float Range(float a,float b)=>Lerp(a,b,(float)rand.NextDouble());
            foreach(var island in new[]{(-2.6f,.3f,12,3),(-1.1f,1f,15,0),(.1f,-.5f,19,2),(1.65f,.16f,13,1),(2.8f,1f,6,4)})
            {
                var (dx,dz,count,hue)=island;
                for(int i=0;i<count;i++)
                {
                    float a=i*2.4f+Range(-.3f,.3f),r=Sqrt((float)i/count);
                    var p=AtGround(center.x+dx+1.32f*r*Cos(a),center.z+dz+.92f*r*Sin(a));
                    string shape=r<.46f?"Core":r<.84f?"Edge":"Single";
                    WestPiece(shape+hue,p,Quaternion.Euler(0,Range(0,360),0),V.one*Range(.82f,1.24f),.38f);
                }
            }
        }

        void WestPainting(V foot,Quaternion turn)
        {
            // Project pigment onto the actual irregular fin triangles in pillar space.
            var fin=westParts["Fin"];
            var mark=westParts["OchreMark"];
            int start=verts.Count;
            foreach(var p in mark.points)
            {
                var q=P(p.x*1.23f,2.45f+p.y*1.23f,0);
                for(int j=0;j<fin.indices.Length;j+=3)
                {
                    V Corner(int k)=>V.Scale(fin.points[fin.indices[j+k]],P(2,7,2));
                    var a=Corner(0);
                    var b=Corner(1)-a;
                    var c=Corner(2)-a;
                    var d=q-a;
                    float area=b.x*c.y-c.x*b.y;
                    if(Abs(area)<.00001f)continue;
                    float u=(d.x*c.y-c.x*d.y)/area,v=(b.x*d.y-d.x*b.y)/area;
                    if(u>=0 && v>=0 && u+v<=1)q.z=Max(q.z,a.z+u*b.z+v*c.z);
                }
                verts.Add(foot+turn*(q+V.forward*.065f));
                normals.Add(turn*V.forward);
                colors.Add(Paint(0xffe2a0));
            }
            foreach(int idx in mark.indices)tris.Add(start+idx);
        }

        // A rotated, unevenly scaled parent cannot keep a child's world shape through SetParent(worldPositionStays):
        // the faded steps ended up 8 m from their collider. Store the vertices in the parent's own space instead.
        static void AttachWithoutSkew(Transform piece,Transform parent)
        {
            var mesh=piece.GetComponent<MeshFilter>().sharedMesh;
            var toParent=parent.worldToLocalMatrix*piece.localToWorldMatrix;
            var normalToParent=toParent.inverse.transpose;
            var points=mesh.vertices;
            var facing=mesh.normals;
            for(int i=0;i<points.Length;i++)
            {
                points[i]=toParent.MultiplyPoint3x4(points[i]);
                facing[i]=normalToParent.MultiplyVector(facing[i]).normalized;
            }
            mesh.vertices=points;
            mesh.normals=facing;
            mesh.RecalculateBounds();
            piece.SetParent(parent,false);
        }

        void DressWestLandmarks(Transform map)
        {
            int herd=0,houses=0;
            foreach(Transform t in map)
            {
                bool house=t.name=="主村房子（灰盒）";
                bool gate=t.name.StartsWith("褪色石階");
                if(!house && !gate && !t.name.StartsWith("West43_"))continue;
                var visual=house||gate?t:t.Find("Visual");
                var p=t.position;
                var turn=t.rotation;
                if(house || gate)
                {
                    var s=t.localScale;
                    p-=U*s.y*.5f;
                    if(house)WestPiece("Hut"+(houses++%2),p,turn,s);
                    else WestPiece("Ash",p,turn,P(s.x*.52f,s.y,s.z*.65f));
                }
                else if(t.name.StartsWith("West43_05"))
                {
                    bool west=t.name.Contains("西岩");
                    var rock=PetRedEarth.V43MouthRocks[west?0:1];
                    WestPiece("Fin",p,turn,P(rock.z,rock.w,rock.z));
                    if(west)WestPainting(p,turn);
                }
                else if(t.name.StartsWith("West43_08"))
                    WestPiece("Seal",p,turn,P(PetRedEarth.V43ShortcutRockWidth*.53f,3.8f,.93f));
                else if(t.name.Contains("暮星花窪"))WestFlowers(p);
                else if(t.name.Contains("羚羊"))
                {
                    int i=herd++;
                    WestPiece("Gazelle"+(i%2),p,turn,V.one*(i==2?.74f:1));
                }
                else if(t.name.StartsWith("West43_10"))
                {
                    WestPiece("Heartwood",p,turn,V.one);
                    WestPiece("SeedPods",p,turn,V.one);
                    WestPiece("SunlitCrown",p,turn,V.one,13,true);
                    WestPiece("Perch",p+P(-2.5f,4.5f,.8f),turn,V.one);
                }
                else if(t.name.StartsWith("West43_11"))
                    WestPiece("Hoodoo",p,Quaternion.Euler(0,p.x*47,0),P(1.33f,t.name.EndsWith("A")?4.5f:3,1.16f));
                else continue;
                // The game toggles the original gate and rock parents when the mural is restored.
                foreach(var old in visual.GetComponentsInChildren<MeshRenderer>(true))old.enabled=false;
                Flush("West • "+t.name);
                AttachWithoutSkew(transform.GetChild(transform.childCount-1),visual);
            }

            foreach(Transform t in map)
            {
                if(t.name!="WestBankTree")continue;
                var p=t.position;
                WestTree(p.x>10?"Thorn":"Flat",p-U*.06f,t.localScale.x,p.z*23);
            }
            if(PetRedEarth.WestV44)
            {
                // Gravel bars collect on alternating bends with bare sand between them.
                for(int i=0;i<34;i++)
                {
                    float z=(i%3==0?-.25f:i%3==1?3.4f:6.6f)+Sin(i*4.72f)*1.05f;
                    float x=PetRedEarth.WashAxis44(z)+(i%3==1?-.81f:.73f)+.42f*Cos(i*2.3f);
                    Gravel(AtGround(x,z));
                }
            }
            else for(int i=0;i<56;i++)
            {
                float z=-3.2f+i*.157f;
                float x=Lerp(-25,-24.5f,InverseLerp(-1,1.5f,z))+3.5f*InverseLerp(1.5f,5.5f,z);
                Gravel(AtGround(x+Sin(i*3.76f)*1.06f,z));
            }
            Flush("West • Dry creek");
            westParts=null;
        }
    }
}