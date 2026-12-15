Shader "PetProto/PetInk"
{
    Properties { _InkStrength("Strength", Range(0,1)) = 0.48 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "PetVoid.hlsl"
        ENDHLSL
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Geometry
            #pragma fragment Surface
            struct Vertex { float4 pos:SV_POSITION; float3 normal:TEXCOORD0; float eye:TEXCOORD1; };
            Vertex Geometry(float3 p:POSITION, float3 n:NORMAL, float4 tint:COLOR, float4 tag:TEXCOORD3)
            {
                Vertex o;
                float3 ws=D2Position(TransformObjectToWorld(p),tag);
                o.pos=TransformWorldToHClip(ws);
                o.eye=-TransformWorldToView(ws).z;
                // CozyToon marks glowing details with zero vertex alpha.
                o.normal=TransformObjectToWorldNormal(n)*step(.01,tint.a);
                return o;
            }
            float4 Surface(Vertex i):SV_Target { return float4(i.normal,i.eye); }
            ENDHLSL
        }
        Pass
        {
            ZWrite Off ZTest Always Cull Off
            // Scale the actual lit colour, preserving moonlight and kiln highlights.
            Blend DstColor Zero
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Screen
            #pragma fragment Contour
            float _InkStrength, _Outdoor;
            TEXTURE2D(_PetInkSurface); SAMPLER(sampler_PetInkSurface);
            float4 Screen(uint id:SV_VertexID):SV_POSITION { return GetFullScreenTriangleVertexPosition(id); }
            float4 ReadSurface(float2 uv)
            {
                return SAMPLE_TEXTURE2D_LOD(_PetInkSurface,sampler_PetInkSurface,saturate(uv),0);
            }
            half4 Contour(float4 p:SV_POSITION):SV_Target
            {
                float2 px=rcp(_ScaledScreenParams.xy);
                float2 uv=p.xy*px;
                float4 c=ReadSurface(uv);
                float edge=0,thin=0;
                float pitch=max(.012,c.w*2*px.y/UNITY_MATRIX_P._m11);
                [unroll] for(int axis=0;axis<2;axis++)
                {
                    float2 offset=axis==0?float2(px.x,0):float2(0,px.y);
                    float4 a=ReadSurface(uv+offset), b=ReadSurface(uv-offset);
                    float2 dz=float2(a.w,b.w)-c.w;
                    float jump=smoothstep(2.5,7,max(dz.x,dz.y)/pitch);
                    float bend=smoothstep(2,5,abs(dz.x+dz.y)/pitch);
                    float crease=smoothstep(.42,.86,1-min(dot(a.xyz,c.xyz),dot(b.xyz,c.xyz)));
                    edge=max(edge,max(jump*bend,.34*crease*step(0,dz.x+dz.y)));
                    thin=max(thin,smoothstep(2,6,min(dz.x,dz.y)/pitch));
                }
                float distanceFade=1-.83*_Outdoor*smoothstep(36,72,c.w);
                float strength=distanceFade*edge*_InkStrength*lerp(1,.38,thin)*saturate(dot(c.xyz,c.xyz));
                return half4(1-strength*float3(.97,1,.9),1);
            }
            ENDHLSL
        }
    }
}
