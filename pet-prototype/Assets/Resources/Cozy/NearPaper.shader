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
            float4 _PlumeHalfSize;
            float _PlumePhase, _PlumeStrength;
            float4 _MainTex_TexelSize;
            struct Input { float4 p:POSITION; float2 uv:TEXCOORD0; float4 dye:COLOR; };
            struct Data { float4 p:SV_POSITION; float2 local:TEXCOORD1; float2 uv:TEXCOORD0; float4 dye:COLOR; };
            Data Vert(Input v)
            {
                Data o;
                o.local=v.p.xy*100;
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
                if(_PlumeStrength>0)
                {
                    // Only the trailing half bends. Ease to zero near the top and bottom of the atlas cell.
                    float tail=smoothstep(-.04,.88,i.local.x/_PlumeHalfSize.x);
                    float margin=max(0,_PlumeHalfSize.y-abs(i.local.y));
                    float wave=sin(_PlumePhase-i.local.x*.0078)*tail;
                    i.uv.y-=wave*min(_PlumeStrength*100,margin*.48)*_MainTex_TexelSize.y;
                    return tex2D(_MainTex,i.uv)*i.dye;
                }
                return tex2Dbias(_MainTex,float4(i.uv,0,2.85))*i.dye;
            }
            ENDHLSL
        }
    }
}
