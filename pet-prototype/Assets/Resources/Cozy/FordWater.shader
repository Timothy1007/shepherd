Shader "PetProto/FordWater"
{
    Properties { _Contact("Shore distance",2D)="white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+5" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Contact);
            SAMPLER(sampler_Contact);
            float _Current, _RestoredSeconds;
            struct Output { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float2 river:TEXCOORD1; float delay:TEXCOORD2; };
            Output vert(float4 pos:POSITION,float2 river:TEXCOORD0,float2 delay:TEXCOORD1)
            {
                Output o;
                o.world=TransformObjectToWorld(pos.xyz);
                o.pos=TransformWorldToHClip(o.world);
                o.river=river;
                o.delay=delay.x;
                return o;
            }
            float hash(float2 p)
            {
                float3 h=frac(p.xyx*float3(.107,.103,.097));
                h+=dot(h,h.yzx+33.33);
                return frac((h.x+h.y)*h.z);
            }
            float wash(float2 p)
            {
                float2 cell=floor(p), t=frac(p);
                t=t*t*(3-2*t);
                return lerp(lerp(hash(cell),hash(cell+float2(1,0)),t.x),
                    lerp(hash(cell+float2(0,1)),hash(cell+1),t.x),t.y);
            }
            half4 frag(Output i):SV_Target
            {
                float2 p=i.river;
                float dist=SAMPLE_TEXTURE2D(_Contact,sampler_Contact,(p+float2(24,8))/float2(32,16)).r*1.8;
                float2 flow=p-float2(_Current*.66,0);
                float swell=wash(flow*float2(.67,1.8));
                float grain=wash(flow*float2(4,11)+swell*1.7);
                float broken=wash(p*float2(1.7,2.8)-float2(_Current*.45,0));
                float shoal=1-smoothstep(.02,1.55,dist+.31*(swell-.5));
                float3 gray=lerp(float3(.096,.115,.148),float3(.34,.37,.39),shoal);
                float3 clear=lerp(float3(.022,.22,.26),float3(.16,.67,.58),shoal);
                float3 c=lerp(gray,clear,saturate((_RestoredSeconds-i.delay)*1.5))*(.78+.34*swell+.14*grain);
                float foam=1-smoothstep(.015,.075,abs(dist-.074-.047*grain));
                float echo=1-smoothstep(.008,.046,abs(dist-.32-.13*swell-.07*grain));
                float flash=wash(flow*float2(7,2.2)+swell*2);
                float streak=smoothstep(.76,.91,flash*.74+grain*.26);
                c+=streak*(.07+.2*broken)+smoothstep(.72,.98,swell)*.065;
                c=lerp(c,float3(.89,.92,.92),saturate(foam*(.16+.70*broken)+echo*smoothstep(.49,.85,broken)*.58));
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                float fade=smoothstep(-23,-20,p.x)*(1-smoothstep(-.4,3.75,p.x));
                return half4(c*lerp(.63,1,sun.shadowAttenuation)*saturate(sun.color.r*1.3),fade);
            }
            ENDHLSL
        }
    }
}
