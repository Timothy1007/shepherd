using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;
using C = UnityEngine.Color;

namespace PetProto.Study
{
    // Painted dressing for 03 逆流瀑潭 and the whole 失色河 (owner: GPT, see AGENTS.md 2.1).
    public sealed partial class PlateauStudy
    {
        readonly DuskStarBank duskStars = new DuskStarBank();

        void DressEastShelf(Transform map)
        {
            // Use a private seed. The highland and village share the main placement sequence.
            var random = new System.Random(394);
            float Range(float min, float max) => Lerp(min, max, (float)random.NextDouble());
            var straw = PetCozy.Load("DuskStar").transform.Find("Straw").GetComponent<MeshFilter>();
            var clumps = new System.Collections.Generic.List<CombineInstance>();
            var meadow = new GameObject("EastBankGrasses").transform;
            meadow.SetParent(map, false);
            void Patch(float x, float z, float spread, int count)
            {
                for (int i = 0; i < count; i++)
                {
                    float angle = i * 2.4f;
                    float radius = Sqrt(Range(0, 1)) * spread;
                    var site = AtGround(x + Cos(angle) * radius, z + Sin(angle) * radius * .58f);
                    if (site.x > PetRiver.EastRim(site.z) - .7f) continue;
                    var rotation = Quaternion.Euler(0, Range(0, 360), 0);
                    var scale = new V(1.4f, 1, 1.4f) * Range(.86f, 1.32f);
                    clumps.Add(new CombineInstance {
                        mesh = straw.sharedMesh,
                        transform = meadow.worldToLocalMatrix * Matrix4x4.TRS(site, rotation, scale)
                    });
                }
            }
            Patch(18.1f, -12.35f, 1.3f, 12);
            Patch(21.6f, -10.3f, 1.6f, 13);
            Patch(25.9f, -11.75f, 1.82f, 16);
            Patch(25.8f, -7.82f, 1.2f, 10);
            Patch(22.6f, -3.7f, 1.46f, 13);
            Patch(19.8f, -.3f, 1.15f, 9);
            var mesh = new Mesh { name = "EastBankGrasses" };
            generated.Add(mesh);
            mesh.CombineMeshes(clumps.ToArray());
            var paint = mesh.colors;
            for (int i = 0; i < paint.Length; i++) paint[i] = paint[i].linear;
            mesh.colors = paint;
            meadow.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            meadow.gameObject.AddComponent<MeshRenderer>().sharedMaterial = mat;

            // Shallow, walk-over flakes frame the bed without fencing off the new ground.
            foreach (var site in new[] { P(26.3f,0,-8.2f), P(22,0,-3.3f), P(25.8f,0,-10.55f) })
            {
                var rock = PetCozy.Spawn("RedBoulder1", map, AtGround(site.x, site.z) - U*.06f, 1, Range(0, 180));
                if (rock) rock.localScale = P(1.13f,.2f,.66f);
            }
        }

        void DressFord(Transform map)
        {
            var source=PetCozy.Load("OchreFord");
            if(source)
            {
                var ford=Instantiate(source,map);
                ford.name="OchreFord";
                ford.transform.SetPositionAndRotation(PetRiver.Origin,Quaternion.Euler(0,PetRiver.Yaw,0));
                var parts = ford.GetComponentsInChildren<MeshFilter>();
                bool replaceFlowers = duskStars.Plant(ford.transform, mat, generated);
                if (replaceFlowers)
                {
                    duskStars.ShadeSoil(map.Find("GroundVisual").GetComponent<MeshFilter>());
                    DressEastShelf(map);
                }
                foreach(var part in parts)
                {
                    if (replaceFlowers && part.name == "Wildflowers")
                    {
                        part.gameObject.SetActive(false);
                        continue;
                    }
                    // FBX stores sRGB bytes, while the painterly terrain takes linear vertex colours.
                    var mesh=Instantiate(part.sharedMesh);
                    generated.Add(mesh);
                    var paint=mesh.colors;
                    for(int i=0;i<paint.Length;i++) paint[i]=paint[i].linear;
                    mesh.colors=paint;
                    part.sharedMesh=mesh;
                    if (replaceFlowers && part.name.StartsWith("Sandbar")) duskStars.ShadeSoil(part);
                    part.GetComponent<MeshRenderer>().sharedMaterial=mat;
                    if(part.name.StartsWith("Landing") || part.name.StartsWith("Sandbar"))
                        part.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
                }
            }

            const float capHeight=.23f;
            foreach(var rock in PetGame.RiverRocks)
            {
                int start=verts.Count;
                Ridge(0,0,rock.w,rock.w*.94f,rock.y-PetRiver.Water-capHeight,true);
                // Consume the same seeded draws so upgrading the ford never moves trees in neighbouring regions.
                if(source && rock.x<0)
                {
                    verts.Clear(); normals.Clear(); colors.Clear(); tris.Clear();
                    continue;
                }
                Place(start,PetRiver.W(rock.x,PetRiver.Water,rock.z),Quaternion.Euler(0,PetRiver.Yaw,0));
            }
            FlushRock("D • River sandstone");
        }

        Material fordWall,trailOccluders;
        readonly Vector4[] fordBalls=new Vector4[3];

        // Reuse the same three projected silhouettes, with independent activation for each area.
        void UpdateFordOutline()
        {
            if (owner.Player) duskStars.Sway(owner.Player.transform.position, Time.time, Time.deltaTime);
            if(!fordWall || owner.Trio==null)return;
            var feet=PetRiver.Lc(owner.Player.transform.position);
            bool nearFord=feet.x<0 && feet.x>PetRiver.Downstream && Abs(feet.z)<=PetRiver.Width(feet.x)+1.5f;
            fordWall.SetFloat("_Landscape",mat.GetFloat("_Landscape"));
            fordWall.SetFloat("_FordOutline",nearFord ? 1 : 0);
            var p=owner.Player.transform.position;
            bool inValley=trailOccluders && p.x> -21 && p.x< -6 && p.z> -18 && p.z< -5;
            if(trailOccluders)
            {
                trailOccluders.SetFloat("_Landscape",mat.GetFloat("_Landscape"));
                trailOccluders.SetFloat("_FordOutline",inValley ? 1 : 0);
            }
            if(!nearFord && !inValley)return;
            for(int i=0;i<fordBalls.Length;i++)
            {
                var ball=owner.Trio.BallTransform(i);
                fordBalls[i]=ball.position;
                fordBalls[i].w=owner.Trio.Has(i) ? PetTrio.Radius(i)*ball.lossyScale.x : 0;
            }
            if(nearFord)fordWall.SetVectorArray("_FordBalls",fordBalls);
            if(inValley)trailOccluders.SetVectorArray("_FordBalls",fordBalls);
        }

        // Keep each gameplay transform. Consecutive sections share a miter at every bend.
        void DressStream(MeshRenderer renderer,int section)
        {
            var path=PetRedEarth.RiverPts;
            if(section<1 || section+1>=path.Length)return;
            Vector2 Across(int i)
            {
                var before=(path[i]-path[i-1]).normalized;
                var after=i+1<path.Length?(path[i+1]-path[i]).normalized:before;
                var along=(before+after).normalized;
                return new Vector2(-along.y,along.x)/Max(.8f,Vector2.Dot(before,along));
            }
            const int width=20;
            var a=path[section];
            var b=path[section+1];

            var left=Across(section);
            var right=Across(section+1);
            int rows=CeilToInt(Vector2.Distance(a,b)*3);
            var points=new V[(width+1)*(rows+1)];
            var tint=new C[points.Length];
            var indices=new int[rows*width*6];
            int index=0;
            for(int row=0;row<=rows;row++)
            {
                float t=(float)row/rows;
                for(int col=0;col<=width;col++)
                {
                    float cross=2f*col/width-1;
                    var q=Vector2.Lerp(a,b,t)+Vector2.Lerp(left,right,t)*(cross*2.55f);
                    int k=row*(width+1)+col;
                    points[k]=renderer.transform.InverseTransformPoint(P(q.x,renderer.transform.position.y,q.y));
                    tint[k]=C.Lerp(Paint(0x256875,1,.5f),Paint(0x96d3ac,1,.5f),SmoothStep(0,1,Abs(cross)));
                    if(row==0 || col==0)continue;
                    int prev=k-width-1;
                    indices[index++]=prev-1; indices[index++]=prev; indices[index++]=k;
                    indices[index++]=prev-1; indices[index++]=k; indices[index++]=k-1;
                }
            }
            var stream=renderer.GetComponent<MeshFilter>().sharedMesh;
            stream.Clear();
            stream.vertices=points;
            stream.colors=tint;
            stream.triangles=indices;
            stream.RecalculateNormals();
            renderer.sharedMaterial=mat;
        }

        void RiverBanks()
        {
            var pts=PetRedEarth.RiverPts;
            for(int j=3;j<pts.Length-1;j++)
            {
                Vector2 a=pts[j],b=pts[j+1];
                var dir=(b-a).normalized;
                var side=new Vector2(-dir.y,dir.x);
                V At(float t,float k)
                {
                    var q=Vector2.LerpUnclamped(a,b,t)+side*k;
                    return P(q.x,-.56f,q.y);
                }
                for(int k=0;k<100;k++)
                {
                    V p=At(R(),(k%2==0?1:-1)*R(1.9f,2.65f));
                    var bank=AtGround(p.x,p.z);
                    if(bank.y>-.6f && ClearSite(bank)) Tuft(bank-U*.05f,R(.21f,.61f),false,R()<.08f);
                }
            }
            Flush("D • Riverbank grasses");
        }
    }
}
