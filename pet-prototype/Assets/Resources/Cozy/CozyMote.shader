// 空中飄的小光點、花粉（粒子用）：加亮、圓形柔邊，顏色來自粒子頂點色。
Shader "PetProto/CozyMote"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha One
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            V vert(A v) { V o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.color = v.color; o.uv = v.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                half d = length(i.uv * 2 - 1);
                half a = saturate(1 - d);
                a = a * a * (0.5 + 0.5 * saturate(1 - d * 2.5) * 2);
                return half4(i.color.rgb * 1.6, i.color.a * a);
            }
            ENDHLSL
        }
    }
}
