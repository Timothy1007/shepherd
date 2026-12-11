// 光柱（開場廢墟的月光，使用者 2026-12-10：參考箱庭裡從上面打下來的一道光）。
// 加亮、不寫深度；越往上越淡，邊緣（側面看過去）越淡，裡面有很慢的明暗起伏像灰塵在光裡。
// uv.y：0＝地面，1＝頂端。
Shader "PetProto/CozyBeam"
{
    Properties
    {
        _Color ("Color", Color) = (0.7, 0.8, 1, 0.22)
    }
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
                half4 _Color;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; float3 ws : TEXCOORD2; };
            V vert(A v)
            {
                V o;
                o.ws = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float3 view = normalize(GetWorldSpaceViewDir(i.ws));
                // 全部用 float、全部夾在 0..1（使用者 2026-12-10：half 精度下 h 會超過 1，pow(負數)＝NaN，被 Bloom 放大成整片白）。
                float3 n = i.n * rsqrt(max(dot(i.n, i.n), 1e-6));
                // 光柱是幾片斜面：橫向（uv.x）兩邊淡出，看起來邊緣柔和；正面看過去的面也淡一點，避免一片一片的。
                float edge = pow(max(sin(saturate(i.uv.x) * 3.14159), 1e-4), 1.4) * lerp(0.55, 1.0, saturate(abs(dot(n, view))));
                float h = saturate(i.uv.y);
                float fall = 0.5 + 0.5 * h;                              // 開口那邊亮、往地面慢慢淡
                fall *= smoothstep(0.0, 0.15, h);                       // 碰到地面的地方柔一點
                fall *= smoothstep(1.0, 0.92, h);                       // 頂端淡出（黑暗裡看不到從哪裡來）
                float t = _Time.y;
                float drift = 0.82 + 0.18 * sin(i.ws.y * 2.3 - t * 0.5 + i.uv.x * 6.283) * sin(i.ws.y * 0.9 + t * 0.3);
                return half4(saturate(_Color.rgb), saturate(_Color.a * edge * fall * drift));
            }
            ENDHLSL
        }
    }
}
