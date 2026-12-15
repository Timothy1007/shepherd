Shader "PetProto/SingerLinen"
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
            struct V {
                float4 clipPos:SV_POSITION;
                float3 world:TEXCOORD0;
                float3 normal:TEXCOORD1;
                float2 uv:TEXCOORD2;
                half3 tint:COLOR;
                half fog:TEXCOORD3;
                half jade:TEXCOORD4;
            };
            V vert(float4 p:POSITION, float3 n:NORMAL, float4 col:COLOR, float2 loom:TEXCOORD1)
            {
                V o;
                o.world=TransformObjectToWorld(p.xyz);
                o.clipPos=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(n);
                o.uv=float2(loom.x,frac(loom.y*.1)*10-2);
                o.jade=step(250,loom.y);
                o.tint=SRGBToLinear(col.rgb);
                o.fog=ComputeFogFactor(o.clipPos.z);
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float3 n=normalize(i.normal);
                float facing=abs(dot(n,GetWorldSpaceNormalizeViewDir(i.world)));
                Light sun=GetMainLight();
                float fold=.5+.5*sin(i.uv.y*38+i.uv.x*2);
                float hem=1-smoothstep(.01,.065,min(min(i.uv.y,1-i.uv.y),1-i.uv.x));
                float warp=i.uv.y*110;
                float threads=sin(warp)*saturate(1-fwidth(warp)*.36);
                half3 dye=lerp(half3(1,.78,.49),half3(.07,.36,.31),i.jade);
                half3 color=lerp(i.tint,dye,.38)*(SampleSH(n)*.35+sun.color*(.80+.21*abs(dot(n,sun.direction))));
                color*=.98+.1*threads+.13*fold;
                color=PetVoidDesat(color,PetVoidMask(i.world));
                float alpha=saturate(.50+.17*i.jade+.22*(1-facing)+.14*fold+.28*hem+.06*threads);
                return half4(MixFog(color,i.fog),alpha);
            }
            ENDHLSL
        }
    }
}
