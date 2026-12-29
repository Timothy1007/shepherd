Shader "PetProto/NearPaper"
{
    Properties { _PlumeStrength("Tail strength",Float)=0
        _PlumePhase("Tail phase",Float)=0
         [PerRendererData] _MainTex("Art",2D)="white"{} }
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
            float4 _PlumeHalfSize;
            float _Blink, _IdlePose, _PlumePhase, _PlumeStrength;
            float4 _MainTex_TexelSize;
            struct Input { float4 p:POSITION; float2 uv:TEXCOORD0; float4 dye:COLOR; };
            struct Data { float4 p:SV_POSITION; float2 local:TEXCOORD1; float2 uv:TEXCOORD0; float4 dye:COLOR; };
            Data Vert(Input v)
            {
                Data o;
                o.local=v.p.xy*100;
                o.p=TransformObjectToHClip(v.p.xyz);
                o.uv=v.uv;
                o.dye=v.dye;
                return o;
            }
            half4 Frag(Data i):SV_Target
            {
                if(_MainTex_TexelSize.z<32)
                {
                    float2 q=i.uv*2-1;
                    float r=dot(q,q);
                    if(i.dye.a<.95) return half4(i.dye.rgb,exp(-r*5)*i.dye.a);
                    float core=length(float2(q.x*(1+.84*q.y),q.y*.78));
                    float light=1-smoothstep(.175,.2,core);
                    return half4(lerp(float3(.51,.13,.94),float3(.96,.69,1),light),
                                 saturate(.48*light+.22*exp(-r*5))*(1-smoothstep(.75,1,r)));
                }
                if(_PlumeStrength>0)
                {
                    if(_IdlePose>0)
                    {
                        float2 q=i.local/_PlumeHalfSize;
                        if(_Blink>0 && q.x<-.14 && q.y<.14 && q.y>-.51)
                        {
                            float2 xy=128*float2(1+q.x,1-q.y);
                            float2 d=xy-float2(63,146);
                            bool nearEye=d.x+.52*d.y>17;
                            if(nearEye)d=xy-float2(90,159);
                            float u=dot(d,float2(.894,.447))/(nearEye?17.3:10.6);
                            float v=dot(d,float2(-.447,.894));
                            float r=length(float2(u,v/19.5));
                            float lid=lerp(-21,12-7*u*u,_Blink);
                            if(r<1.09 && (v<lid+1.6 || _Blink>.78))
                            {
                                half4 fur=tex2D(_MainTex,i.uv+(float2(86,131)-xy)*float2(1,-1)*_PlumeHalfSize/128*_MainTex_TexelSize.xy);
                                half4 ink=tex2D(_MainTex,i.uv);
                                if(v>lid) {
                                    half4 cheek=tex2D(_MainTex,i.uv+(float2(47,164)-xy)*float2(1,-1)*_PlumeHalfSize/128*_MainTex_TexelSize.xy);
                                    fur=lerp(ink,cheek,smoothstep(.78,.98,_Blink));
                                }
                                float lidInk=1-smoothstep(1.25,2.45,abs(v-lid));
                                fur.rgb=lerp(fur.rgb,half3(.015,.005,.045),lidInk);
                                return lerp(ink,fur,1-smoothstep(1.01,1.09,r))*i.dye;
                            }
                        }
                        return tex2D(_MainTex,i.uv)*i.dye;
                    }
                    // Keep the trailing wave inside this atlas cell.
                    float tail=smoothstep(-.04,.88,i.local.x/_PlumeHalfSize.x);
                    float margin=max(0,_PlumeHalfSize.y-abs(i.local.y));
                    float wave=sin(_PlumePhase-i.local.x*.0078)*tail;
                    i.uv.y-=wave*min(_PlumeStrength*100,margin*.48)*_MainTex_TexelSize.y;
                    return tex2D(_MainTex,i.uv)*i.dye;
                }
                return tex2Dbias(_MainTex,float4(i.uv,0,2.85))*i.dye;
            }
            ENDHLSL
        }
    }
}
