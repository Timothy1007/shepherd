Shader "PetProto/NearPaper"
{
    Properties { _PlumeStrength("Tail strength",Float)=0
        _PlumePhase("Tail phase",Float)=0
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
            sampler2D _MainTex;
            float _PlumePhase, _PlumeStrength;
            float4 _MainTex_TexelSize;
            struct Input { float4 p:POSITION; float2 uv:TEXCOORD0; float4 dye:COLOR; };
            struct Data { float4 p:SV_POSITION; float2 uv:TEXCOORD0; float4 dye:COLOR; };
            Data Vert(Input v)
            {
                Data o;
                // Companion sprites have a segmented silhouette. Keep the face anchored as the plume trails.
                if (_PlumeStrength>0)
                {
                    float tail=smoothstep(-.2,2.75,v.p.x);
                    v.p.y+=_PlumeStrength*tail*sin(_PlumePhase-v.p.x*.78);
                }
                o.p=TransformObjectToHClip(v.p.xyz);
                o.uv=v.uv;
                o.dye=v.dye;
                return o;
            }
            half4 Frag(Data i):SV_Target
            {
                if(_MainTex_TexelSize.z<32)
                {
                    float2 q=i.uv*2-1;
                    float r=dot(q,q);
                    if(i.dye.a<.95) return half4(i.dye.rgb,exp(-r*5)*i.dye.a);
                    float core=length(float2(q.x*(1+.84*q.y),q.y*.78));
                    float light=1-smoothstep(.175,.2,core);
                    return half4(lerp(float3(.51,.13,.94),float3(.96,.69,1),light),
                                 saturate(.48*light+.22*exp(-r*5))*(1-smoothstep(.75,1,r)));
                }
                if(_PlumeStrength>0) return tex2D(_MainTex,i.uv)*i.dye;
                return tex2Dbias(_MainTex,float4(i.uv,0,2.85))*i.dye;
            }
            ENDHLSL
        }
    }
}
