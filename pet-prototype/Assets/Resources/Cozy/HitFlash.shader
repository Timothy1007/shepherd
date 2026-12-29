Shader "PetProto/HitFlash"
{
    Properties
    {
        [PerRendererData] _MainTex("Art",2D)="white"{}
    }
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
            struct Input {float3 vertex:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR;};
            struct Varyings {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR;};
            Varyings Vert(Input v)
            {
                Varyings o;
                o.pos=TransformObjectToHClip(v.vertex);
                o.uv=v.uv;
                o.color=v.color;
                return o;
            }
            // Keep a trace of the drawing so the silhouette does not turn into a paper cutout.
            half4 Frag(Varyings i):SV_Target
            {
                half4 paper=tex2D(_MainTex,i.uv);
                half light=saturate(dot(paper.rgb,half3(.3,.6,.1)));
                half3 warm=paper.rgb+half3(.84,.65,.49)*(.09+.91*sqrt(light));
                return half4(saturate(warm),paper.a*i.color.a);
            }
            ENDHLSL
        }
    }
}