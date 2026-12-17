Shader "PetProto/RiverLandingStar"
{
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True" }
        Pass
        {
            ZWrite Off ZTest Always Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 position : SV_POSITION; float2 offset : TEXCOORD0; };

            Varyings Vertex(float4 vertex : POSITION)
            {
                Varyings output;
                // Keep the four tips round at both the high ford and low waterfall camera angles.
                float4 center=TransformObjectToHClip(float3(0,0,0));
                float diameter=clamp(_ScreenParams.y*.038,18,48);
                center.xy+=vertex.xy*diameter*2*center.w/_ScreenParams.xy;
                output.position=center;
                output.offset=vertex.xy*2.3;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                // Four concave arcs meet semicircular caps with continuous tangents.
                float2 p=abs(input.offset);
                float2 q=float2(max(p.x,p.y),min(p.x,p.y));
                float d=q.x>.78 ? length(q-float2(.78,0))-.14 : .64-length(q-.78);
                float aa=max(.001,fwidth(d)*.55);
                half3 ivory=half3(1,.95,.69);
                half3 gold=half3(1,.59,.12);
                half3 fill=lerp(ivory,gold,smoothstep(-.18,0,d));
                half3 color=lerp(fill,half3(.21,.072,.032),smoothstep(-aa,aa,d));
                return half4(color,1-smoothstep(.105-aa,.105+aa,d));
            }
            ENDHLSL
        }
    }
}
