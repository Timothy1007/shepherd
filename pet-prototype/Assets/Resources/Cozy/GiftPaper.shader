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
            float _Surface, _Compact, _Side;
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
            float pool(float3 p, float3 source)
            {
                float3 delta=p-source;
                float r=dot(delta,delta);
                return 1.0/(1.0+r*1.35);
            }
            float dreams(float3 p)
            {
                if (_Compact>.5) return pool(p,float3(-8.85,.76,6))+pool(p,float3(-5.62,4.62,9.34))
                      +pool(p,float3(-3,12.28,8.58))+pool(p,float3(3.43,7.54,12))
                      +pool(p,float3(8,1,6))+pool(p,float3(-6,1,0));
                return pool(p,float3(-12.85,.76,6))+pool(p,float3(-9.62,4.62,9.34))
                      +pool(p,float3(-7,12.28,8.58))+pool(p,float3(1.43,7.54,12))
                      +pool(p,float3(12,1,6))+pool(p,float3(-6,1,-8));
            }
            half4 Frag(Data i):SV_Target
            {
                float3 p=i.p, n=normalize(i.n);
                float2 q=float2(p.x+p.z*.42,p.y+p.z*.16);
                float grain=(wash(q*float2(3,17))-.5)*.065+(wash(q*5)-.5)*.073;
                if (_Side>.5 && p.z<.5) discard;
                float3 glow=float3(.33,.16,.72)*dreams(p);
                if (_Side>.5)
                {
                    float halo=pool(p,float3(-8.85,.76,10))+pool(p,float3(-5.62,4.62,13.6));
                    glow+=float3(.17,.044,.26)*halo;
                }
                if (_Surface>1.5) return half4(float3(.014,.012,.033)*(1+grain+.6*saturate(p.y/15)),1);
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
                    float edgeAO=saturate(min(18-8*_Compact-abs(p.x),15-6*_Compact-abs(p.z-6*_Compact))*.47);
                    floorTone*=float3(.122,.121,.256)*(.46+.54*edgeAO);
                    float2 dock=abs(p.xz-float2(-11.1+4*_Compact,10))-float2(2.4,1.5);
                    float2 ladder=abs(p.xz-float2(-11.2+4*_Compact,7.2))-float2(.66,1.3);
                    floorTone*=.52+.48*smoothstep(0,1.3,min(length(max(dock,0)),length(max(ladder,0))));
                    floorTone+=glow*.64*edge+float3(.017,.012,.028)*saturate(1-length(p.xz*.07));
                    floorTone*=1+_Side*(.32*(plank-.5)+.24*(wood-.5)-.34*seam);
                    floorTone+=_Side*float3(.075,.032,.035)*saturate(1-abs(p.z-5.4)*.9);
                    return half4(floorTone*(1+grain*.5)*shade,1);
                }
                int kind=(int)round(i.tag.x);
                half3 c=SRGBToLinear(i.dye);
                if (kind==19) return half4(lerp(float3(.74,.62,.56),float3(.25,.47,.81),saturate((p.y-5)*.061)),1);
                if (kind==18) return half4(c*.63+float3(.057,.112,.203),1);
                if (kind==17) return half4(1,.69,.38,1);
                if (kind==16) return half4(float3(.55,.28,1)+.44*saturate(n.y+.45),1);
                if (kind>=11)
                {
                    float fadeOut=saturate(1-(abs(p.x)-17+8*_Compact)*.082);
                    float lightSide=saturate(.52+.29*n.y-.17*n.z+.12*n.x+grain);
                    float3 room=c*float3(.22,.2,.38)*lightSide;
                    if(kind==15) room=c*float3(.65,.54,.73)*lightSide;
                    room=(room+glow*.64)*fadeOut+float3(.009,.008,.024);
                    return half4(room,1);
                }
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
                c*=float3(.32,.30,.48)*(.79+.31*cos(p.x*.32+p.y*.34));
                c+=float3(.047,.026,.011)*saturate(1-length((p.xy-float2(0,8))*.38));
                c+=float3(.008,.008,.024)+glow*.51;
                c=lerp(c,float3(.016,.012,.053),_Side*.45*saturate((p.z-10)/3));
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
