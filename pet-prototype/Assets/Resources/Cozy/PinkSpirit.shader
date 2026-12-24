Shader "PetProto/PinkSpirit"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Input { float3 vertex:POSITION; float3 normal:NORMAL; half4 color:COLOR; };
            struct Output { float4 pos:SV_POSITION; float3 normal:TEXCOORD0; float3 view:TEXCOORD1; half tint:TEXCOORD2; };
            Output Vert(Input v)
            {
                Output o;
                o.pos = TransformObjectToHClip(v.vertex);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.view = GetWorldSpaceViewDir(TransformObjectToWorld(v.vertex));
                o.tint = v.color.g;
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float3 v = normalize(i.view);
                half rim = 1 - saturate(dot(n,v));
                half3 sky = half3(.1,.83,1);
                half3 base = lerp(half3(.025,.12,.57), sky, saturate(.58*i.tint + .38*n.y));
                base += smoothstep(.42,.87,rim)*half3(.11,.32,.32);
                float3 shine = normalize(v + normalize(float3(-.5,.8,-.4)));
                base += .67*smoothstep(.93,.99,dot(n,shine));
                return half4(base,1);
            }
            ENDHLSL
        }
    }
}
