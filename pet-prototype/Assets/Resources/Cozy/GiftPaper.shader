Shader "PetProto/GiftPaper"
{
    Properties { _Surface ("Surface", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            float _Surface;
            float4 _PillowFoot;
            struct Input { float3 pos:POSITION; float3 norm:NORMAL; half4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Data { float4 pos:SV_POSITION; float3 n:TEXCOORD0; float3 p:TEXCOORD1; half3 dye:COLOR; float2 tag:TEXCOORD2; };
            Data Vert(Input v)
            {
                Data o;
                o.p = TransformObjectToWorld(v.pos);
                o.pos = TransformWorldToHClip(o.p);
                o.n = TransformObjectToWorldNormal(v.norm);
                o.dye = v.color.rgb;
                o.tag = v.uv;
                return o;
            }
            float hash(float2 p)
            {
                float3 h = frac(p.xyx*float3(.1031,.103,.0973));
                h += dot(h,h.yzx+33.33);
                return frac((h.x+h.y)*h.z);
            }
            float wash(float2 p)
            {
                float2 s = floor(p), t = smoothstep(0,1,frac(p));
                return lerp(lerp(hash(s),hash(s+float2(1,0)),t.x),lerp(hash(s+float2(0,1)),hash(s+1),t.x),t.y);
            }
            float motif(float2 q, int kind)
            {
                float2 a = frac(q)-.5;
                float d = 1;
                if (kind==1) d=abs(a.x)-.215;
                if (kind==2) d=length(a)-.135;
                if (kind==3) d=abs(frac(q.x+q.y*.72)-.5)-.18;
                if (kind==4) d=abs(a.x)*1.6+abs(a.y)-.47;
                if (kind==5) d=length(a)-.173-.06*cos(5*atan2(a.x,a.y+.0001));
                if (kind==6) d=min(abs(a.x),abs(a.y))-.065;
                return 1-smoothstep(-.03,.03,d);
            }
            half4 Frag(Data i):SV_Target
            {
                float3 p=i.p, n=normalize(i.n);
                float2 q=float2(p.x+p.z*.42,p.y+p.z*.16);
                float grain=(wash(q*float2(3,17))-.5)*.065+(wash(q*5)-.5)*.073;
                if (_Surface>2.5) return half4(lerp(float3(.91,.83,.65),float3(.39,.7,.97),saturate(p.y-7.45)),1);
                if (_Surface>1.5) return half4(float3(.056,.053,.103)*(1+grain+.6*saturate(p.y/15)),1);
                if (_Surface>.5)
                {
                    float edge=saturate((13.7-p.z)*.39);
                    float shade = 1-.46*exp(-dot((p.xz-_PillowFoot.xz)/float2(.35,.25),(p.xz-_PillowFoot.xz)/float2(.35,.25)));
                    float3 floorTone=lerp(float3(.11,.074,.133),float3(.305,.213,.252),edge);
                    floorTone += float3(.09,.072,.061)*saturate(1-length((p.xz-float2(-4,-7))*.053));
                    float2 tile=p.xz/float2(3.8,.77);
                    tile.x+=.37*floor(tile.y);
                    float2 joints=abs(frac(tile+.5)-.5)/max(fwidth(tile),.0001);
                    float seam=1-smoothstep(.0,1.1,min(joints.x,joints.y));
                    float plank=wash(floor(tile)*3.47);
                    float wood=wash(p.xz*float2(.87,31));
                    float edgeFade=1-smoothstep(.05,.36,fwidth(tile.y));
                    floorTone*=1+edgeFade*(.074*(plank-.5)+.046*(wood-.5)-.105*seam);
                    return half4(floorTone*(1+grain*.5)*shade,1);
                }
                int kind=(int)round(i.tag.x);
                half3 c=SRGBToLinear(i.dye);
                float2 uv=(p.xy+float2(p.z*.87,0))*3.75;
                float fade=1-smoothstep(.15,.48,max(fwidth(uv.x),fwidth(uv.y)));
                if (kind>0 && kind<7)
                    c=lerp(c,half3(1,.9,.75),motif(uv,kind)*fade*(kind==1?.48:.29));
                float light=dot(n, normalize(float3(-.56,.83,-.54)));
                float fill=.66+.34*smoothstep(-.15,.57,light+grain);
                float row=frac((p.y+.003)/1.5);
                float ao=.69+.31*smoothstep(0,.19,row);
                float depth=saturate((p.z-13.25)*.84);
                float daylight=.97+.11*sin(p.x*.33+p.y*.24)+.075*cos(p.y*.66-p.x*.27);
                float border=1-saturate(abs(dot(n,normalize(GetWorldSpaceViewDir(p)))));
                float3 tint=lerp(float3(.68,.77,1.04),float3(1,.96,.94),saturate(light+.4));
                c *= tint*fill*(1+grain)*daylight;
                if (kind<8) c *= ao*(1-.66*depth);
                if (kind==7) c+=.095*pow(border,3);
                float age=wash(q*.81);
                if (kind==8)
                {
                    float chips=smoothstep(.84,1.01,wash(q*float2(13,31))*.72+age*.4);
                    c=lerp(c,float3(.37,.19,.11),chips*.34*saturate(-n.z+.12));
                    c*=.86+.19*wash(p.xy*float2(.9,37));
                }
                c=lerp(c,float3(.57,.43,.34),(.04+.16*age)*saturate(n.y+.13));
                c*=.86+.19*age;
                c+=float3(.011,.012,.033);
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
