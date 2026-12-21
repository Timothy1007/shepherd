using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;
using C = UnityEngine.Color;

namespace PetProto.Study
{
    // Painted dressing shared by the highland areas: baobabs, thorn trees, sandstone, pigments, grass, gravel.
    public sealed partial class PlateauStudy
    {
        void Baobab(V p,float s)
        {
            int startIndex=verts.Count;
            C bark=Paint(0x896451);
            // Continuous fluted trunk. Each buttress widens into the local slope.
            const int count=48;
            V[] prev=new V[count],row=new V[count];
            float[] heights={-.26f,.055f,.28f,.76f,1.62f,2.85f,3.72f,4.36f,4.88f};
            float[] radii={1.52f,1.44f,1.34f,1.26f,1.31f,1.24f,1.08f,.8f,.48f};
            float[] flare={.69f,.61f,.4f,.19f,.055f,.045f,.04f,.06f,.04f};
            for(int k=0;k<heights.Length;k++)
            {
                float h=heights[k];
                for(int i=0;i<count;i++)
                {
                    float a=i*2*PI/count;
                    float rib=Pow(Max(0,Cos(8*a+.36f*Sin(3*a)+h*.39f)),2)*(.85f+.2f*Sin(5*a));
                    float r=radii[k]*(1+.038f*Cos(3*a+h*.3f))+flare[k]*rib;
                    V q=p+s*P(r*Cos(a)+.11f*Sin(h*.94f),0,r*Sin(a));
                    float rise=k<4?(AtGround(q.x,q.z).y-p.y)*(1-k/4f):0;
                    row[i]=q+U*(h*s+rise);
                }
                if(k>0)for(int i=0;i<count;i++)
                {
                    int j=(i+1)%count;
                    C tint=Tone(bark,1+.052f*Sin(i*4.7f));
                    Face(prev[j],prev[i],row[i],Tone(tint,k<3?.71f:.96f),tint,row[j]);
                }
                var tmp=prev;prev=row;row=tmp;
            }
            for(int i=2;i<count;i++) Face(prev[0],prev[i],prev[i-1],bark,bark);
            for(int i=0;i<10;i++)
            {
                float a=i*2.4f;
                V d=P(Cos(a),0,Sin(a));
                V start=p+U*4.38f*s;
                V joint=start+(d*R(.9f,1.6f)+U*R(.6f,1.2f))*s;
                Branch(start,joint,.34f*s,.16f*s,bark);
                for(int j=-1;j<=1;j+=2)
                {
                    V end=joint+(d*.58f+V.Cross(d,U)*j*.43f+U*R(.48f,1.25f))*s;
                    Branch(joint,end,.17f*s,.06f*s,bark);
                    Form(end-U*.12f*s,.9f*s,.71f*s,.42f*s,Paint(0x778135),.86f,a,10,.18f);
                    Form(end+U*.16f*s,.64f*s,.57f*s,.36f*s,Paint(0xa0a344),.9f,a,9,.16f);
                }
            }
            MarkWind(startIndex,p,6.6f*s,true);
        }

        void DressHighland(Transform map)
        {
            if(PetRedEarth.WestV43) LoadWestGrove();
            // The legacy tree draws share the random sequence used for the mural backing and pigment colliders.
            // Keep those draws while dropping the old triangles before batching the new trees.
            void DiscardTree(int first,int index)
            {
                int count=verts.Count-first;
                verts.RemoveRange(first,count);
                normals.RemoveRange(first,count);
                colors.RemoveRange(first,count);
                motion.RemoveRange(first,count);
                tris.RemoveRange(index,tris.Count-index);
            }
            void TrailMesa(V foot,float radiusX,float radiusZ,float height)
            {
                int first=tris.Count;
                Mesa(foot,radiusX,radiusZ,height);
                bool basinRim=foot.z< -14 && foot.x>=-9 && foot.x<6;
                if(PetGame.VistaPreview && (basinRim || (foot.z> -14 && foot.z<7 && foot.x< -5)))
                    trailMesas.Add((foot,P(radiusX,height+.2f,radiusZ),first,tris.Count-first));
            }
            foreach(Transform t in map)
            {
                if(t.name.StartsWith("RedCliff") || t.name.StartsWith("RedSpire"))
                {
                    var renderers=t.GetComponentsInChildren<MeshRenderer>();
                    if(renderers.Length==0) continue;
                    Bounds b=renderers[0].bounds;
                    foreach(var r in renderers){ b.Encapsulate(r.bounds); r.enabled=false; }
                    var p=t.position;
                    if(t.name.StartsWith("RedSpire"))
                        TrailMesa(p,1.27f,1.11f,Min(6f,b.size.y));
                    else if(PetRedEarth.WestV42 ? p.z < PetRedEarth.SouthLimit(p.x)-1.5f : p.z < -21.5f)
                    {
                        // The V4.2 greybox south rim runs diagonally; keep the same 0.45 m set-back from each rock.
                        var foot=P(p.x,-.2f,PetRedEarth.WestV42 ? p.z-.45f : -23.65f);
                        if(PetRedEarth.RiverDist(foot)>5.4f)
                        {
                            // The legacy course turns west here. The ford now exits farther east.
                            var channel=PetRiver.Lc(foot);
                            if(Abs(channel.z-PetRiver.Bend(channel.x))<PetRiver.Width(channel.x)+3.8f)
                                foot=PetRiver.W(-26.3f,PetRiver.BankHeight-.34f,-6.15f);
                            TrailMesa(foot,3.48f,1.8f,2.24f);
                        }
                    }
                    else if(p.x < -25)
                        TrailMesa(p-X*.65f,2.05f,3.36f,3.8f);
                    else
                        TrailMesa(P(p.x,-.26f,p.z),1.86f,2.16f,p.z < -11 ? 2.86f : 4.24f);
                }
            }
            for(int i=PetRedEarth.WestV42 ? -15 : -6;i<=5;i++)
            {
                float x=i*4.8f;
                if(Abs(x-6)<8.5f)continue;
                // The greybox mural valley cuts through this row; leave its back wall to the terrain.
                if(PetRedEarth.WestV42 && Vector2.Distance(new Vector2(x,21),new Vector2(PetMural.WallC.x,PetMural.WallC.z))<9)continue;
                Mesa(P(x,0,21),3.4f,2.7f,R(8,12));
            }
            FlushRock("D • Layered cliffs");
            DressFord(map);
            foreach(Transform t in map)
            {
                if(t.name=="BaobabTrunk")
                {
                    var basePoint=AtGround(t.position.x,t.position.z);
                    float treeSize=t.GetComponent<CapsuleCollider>().height/5.2f;
                    int trunkStart=verts.Count,trunkIndex=tris.Count;
                    Baobab(basePoint,treeSize);
                    if(PetGame.VistaPreview && PetCozy.Load("Sunfall"))
                    {
                        DiscardTree(trunkStart,trunkIndex);
                        bottleTrees.Add((basePoint,treeSize));
                    }
                    continue;
                }
                if(t.name!="AcaciaTrunk")continue;
                var trunk=t.GetComponent<CapsuleCollider>();
                float scale=trunk.height/2.2f;
                if(t.position.z < -18)scale*=.64f;
                // The valley tree predates the wider channel. Move its roots and trunk collider together.
                var site=t.position;
                var river=PetRiver.Lc(site);
                const float rootClearance=1.95f;
                if(river.x>=PetRiver.Downstream && river.x<0 && river.z<0)
                {
                    river.z=Min(river.z,-PetRiver.Width(river.x)-rootClearance);
                    site=PetRiver.W(river);
                }
                var root=AtGround(site.x,site.z)-U*.18f;
                if(PetGame.VistaPreview && OnDescent(root) && PetCozy.Load("Sunfall"))
                    trailTrees.Add((root,scale));
                else if(PetGame.VistaPreview && PetCozy.Load("Sunfall") &&
                    ((root.x<5 && root.z>=-20 && root.z<9) || (root.x<22 && root.z>=-18 && root.z< -8)))
                {
                    int treeStart=verts.Count,treeIndex=tris.Count;
                    Acacia(root.x,root.z,scale);
                    DiscardTree(treeStart,treeIndex);
                    trailTrees.Add((root,scale));
                }
                else
                {
                    int firstVertex=verts.Count,firstIndex=tris.Count;
                    Acacia(root.x,root.z,scale);
                    if(westParts!=null)
                    {
                        DiscardTree(firstVertex,firstIndex);
                        trailTrees.Add((root,scale));
                    }
                }
                var axis=P(.25f,2.29f,.03f)*scale;
                t.SetPositionAndRotation(root+axis*.5f,Quaternion.FromToRotation(U,axis));
                trunk.radius=.265f*scale;
                trunk.height=axis.magnitude+trunk.radius;
            }
            Flush("D • Thorn trees");
            // Front of the sandstone stays behind the actual stamp plane.
            int first=verts.Count;
            Ridge(-2.14f,1.84f,1.65f,1.35f,3.69f);
            Ridge(.05f,2.1f,1.7f,1.62f,4.62f);
            Ridge(2.38f,1.62f,1.37f,1.32f,3.41f);
            Place(first,PetMural.WallC,PetMural.WallRot);
            FlushRock("D • Mural backing");
            fordWall=new Material(mat);
            worldMaterials.Add(fordWall);
            transform.GetChild(transform.childCount-1).GetComponent<MeshRenderer>().sharedMaterial=fordWall;
            first=verts.Count;
            for(int i=0;i<4;i++)
                Form(P(0,i*.72f,.18f),3.63f,.72f,.84f,Paint(0xb85a39),.29f,0,18,.035f);
            Form(P(.03f,2.93f,.1f),3.73f,1.08f,.4f,Paint(0xde8151),.36f,.035f,20,.06f);
            Jar(-3.36f,-1.31f,.67f);Jar(-3,-1.47f,.42f);Jar(3,-1.12f,.86f);
            for(int j=0;j<6;j++)
                Form(P(-.35f-j*.27f,-.079f,-1.84f-j*.61f),.41f,.24f,.13f,Paint(0xe9a26a),.71f,.24f,9);
            Place(first,PetMural.WallC,PetMural.WallRot);
            Flush("D • Painted sandstone");
            transform.GetChild(transform.childCount-1).GetComponent<MeshRenderer>().sharedMaterial=fordWall;
            Painting();
            for(int i=0;i<3;i++)
            {
                var p=PetMural.Pits[i].P;
                int hue=i==0?0xc83b21:i==1?0xf8a528:0x2264c7;
                Form(p-U*.18f,.91f,.77f,.29f,Paint(0x994e36));
                Form(p+U*.07f,.74f,.62f,.105f,Paint(hue,1,.44f),.9f);
                for(int j=0;j<11;j++)
                {
                    float a=j*.571f,s=R(.085f,.195f);
                    V pos=p+P(.9f*Cos(a),-.045f,.77f*Sin(a));
                    Form(pos,s*1.31f,s,s*1.3f,Paint(j%3==0?hue:0xd98b56),.69f,a,7);
                    PetArt.Solid(transform,"Pigment rim",pos+U*.044f,P(s*1.92f,s*1.98f,s*1.6f),a*Mathf.Rad2Deg);
                    if(i==1) Tuft(pos,.37f,false,true);
                }
            }
            Flush("D • Pigments");
            foreach(var rock in rockFeet) Scree(rock.foot,rock.rx,rock.rz);
            Flush("D • Sandstone chips");
            DressHorizon();
            if(PetGame.VistaPreview) DressLookout();
            Physics.SyncTransforms();
            CacheFootprints(map);
            RiverBanks();
            if(PetGame.VistaPreview) DressSavanna();
            for(int i=0;i<5600;i++)
            {
                float x=R(2-PetRedEarth.WestReach,24),z=R(-22,18);
                V p=AtGround(x,z);
                if(p.y<-.2f || !ClearSite(p))continue;
                if(i%4==0) Gravel(p);
                if(Noise(x*.67f+12,z*.68f+10)<.51f) continue;
                for(int j=0;j<3;j++)
                {
                    var seed=AtGround(x+R(-.3f,.3f),z+R(-.3f,.3f));
                    if(ClearSite(seed)) Tuft(seed-U*.04f,R(.16f,.42f),false,R()<.08f);
                }
            }
            for(int i=0;i<200;i++)
            {
                V p=AtGround(R(-3,4.5f),R(-19,-10));
                if(!ClearSite(p)||p.y<-.07f||Abs(PetMural.ToLocal(p).x)<.95f)continue;
                Tuft(p-U*.02f,R(.18f,.35f),false,R()<.32f);
            }
            // Finer clusters in the playable valley.
            for(int i=0;i<820;i++)
            {
                V p=AtGround(R(-3.6f,7.7f),R(-20,-8));
                var l=PetMural.ToLocal(p);
                if(!ClearSite(p) || p.y<-.18f || l.z>-.8f || Abs(l.x-.45f*(l.z+1))<.78f)continue;
                if(i%4==0)Gravel(p);
                if(Noise(p.x*.81f,p.z*.8f)<.45f)continue;
                Tuft(p-U*.03f,R(.19f,.48f),false,R()<.22f);
            }
            Flush("D • Golden grass and shale");
            // Sparse sunlit seeds, anchored outside the puzzle routes and the river.
            for(int i=0;i<380;i++)
            {
                var p=AtGround(R(4-PetRedEarth.WestReach,22),R(-21,17));
                if(!ClearSite(p) || PetRedEarth.RiverDist(p)<4 || p.y<-.1f)continue;
                p+=U*R(.24f,1.2f);
                float r=R(.012f,.033f);
                var light=Paint(0xffdb8a,1,.12f);
                Face(p-X*r,p+U*r,p+X*r,light,light,p-U*r);
                var seed=new Vector4(p.x,p.z,R(),73);
                for(int j=0;j<4;j++)motion.Add(seed);
            }
            Flush("D • Drifting seeds");
            var seeds=transform.GetChild(transform.childCount-1);
            seeds.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var mesh=seeds.GetComponent<MeshFilter>().sharedMesh;
            var bounds=mesh.bounds;bounds.Expand(6);mesh.bounds=bounds;
            if(westParts!=null) DressWestLandmarks(map);
        }

        void DressSavanna()
        {
            // Cluster grass on the middle terrace and in the southern basin. Keep crests open.
            for(int tile=PetRedEarth.WestV42 ? -8 : -3;tile<3;tile++)
            {
                for(int i=0;i<1100;i++)
                {
                    var p=AtGround(tile*9+R(0,9),R(-20,10));
                    if(p.y>7 || p.y<-.12f || PetRedEarth.RiverDist(p)<2.9f ||
                        PetMural.Dist(p)<5 || V.Distance(p,PetRedEarth.VillageC)<6.6f)continue;
                    float patch=Noise(p.x*.15f+43,p.z*.26f+10)+.33f*Noise(p.x*.61f,p.z*.74f);
                    if(patch<.66f || !ClearSite(p))continue;
                    for(int k=0;k<4;k++)
                    {
                        var q=AtGround(p.x+R(-.34f,.34f),p.z+R(-.29f,.29f));
                        if(Abs(q.y-p.y)>.2f || PetRedEarth.TrailDist(q)<.82f)continue;
                        Tuft(q-U*.045f,R(.31f,.72f)*patch,false,R()<.035f);
                    }
                }
                if(verts.Count>0)Flush("D4 • Grassland "+tile);
            }
        }

        void Gravel(V p)
        {
            float s=R(.047f,.19f);
            Form(p-U*s*.2f,s*1.3f,s*.8f,s*.78f,Paint(0xb36241,R(.8f,1.38f)),.75f,R(0,6),7);
        }
    }
}
