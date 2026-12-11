// 溫馨水面：半透明、會慢慢閃的小光點；異域裡一樣會失色。
Shader "PetProto/CozyWater"
{
    Properties
    {
        _Shallow ("Shallow", Color) = (0.55, 0.82, 0.86, 0.6)
        _Deep ("Deep", Color) = (0.3, 0.55, 0.75, 0.82)
        _Sparkle ("Sparkle", Float) = 0.35
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow;
                half4 _Deep;
                half _Sparkle;
            CBUFFER_END
            #include "PetVoid.hlsl"

            struct A { float4 positionOS : POSITION; half4 color : COLOR; };
            struct V { float4 positionCS : SV_POSITION; float3 ws : TEXCOORD0; half4 color : COLOR; half fog : TEXCOORD1; };

            V vert(A v)
            {
                V o;
                o.ws = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.ws);
                o.color = v.color;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                float t = _Time.y;
                // 頂點色 r＝深度（0 岸邊 … 1 深處）
                half4 c = lerp(_Shallow, _Deep, saturate(i.color.r));
                float w = sin(i.ws.x * 1.7 + t * 0.9) * sin(i.ws.z * 1.3 - t * 0.7)
                        + sin(i.ws.x * 0.6 - i.ws.z * 0.9 + t * 0.5) * 0.6;
                half spark = smoothstep(1.05, 1.35, w) * _Sparkle;
                half band = smoothstep(0.25, 0.0, i.color.r) * (0.5 + 0.5 * sin(t * 1.4 + i.ws.x * 2.0 + i.ws.z * 1.5));
                Light L = GetMainLight(TransformWorldToShadowCoord(i.ws));
                half sh = lerp(0.72, 1.0, L.shadowAttenuation);
                half3 col = c.rgb * sh + spark + band * 0.18;
                half vm = PetVoidMask(i.ws);
                col = PetVoidDesat(col, vm);
                col = MixFog(col, i.fog);
                col = PetDarken(col, i.ws);
                return half4(col, saturate(c.a + spark * 0.5 + band * 0.15));
            }
            ENDHLSL
        }
    }
}
