using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    // A continuous side cutaway for both sides of the workshop transition.
    public static class PetTunnel
    {
        public struct Seg { public Vector3 A, B; public float W, H; public bool CapA, CapB; }

        public static void Build(Transform root, Seg[] segs)
        {
            var v = new List<Vector3>();
            var c = new List<Color>();
            var tr = new List<int>();
            // 剖面的切口（靠鏡頭那一側的岩壁斷面）另外放一個物件 TunnelCut：只有側面剖視時要看到，
            // 從洞口外面看它會變成一片黑板插在洞口中間（使用者 2026-12-17），高原那頭平常把它關掉。
            var vCut = new List<Vector3>();
            var cCut = new List<Color>();
            var trCut = new List<int>();
            var rng = new System.Random(31);
            foreach (var s in segs)
            {
                var delta = s.B - s.A;
                var rot = Quaternion.LookRotation(delta);
                var mid = (s.A + s.B) * .5f;
                var side = rot * Vector3.right;
                float len = delta.magnitude;
                float half = s.W * .5f;
                PetArt.Solid(root,"TunnelFloor",mid - Vector3.up*.2f,new Vector3(s.W+.4f,.4f,len+.06f),rot.eulerAngles.y);
                foreach(int sign in new[]{-1,1})
                    PetArt.Solid(root,"TunnelWall",mid + side*(half+.15f)*sign + Vector3.up,
                        new Vector3(.3f,3f,len),rot.eulerAngles.y);
                if(s.CapA || s.CapB)
                    PetArt.Solid(root,"TunnelCap",(s.CapA?s.A:s.B)+Vector3.up*s.H*.5f,new Vector3(s.W+.4f,3f,.15f),rot.eulerAngles.y);
            }

            // Physics stays local. Both maps draw the same three spans around the handoff.
            var axis=(segs[0].B-segs[0].A).normalized;
            var join=segs[0].CapA
                ? PetRedEarth.StartPos
                : segs[1].A+axis*(PetRuins.CutX-PetRuins.DuctX0);
            var neck=join-axis*(PetRuins.CutX-PetRuins.DuctX0);
            var rise=join+axis*(PetRedEarth.TunnelDuctEnd-PetRedEarth.TunnelStartS);
            var lip=join+axis*(PetRedEarth.TunnelMouthS-PetRedEarth.TunnelStartS+.8f);
            foreach(var s in new[]{
                new Seg{A=neck-axis*(PetRuins.DuctX0-PetRuins.TunnelX0),B=neck,W=1.4f,H=2.12f},
                new Seg{A=neck,B=rise,W=1.12f,H=1.55f},
                new Seg{A=rise,B=lip,W=2f,H=2.25f}})
            {
                var delta=s.B-s.A;
                var rot=Quaternion.LookRotation(axis);
                var side=rot*Vector3.right;
                float len=delta.magnitude, half=s.W*.5f;
                bool crawl=s.A==neck;
                int rings=Mathf.CeilToInt(len/.32f);
                Vector3[] prev=null;
                var strata=new Color[] {
                    new Color(.21f,.105f,.12f), new Color(.34f,.16f,.14f),
                    new Color(.47f,.235f,.17f), new Color(.65f,.37f,.22f),
                    new Color(.76f,.46f,.26f), new Color(.54f,.29f,.19f),
                    new Color(.38f,.19f,.16f), new Color(.30f,.15f,.15f),
                    new Color(.24f,.125f,.14f),new Color(.32f,.16f,.145f),
                    new Color(.39f,.19f,.14f),new Color(.28f,.14f,.13f),
                    new Color(.41f,.19f,.14f),new Color(.31f,.14f,.14f),
                    new Color(.25f,.115f,.12f),new Color(.50f,.24f,.16f),
                    new Color(.69f,.36f,.20f),new Color(.47f,.22f,.17f),
                    new Color(.30f,.145f,.13f),new Color(.21f,.105f,.12f)
                };
                for(int j=0;j<=rings;j++)
                {
                    float t=(float)j/rings;
                    float toNeck=(s.B==neck?1-t:t)*len;
                    float open=crawl?0:Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,2.2f,toNeck));
                    float swell=Mathf.Sin(t*Mathf.PI);
                    float width=Mathf.Lerp(.56f,half,open);
                    float ripple=swell*(.095f*Mathf.Sin(6*t)+.045f*Mathf.Sin(17*t));
                    float h=Mathf.Lerp(crawl ? s.H : 1.55f,s.H,open)+swell*(.17f+.48f*open)+ripple;
                    float face=.16f+ripple*.38f;
                    float deep=-width-.18f-swell*.32f;
                    var origin=s.A+t*delta;
                    Vector3 P(float across,float y)=>origin+side*across+Vector3.up*y;
                    var ring=new[]{
                        P(face,-2.2f),P(face+.05f,-.87f+ripple),P(face,-.62f+ripple),
                        P(face+.04f,-.29f+ripple*.55f),P(face,-.13f),P(.12f,0),
                        P(-width+.14f,0),P(deep+.17f,.12f),P(deep,.34f+ripple*.45f),
                        P(deep-.06f,h*.32f),P(deep+.03f,h*.41f+ripple*.24f),
                        P(deep-.09f,h*.61f),P(deep+.04f,h*.69f),
                        P(deep+.12f,h*.84f),P(-width+.12f,h),
                        P(.08f,h-.08f),P(face,h+.08f),P(face+.05f,h+.21f),
                        P(face,h+.49f-ripple),P(face-.03f,h+.74f-ripple),P(face,4.9f)
                    };
                    // Separate seams along the sediment instead of repeating a striped profile.
                    for(int layer=8;layer<=13;layer++)
                    {
                        float warp = .1f*Mathf.Sin(j*.52f+layer*1.3f)+.06f*Mathf.Cos(j*.91f+layer);
                        ring[layer] += swell*(side*warp + Vector3.up*warp*.6f);
                    }
                    if (j>1 && j<rings-1 && rng.NextDouble()<.28)
                    {
                        float size=.07f+.14f*(float)rng.NextDouble();
                        PetRedEarth.Ellipsoid(v,c,tr,P(-width+.06f,size*.15f),
                            new Vector3(size*1.2f,size*.68f,size*1.36f),strata[6],3,6,strata[0],rot);
                        if(j%2==0)
                            PetRedEarth.Ellipsoid(v,c,tr,P(deep+.18f,h*.87f),
                                new Vector3(.25f,.19f,.47f),strata[10],3,6,strata[8],rot);
                    }
                    if(prev!=null)
                    {
                        for(int k=0;k<strata.Length;k++)
                        {
                            // ring[0..5]、ring[15..20] 是切口那一側的點（地板下、天花板上的斷面）
                            bool cut = k <= 4 || k >= 15;
                            var lv = cut ? vCut : v; var lc = cut ? cCut : c; var lt = cut ? trCut : tr;
                            int n=lv.Count;
                            lv.Add(prev[k]);lv.Add(prev[k+1]);lv.Add(ring[k+1]);lv.Add(ring[k]);
                            var col=strata[k]*Mathf.Lerp(.93f,1.06f,(float)rng.NextDouble());
                            col.a=1;
                            for(int m=0;m<4;m++)lc.Add(col);
                            lt.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
                        }
                    }
                    prev=ring;
                }
            }
            var mouth=lip-axis*.8f;
            var orientation=Quaternion.FromToRotation(Vector3.back,axis);
            // Shallow returns on the cutaway side. Keep the centre lane clear of the party.
            void Rim(float z,float y,float length,float height,float tilt,int tint)
            {
                PetRedEarth.Ellipsoid(v,c,tr,mouth+orientation*new Vector3(-.225f,y,z),new Vector3(.105f,height,length),
                    PetRedEarth.Hex(tint),4,9,PetRedEarth.Hex(0x321826),orientation*Quaternion.Euler(tilt,0,0));
            }
            Rim(.7f,2.48f,1.72f,.54f,-7,0x793B2A);
            Rim(.95f,2.16f,1.28f,.28f,-6,0x552632);
            Rim(.25f,2.35f,.82f,.32f,-14,0x88442E);
            Rim(.55f,-.54f,1.95f,.58f,4,0x6E332C);
            Rim(-.6f,-.27f,1.14f,.37f,-5,0x934830);
            Rim(.86f,-.1f,.88f,.23f,-4,0x683027);
            Rim(.22f,.015f,.41f,.16f,6,0x9C5130);
            Rim(-.51f,-.99f,1.44f,.55f,8,0x582835);
            Rim(-1.18f,-1.55f,2.15f,.84f,4,0x642F25);
            // Continue the exposed rock under the outdoor path until the camera rises.
            if (segs[0].CapA && !PetGame.VistaPreview)
            {
                var colors = new[]{0xA75932,0x7E3E2C,0x64312A,0x522331};
                for(int i=0;i<=12;i++)
                {
                    float x=i*.5f;
                    float wave=.07f*Mathf.Sin(x*2.4f);
                    float[] levels={-.018f,-.18f+wave*.45f,-.57f+wave,-1.04f+wave,-2.2f};
                    for(int k=0;k<colors.Length;k++)
                    {
                        int n=v.Count;
                        for(int j=0;j<2;j++)
                        {
                            v.Add(mouth+orientation*new Vector3(-.08f+.035f*(k+j),levels[k+j],-x));
                            c.Add(PetRedEarth.Hex(colors[k]));
                        }
                        if(i>0) tr.AddRange(new[]{n-8,n+1,n-7,n-8,n,n+1});
                    }
                }
            }
            // 工坊那頭的管道從 neck（DuctX0）開始微微往下斜（使用者 2026-12-17：鑽出山洞的過場是順著斜坡滾下去）。
            // 只改外觀：碰撞照舊是平的，三顆球照著 PetGame 路線的高度擺。高原那頭維持平的（三顆從洞口摔出來）。
            if (!segs[0].CapA)
                foreach (var list in new[] { v, vCut })
                    for (int i = 0; i < list.Count; i++)
                    {
                        float along = Vector3.Dot(list[i] - neck, axis);
                        if (along > 0f) list[i] -= Vector3.up * (along * PetRuins.DuctSlope);
                    }
            var mat=PetCozy.NewMaterial("TunnelRock");
            if(mat!=null)mat.SetFloat("_RimStrength",0);
            PetGlade.MeshObject(root,"Tunnel",v,c,tr,mat);
            PetGlade.MeshObject(root,"TunnelCut",vCut,cCut,trCut,mat);
        }
    }
}
