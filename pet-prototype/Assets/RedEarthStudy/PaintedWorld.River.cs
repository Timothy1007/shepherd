using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;
using C = UnityEngine.Color;

namespace PetProto.Study
{
    // Painted dressing for 03 逆流瀑潭 and the whole 失色河 (owner: GPT, see AGENTS.md 2.1).
    public sealed partial class PlateauStudy
    {
        Material fordWall;
        readonly Vector4[] fordBalls=new Vector4[3];

        // Only the mural ridge can cover the ford in the normal exploration view.
        void UpdateFordOutline()
        {
            if(!fordWall || owner.Trio==null)return;
            var feet=PetRiver.Lc(owner.Player.transform.position);
            bool nearFord=feet.x<0 && feet.x>PetRiver.Downstream && Abs(feet.z)<=PetRiver.Width(feet.x)+1.5f;
            fordWall.SetFloat("_Landscape",mat.GetFloat("_Landscape"));
            fordWall.SetFloat("_FordOutline",nearFord ? 1 : 0);
            if(!nearFord)return;
            for(int i=0;i<fordBalls.Length;i++)
            {
                var ball=owner.Trio.BallTransform(i);
                fordBalls[i]=ball.position;
                fordBalls[i].w=owner.Trio.Has(i) ? PetTrio.Radius(i)*ball.lossyScale.x : 0;
            }
            fordWall.SetVectorArray("_FordBalls",fordBalls);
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
