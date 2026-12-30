// Light falling through dusty air: narrow at the gap in the shelf, wide and faint at the floor.
Shader "PetProto/OpeningLight"
{
    Properties { [PerRendererData] _MainTex("Unused",2D)="white"{} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off Blend One One
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            Varyings Vert(Input v)
            {
                Varyings o;
                o.pos=TransformObjectToHClip(v.vertex.xyz);
                o.uv=v.uv;
                o.color=v.color;
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                float down=1-i.uv.y;
                float x=(i.uv.x-.5)/lerp(.11,.46,down);
                float edge=saturate(1-x*x);
                float ray=.84+.1*sin(x*5+_Time.y*.21)+.06*sin(x*9-_Time.y*.13);
                float along=lerp(1,.42,smoothstep(0,.8,down))*smoothstep(0,.05,down);
                // The pool where it meets the floor is what ties the light to the room.
                float2 floorAt=float2((i.uv.x-.5)*2.3,(i.uv.y-.055)*24);
                float pool=exp(-dot(floorAt,floorAt)*2.4);
                half3 tint=lerp(half3(1,.9,.8),half3(.56,.6,1),smoothstep(0,.55,down));
                float light=.17*edge*edge*ray*along*smoothstep(0,.1,i.uv.y)+.17*pool;
                // Hides the steps an 8 bit picture would show in a gradient this dark.
                float grain=frac(sin(dot(i.pos.xy,float2(12.9898,78.233)))*43758.5453)-.5;
                return half4(max(0,tint*light+grain*.006*step(.002,light))*i.color.a,1);
            }
            ENDHLSL
        }
    }
}