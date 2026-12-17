using System.Collections.Generic;
using UnityEngine;
using static PetProto.PetRiver;

namespace PetProto
{
    public sealed partial class PetGame
    {
        static readonly Vector3[] Stones = {
            new Vector3(Ford,2.28f,3.95f), new Vector3(Ford+.45f,2.02f,1.28f),
            new Vector3(Ford-.3f,2.02f,-1.27f), new Vector3(Ford,2.28f,-3.95f),
            new Vector3(Dock+1,2.14f,-3.6f), new Vector3(39,2.8f,-2.55f),
            new Vector3(40.65f,3.66f,-.58f), new Vector3(41.45f,4.55f,1.65f),
            new Vector3(42.5f,5.5f,-.48f), new Vector3(42.85f,6.42f,-2.82f)
        };
        const int EastBank = 3, Pier = 4, LowTorch = 6, HighTorch = 9;
        static readonly Vector3[] Timber = {
            new Vector3(-10,2.2f,-4.7f), new Vector3(-6.4f,2.2f,-5.65f), new Vector3(-3.5f,2.2f,-5.5f)
        };
        static readonly Vector2[] Rapids = {
            new Vector2(3,-3.8f),new Vector2(3,-1.4f),
            new Vector2(9,3.85f),new Vector2(9,1.55f),new Vector2(10,-.6f),
            new Vector2(16,-3.85f),new Vector2(16,-1.55f),new Vector2(16,.6f),
            new Vector2(23,3.85f),new Vector2(23,1.55f),new Vector2(23,-.6f),
            new Vector2(29,-3.85f),new Vector2(29,-1.55f),new Vector2(29,.6f)
        };
        static readonly Vector3 Slip = new Vector3(Launch,BankHeight,-5.55f);
        static readonly Vector3 Mooring = new Vector3(Dock,Water,-1.7f);
        static readonly Color Wood = new Color(.55f,.29f,.13f), Rope = new Color(1,.73f,.3f);
        readonly GameObject[] logs = new GameObject[Timber.Length];
        Transform riverRoot, raft, sail, tether;
        Material riverMaterial;
        RiverFlow flow;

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

        void BuildRiver(Transform map)
        {
            riverRoot = new GameObject("\u9006\u6d41\u6cb3\u7070\u76d2").transform;
            riverRoot.SetParent(map,false);
            riverRoot.SetPositionAndRotation(Origin,Quaternion.Euler(0,Yaw,0));
            riverMaterial = PetCozy.NewMaterial("\u6f02\u6d41\u6728\u8207\u7802\u5ca9");
            flow = new RiverFlow(map);
            for (int i=0; i<Stones.Length; i++)
            {
                if (i==Pier) continue;
                float width = i==LowTorch || i==HighTorch ? 2f : 1.56f;
                float height = i<=EastBank ? 1f : 1.25f;
                var top = Stones[i];
                var rock = Block("\u7802\u5ca9",top-Vector3.up*height*.5f,new Vector3(1.52f,height,width),
                    new Color(.72f,.34f,.19f),null,true);
                Block("\u6dfa\u8272\u5ca9\u6cbf",new Vector3(0,height*.5f,0),new Vector3(1.54f,.055f,width+.04f),
                    new Color(1,.79f,.51f),rock);
                if (i>Pier)
                    Block("\u5d16\u58c1\u652f\u8108",top+new Vector3((Length-top.x)*.5f,-1.22f,0),
                        new Vector3(Length-top.x,1.18f,width*.8f),new Color(.59f,.25f,.14f));
            }
            foreach (var obstacle in Rapids)
            {
                var rock = Block("\u6025\u6d41\u7901\u77f3",new Vector3(obstacle.x,Water,obstacle.y),
                    new Vector3(1.18f,1.38f,1.28f),new Color(.52f,.24f,.16f),null,true);
                rock.localRotation = Quaternion.Euler(0,obstacle.x*19,0);
            }
            BuildLanding(Launch,-4.85f,2.5f,3);
            BuildLanding(Dock,-5.65f,4,6);
            Block("\u91e3\u7aff",new Vector3(Dock-1.6f,2.85f,-3.05f),new Vector3(.06f,2.1f,.06f),Rope)
                .localRotation=Quaternion.Euler(35,0,0);
            tether=Block("\u7e6b\u8239\u7e69",new Vector3(Dock-.9f,2.22f,-2.4f),new Vector3(2,.06f,.06f),Rope);
            tether.gameObject.SetActive(false);
            for(int i=0;i<logs.Length;i++)
            {
                var log = Block("\u6f02\u6d41\u6728",Timber[i]+Vector3.up*.16f,new Vector3(1.42f,.32f,.37f),Wood);
                log.localRotation = Quaternion.Euler(0,20+i*27,0);
                Block("\u7d81\u7e69",Vector3.zero,new Vector3(.26f,.39f,.43f),Rope,log);
                logs[i]=log.gameObject;
            }
            raft=Block("\u6728\u7b4f",new Vector3(Launch,Water,-2.5f),new Vector3(1.9f,.14f,1.4f),Wood);
            for(int i=-2;i<=2;i++)
                Block("\u7b4f\u6728",new Vector3(0,.11f,i*.3f),new Vector3(2.28f,.22f,.28f),Wood,raft);
            for(int i=-1;i<=1;i+=2)
                Block("\u9ebb\u7e69",new Vector3(i*.7f,.17f,0),new Vector3(.12f,.16f,1.6f),Rope,raft);
            raft.gameObject.SetActive(false);
            sail=Block("\u6ed1\u7fd4\u5e03",Vector3.zero,new Vector3(1.25f,.12f,2.4f),new Color(.12f,.68f,.72f));
            for(int i=-1;i<=1;i+=2)
                Block("\u91d1\u908a",new Vector3(0,-.08f,i*1.18f),new Vector3(1.26f,.24f,.13f),Rope,sail);
            sail.gameObject.SetActive(false);
        }
    }
}
