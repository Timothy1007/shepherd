Shader "PetProto/SpiritSleeve"
{
    Properties { _Grip("Grip",Float)=0
 _Reach("Reach",Float)=0
 [PerRendererData] _MainTex("Art",2D)="white"{} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _Reach, _Grip;
            float4 _MainTex_TexelSize;
            struct Input { float4 p:POSITION; float2 uv:TEXCOORD0; float4 dye:COLOR; };
            struct Data { float4 p:SV_POSITION; float2 uv:TEXCOORD0; float4 dye:COLOR; };
            Data Vert(Input v)
            {
                Data o;
                o.p=TransformObjectToHClip(v.p.xyz);
                o.uv=v.uv;
                o.dye=v.dye;
                return o;
            }
            half4 Frag(Data i):SV_Target
            {
                float2 p=i.uv*float2(2.25,.92)-float2(.10,0);
                float lengthX=.08+1.58*_Reach;

                p.y-=.46;
                float2 hand=p-float2(lengthX,0);
                float d=10;
                float2 last=0;
                // Rounded tapered stroke, measured perpendicular to the curve even at the shoulder.
                for(int k=1;k<=12;k++)
                {
                    float s=k/12.0;
                    float2 end=float2(lengthX*s,-.185*sin(s*3.14159));
                    if(_Grip<.5)
                    {
                        float u=1-s;
                        end.x=lengthX*s*s*(2-s);
                        end.y=-s*u*(2.24*u+.29*s)*saturate(_Reach*2);
                    }
                    float2 v=end-last;
                    float f=saturate(dot(p-last,v)/max(.000001,dot(v,v)));
                    float along=(k-1+f)/12.0;
                    d=min(d,length(p-last-v*f)-(.084+.119*along*along));
                    last=end;
                }
                for(int j=0;j<4;j++)
                {
                    float h=j-1.5;
                    float2 tip=float2(.29-.055*h*h,h*.135);
                    float2 a=hand-float2(.018,h*.07);
                    float2 b=tip-float2(.018,h*.07);
                    float finger=length(a-b*saturate(dot(a,b)/dot(b,b)))-.084;
                    d=min(d,finger)-.02*saturate(1-abs(d-finger)/.08);
                }
                float3 c=lerp(float3(.04,.18,.69),float3(.09,.74,.98),saturate(.52+p.y*2.6));
                c=lerp(float3(.025,.052,.27),c,smoothstep(.007,.024,-d));
                c+=float3(.31,.25,.16)*(1-smoothstep(.012,.025,length(hand-float2(.07,.115))));
                return half4(c,(1-smoothstep(-.008,.004,d))*.94*saturate(_Reach*6));
            }
            ENDHLSL
        }
    }
}
