// 空中飄的小光點、花粉（粒子用）：加亮、圓形柔邊，顏色來自粒子頂點色。
Shader "PetProto/CozyMote"
{
    Properties { _FloorY ("Floor Y (球的光暈：貼近地板漸淡)", Float) = -10000 }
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
            CBUFFER_START(UnityPerMaterial)
                float _FloorY;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float height : TEXCOORD1; };
            V vert(A v) { V o; float3 ws = TransformObjectToWorld(v.positionOS.xyz); o.height = ws.y - _FloorY; o.positionCS = TransformWorldToHClip(ws); o.color = v.color; o.uv = v.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                half d = length(i.uv * 2 - 1);
                half a = saturate(1 - d);
                a = a * a * (0.5 + 0.5 * saturate(1 - d * 2.5) * 2);
                return half4(i.color.rgb * 1.6, i.color.a * a * smoothstep(0.0, 0.22, i.height));
            }
            ENDHLSL
        }
    }
}
