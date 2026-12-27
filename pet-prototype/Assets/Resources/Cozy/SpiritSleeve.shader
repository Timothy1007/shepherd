Shader "PetProto/SpiritSleeve"
{
    Properties { _Reach("Reach",Float)=0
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
            float _Reach;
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
                float2 p=i.uv*float2(2.25,.92);
                float lengthX=.08+1.58*_Reach;
                float t=saturate(p.x/lengthX);
                p.y-=.145+_Reach*(.32*t-.11*sin(t*3.14159));
                float2 hand=p-float2(lengthX,0);
                float d=length(float2(p.x-lengthX*t,p.y))-(.113+.09*t*t);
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
                return half4(c,(1-smoothstep(-.008,.004,d))*.94*saturate(_Reach*6)*smoothstep(0,.1,p.x));
            }
            ENDHLSL
        }
    }
}
