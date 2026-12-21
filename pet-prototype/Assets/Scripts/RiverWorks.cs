using System.Collections.Generic;
using UnityEngine;
using static PetProto.PetRiver;

namespace PetProto
{
    public sealed partial class PetGame
    {
        static readonly Vector3[] Stones = {
            new Vector3(Dock+1,2.14f,-3.6f), new Vector3(39,2.8f,-2.55f),
            new Vector3(40.65f,3.66f,-.58f), new Vector3(41.45f,4.55f,1.65f),
            new Vector3(42.5f,5.5f,-.48f), new Vector3(42.85f,6.42f,-2.82f)
        };
        const int Pier = 0, LowTorch = 2, HighTorch = 5;
        // A shallow loop from the crossing to the inland outcrop and back to the slip.
        static readonly Vector3[] TimberSites = {
            new Vector3(-10.4f,BankHeight,-5.25f), new Vector3(-7.45f,BankHeight,-7.62f), new Vector3(-4.15f,BankHeight,-6.45f)
        };
        // xyz is the actual top in river space. w is the radius used for steering and collision.
        public static IReadOnlyList<Vector4> RiverRocks => Rapids;
        static readonly Vector4[] Rapids = {
            // Split the ford around two shallow bars. Leave room for the raft beside the last pair.
            new Vector4(-18.45f,2.32f,.89f,1.31f),
            new Vector4(-15.52f,2.67f,-1.11f,1.08f),
            new Vector4(-13.68f,2.14f,1.34f,.81f),
            new Vector4(-10.65f,2.58f,-.48f,1.22f),
            new Vector4(Ford,2.36f,.42f,1.46f),
            new Vector4(-4.07f,2.18f,-.84f,.94f),
            new Vector4(-3.34f,2.63f,1.57f,.78f),
            new Vector4(4.5f,2.55f,-1.82f,1.25f),
            new Vector4(11.8f,2.38f,2.35f,1.42f),
            new Vector4(20.2f,2.65f,-.42f,1.14f),
            new Vector4(22.7f,2.23f,-3.88f,.68f),
            new Vector4(29.6f,2.37f,2.84f,1.13f)
        };
        static readonly Vector3 Slip = new Vector3(Launch,BankHeight,-5.55f);
        static readonly Vector3 Mooring = new Vector3(Dock,Water,-1.7f);
        static readonly Color Wood = new Color(.55f,.29f,.13f), Rope = new Color(1,.73f,.3f);
        readonly Vector3[] Timber = new Vector3[TimberSites.Length];
        readonly GameObject[] logs = new GameObject[TimberSites.Length];
        Transform riverRoot, raft, sail, tether;
        Material riverMaterial;
        RiverFlow flow;

        Transform CraftPart(string part, Vector3 position)
        {
            var anchor = new GameObject(part).transform;
            anchor.SetParent(riverRoot, false);
            anchor.localPosition = position;
            var model = PetCozy.Load("RiverCraft").transform.Find(part);
            var visual = Instantiate(model, anchor, false);
            visual.GetComponent<MeshRenderer>().sharedMaterial = riverMaterial;
            return anchor;
        }

        Transform Block(string label, Vector3 centre, Vector3 size, Color colour, Transform parent = null, bool solid = false)
        {
            var vertices = new List<Vector3>();
            var colours = new List<Color>();
            var triangles = new List<int>();
            PetGlade.AddBox(vertices,colours,triangles,Vector3.zero,size,Quaternion.identity,colour);
            var block = PetGlade.MeshObject(parent ? parent : riverRoot,label,vertices,colours,triangles,riverMaterial);
            block.transform.localPosition = centre;
            block.transform.localRotation = Quaternion.identity;
            if (solid) block.AddComponent<BoxCollider>().size = size;
            return block.transform;
        }

        void BuildLanding(float along, float across, float width, float depth)
        {
            var centre = new Vector3(along,2.04f,across);
            Block("\u68e7\u6a4b",centre,new Vector3(width,.2f,depth),Wood,null,true);
            for (int i=0; i<depth/.5f; i++)
                Block("\u6728\u677f",centre+new Vector3(0,.11f,(i+.5f)*.5f-depth*.5f),
                    new Vector3(width,.04f,.46f),new Color(.78f,.48f,.24f));
            for (int i=-1; i<=1; i+=2)
                Block("\u7e6b\u8239\u6a01",centre+new Vector3(i*(width*.5f-.12f),-.35f,depth*.5f-.18f),
                    new Vector3(.19f,1.9f,.19f),Wood);
        }

        // Flat, bevelled tops read as landable. The mesh collider uses those exact ledges.
        void Sandstone(Vector3 top,float length,float width,float height,bool solid)
        {
            const int sides=10;
            var points=new List<Vector3>();
            var colours=new List<Color>();
            var indices=new List<int>();
            float[] radii={.81f,1,.94f,1.16f};
            float[] depths={0,.19f,.63f,1};
            Color[] strata={new Color(1,.76f,.45f),new Color(.84f,.45f,.23f),
                new Color(.59f,.27f,.14f),new Color(.48f,.19f,.14f)};
            for(int ring=0;ring<radii.Length;ring++)
            {
                for(int j=0;j<sides;j++)
                {
                    float angle=j*Mathf.PI*2/sides+top.x*.81f+ring*.05f;
                    float scale=radii[ring]*(1+.11f*Mathf.Sin(angle*3+top.x)+.07f*Mathf.Cos(angle*5+top.z));
                    float depth=depths[ring]*height;
                    if(ring>0) depth*=1+.22f*Mathf.Sin(j*2.1f+top.z);
                    // 頂點相對 top，物件放在 top：世界位置跟以前一樣，但 V4.2 彎河道可以照物件中心整塊搬過去。
                    points.Add(new Vector3(length*Mathf.Cos(angle)*scale,-depth,width*Mathf.Sin(angle)*scale));
                    float shade=.95f+.05f*Mathf.Sin(j+top.z);
                    var tint=strata[ring]*shade;
                    tint.a=1;
                    colours.Add(tint);
                    if(ring==0) continue;
                    int a=ring*sides+j,b=ring*sides+(j+1)%sides;
                    indices.AddRange(new[]{a-sides,b-sides,a,a,b-sides,b});
                }
            }
            for(int i=1;i<sides-1;i++) indices.AddRange(new[]{0,i+1,i});
            var ledge=PetGlade.MeshObject(riverRoot,"河砂岩",points,colours,indices,riverMaterial);
            ledge.transform.localPosition=top;
            if(solid) ledge.AddComponent<MeshCollider>().sharedMesh=ledge.GetComponent<MeshFilter>().sharedMesh;
        }

        void BuildShore()
        {
            var points=new List<Vector3>();
            var colours=new List<Color>();
            var indices=new List<int>();
            var random=new System.Random(137);
            float Next()=> (float)random.NextDouble();
            void Tuft(Vector3 centre,Vector3 size,Color tint)
            {
                PetRedEarth.Ellipsoid(points,colours,indices,centre,size,tint,3,6,tint*.56f);
            }
            for(int side=-1;side<=1;side+=2)
            {
                for(int patch=0;patch<15;patch++)
                {
                    float along=patch*2.55f+Next()*2.45f;
                    if(side<0 && (along<2 || along>32)) continue;
                    if (Next()<.18f) continue;
                    float offset=Next()*1.12f+.32f;
                    float spread=1.1f+Next()*2.2f;
                    for(int j=0;j<18;j++)
                    {
                        float x=along+Next()*spread;
                        var foot=W(x,0,side*(Width(x)+offset+Next()*1.18f));
                        foot.y=PetRedEarth.Height(foot.x,foot.z);
                        float h=.13f+Next()*.25f;
                        Tuft(foot,new Vector3(.19f,h,.23f),new Color(.37f+Next()*.24f,.56f,.23f));
                        if(j%3!=0)
                            Tuft(foot+Vector3.up*h,new Vector3(.12f,.11f,.12f),
                                patch%3==0 ? new Color(1,.68f,.14f) : new Color(.69f+Next()*.26f,.28f,1));
                    }
                    if(Next()>.38f)continue;
                    var trunk=W(along,0,side*(Width(along)+1.62f));
                    trunk.y=PetRedEarth.Height(trunk.x,trunk.z);
                    float tall=2.3f+Next()*1.5f;
                    if(PetRedEarth.WestV43 && PetGame.PaintedPreview && PetCozy.Load("WestGrove"))
                    {
                        // Preserve downstream scenery draws while the painted pass replaces the seven ellipsoids.
                        var anchor=new GameObject("WestBankTree").transform;
                        anchor.SetParent(riverRoot.parent,false);
                        anchor.position=trunk;
                        anchor.localScale=Vector3.one*(tall/3.1f);
                        for(int draw=0;draw<6*4;draw++)Next();
                        continue;
                    }
                    Tuft(trunk+Vector3.up*tall*.48f,new Vector3(.22f,tall*.62f,.23f),new Color(.43f,.22f,.14f));
                    for(int j=0;j<6;j++)
                        Tuft(trunk+new Vector3(Next()*2-1,tall+Next()*.62f,Next()*1.8f-.9f),
                            new Vector3(1.38f,.5f,1.08f),new Color(.38f+Next()*.25f,.61f,.23f));
                }
                // Broad, overlapping shelves taper towards the crest. Keep the playable ledges clear.
                for(int layer=0;layer<6;layer++)
                {
                    float across=side*(5.35f+Next()*1.5f);
                    var top=new Vector3(Length+.85f+Next()*.7f,2.6f+layer*1.34f+Next()*.42f,across);
                    float depth=2.45f+Next()*.8f;
                    Sandstone(top,depth,Mathf.Abs(across)-2.27f,2.7f,false);
                    for(int j=0;j<22;j++)
                    {
                        var foot=W(top+new Vector3(-depth*(.53f+Next()*.25f),0,Next()*3.4f-1.7f));
                        float rise=.14f+Next()*.44f;
                        Tuft(foot,new Vector3(.36f,rise,.38f),new Color(.42f,.61f,.24f));
                        if(j%3==0) Tuft(foot+Vector3.up*rise,new Vector3(.16f,.13f,.18f),new Color(.73f,.29f,.96f));
                    }
                }
                for(int i=0;i<7;i++)
                {
                    float x=Length+2.2f+i*2.5f;
                    float flank=side*(3.55f+Next()*1.4f);
                    Sandstone(new Vector3(x,Crest+.88f+Next(),flank),2.1f,2.18f,1.85f,false);
                    var bank=W(x,Crest+.62f,side*2.56f);
                    Tuft(bank,new Vector3(1.22f,.5f,.78f),new Color(.45f,.64f,.2f));
                }
            }
            PetGlade.MeshObject(riverRoot.parent,"岸花與傘樹",points,colours,indices,riverMaterial);
        }

        void BuildRiver(Transform map)
        {
            riverRoot = new GameObject("\u9006\u6d41\u6cb3\u7070\u76d2").transform;
            riverRoot.SetParent(map,false);
            riverRoot.SetPositionAndRotation(Origin,Quaternion.Euler(0,Yaw,0));
            riverMaterial = PetCozy.NewMaterial("\u6f02\u6d41\u6728\u8207\u7802\u5ca9");
            flow=riverRoot.gameObject.AddComponent<RiverFlow>();
            flow.Build(map);
            for (int i=0; i<Stones.Length; i++)
            {
                if (i==Pier) continue;
                float width = i==LowTorch || i==HighTorch ? 2f : 1.56f;
                var top = Stones[i];
                Sandstone(top,.96f,width*.56f,1.42f,true);
                Sandstone(top+new Vector3((Length-top.x)*.47f,-.92f,0),
                    (Length-top.x)*.68f,width*.48f,1.26f,false);
            }
            if (!PaintedPreview)
                foreach(var rock in Rapids) Sandstone(rock,rock.w,rock.w*.94f,2.3f,true);
            BuildShore();
            if(PaintedPreview && PetCozy.Load("OchreFord"))
            {
                // Keep the interaction surface independent of the model's plank bevels.
                var pier=new GameObject("造筏灘棧橋").AddComponent<BoxCollider>();
                pier.transform.SetParent(riverRoot,false);
                pier.center=new Vector3(Launch,2.21f,-4.85f);
                pier.size=new Vector3(2.5f,.2f,3);
                CraftPart("LandingDetails",new Vector3(Launch,2.314f,-4.85f));
            }
            else BuildLanding(Launch,-4.85f,2.5f,3);
            BuildLanding(Dock,-5.65f,4,6);
            Block("\u91e3\u7aff",new Vector3(Dock-1.6f,2.85f,-3.05f),new Vector3(.06f,2.1f,.06f),Rope)
                .localRotation=Quaternion.Euler(35,0,0);
            tether=Block("\u7e6b\u8239\u7e69",new Vector3(Dock-.9f,2.22f,-2.4f),new Vector3(2,.06f,.06f),Rope);
            tether.gameObject.SetActive(false);
            for(int i=0;i<logs.Length;i++)
            {
                Timber[i] = Lc(PetRedEarth.OnGround(W(TimberSites[i])));
                var log = CraftPart("Driftwood"+i,Timber[i]+Vector3.up*.139f);
                log.localRotation = Quaternion.Euler(0,i==1 ? -38 : 17+i*23,0);
                logs[i]=log.gameObject;
            }
            raft=CraftPart("Raft",new Vector3(Launch,Water,-2.5f));
            raft.gameObject.SetActive(false);
            sail=Block("\u6ed1\u7fd4\u5e03",Vector3.zero,new Vector3(1.25f,.12f,2.4f),new Color(.12f,.68f,.72f));
            for(int i=-1;i<=1;i+=2)
                Block("\u91d1\u908a",new Vector3(0,-.08f,i*1.18f),new Vector3(1.26f,.24f,.13f),Rope,sail);
            sail.gameObject.SetActive(false);
            if(PetRedEarth.WestV42) BendRiverParts();
        }

        /// <summary>
        /// V4.2 灰盒的河是彎的：上面的東西都是照直線河道的座標擺在 riverRoot 底下，
        /// 這裡把每一個子物件照它的中心搬到彎河道上、跟著那裡的河道方向轉。渡口那段是直的，搬了也一樣。
        /// </summary>
        void BendRiverParts()
        {
            var parts=new List<Transform>();
            foreach(Transform part in riverRoot) parts.Add(part);
            foreach(var part in parts) PlaceOnRiver(part,part.localPosition,part.localRotation);
        }

        /// <summary>把 riverRoot 底下的東西放到河道座標 local（正式版就是 localPosition）。</summary>
        void PlaceOnRiver(Transform part,Vector3 local,Quaternion turn)
        {
            if(!PetRedEarth.WestV42) { part.localPosition=local; part.localRotation=turn; return; }
            part.SetPositionAndRotation(W(local),Quaternion.Euler(0,YawAt(local.x),0)*turn);
        }
    }
}
