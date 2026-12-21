Shader "PetProto/SingerGlass"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PetVoid.hlsl"
            struct V
            {
                float4 clipPos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                half fog : TEXCOORD2;
            };
            V vert(float4 p:POSITION, float3 n:NORMAL)
            {
                V o;
                o.world = TransformObjectToWorld(p.xyz);
                o.clipPos = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(n);
                o.fog = ComputeFogFactor(o.clipPos.z);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float3 view = GetWorldSpaceNormalizeViewDir(i.world);
                float edge = pow(1-saturate(dot(n,view)),1.45);
                float glint = smoothstep(.978,.999,dot(n,normalize(view+GetMainLight().direction)));
                half3 glass = lerp(half3(.20,.69,.73),half3(.92,1,.95),saturate(edge+glint));
                glass = PetVoidDesat(glass,PetVoidMask(i.world));
                return half4(MixFog(glass,i.fog), saturate(.16+.92*edge+.54*glint));
            }
            ENDHLSL
        }
    }
}
