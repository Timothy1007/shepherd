// 草葉、小花：顏色在頂點色（sRGB），uv.y＝0 根部、1 葉尖。會隨風一陣一陣擺動；異域裡失色、不動。
Shader "PetProto/CozyGrass"
{
    Properties
    {
        _Wind ("Wind", Float) = 0.16
        _ShadowColor ("Shadow Color", Color) = (0.62, 0.62, 0.8, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half _Wind;
            half4 _ShadowColor;
        CBUFFER_END
        #include "PetVoid.hlsl"
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half4 color : COLOR; float2 uv : TEXCOORD1; half fog : TEXCOORD2; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                ws += PetWind(ws, v.uv.y, _Wind);
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.color = half4(SRGBToLinear(v.color.rgb), v.color.a);
                o.uv = v.uv;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half vm = PetVoidMask(i.positionWS);
                half3 albedo = PetVoidDesat(i.color.rgb, vm);
                Light L = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half sh = smoothstep(0.3, 0.7, L.shadowAttenuation);
                half3 tint = lerp(_ShadowColor.rgb, half3(1, 1, 1), sh);
                half3 col = albedo * (L.color * tint * lerp(0.5, 0.86, sh) + SampleSH(half3(0, 1, 0)) * 0.34);
                col *= lerp(0.75, 1.05, i.uv.y);   // 根部暗一點
                col = MixFog(col, i.fog);
                col = PetDarken(col, i.positionWS);
                return half4(col, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct A { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            float4 vert(A v) : SV_POSITION
            {
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                ws += PetWind(ws, v.uv.y, _Wind);
                return TransformWorldToHClip(ws);
            }
            half frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
