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
            sampler2D _MainTex, _DiveAtlas;
            float4 _PlumeHalfSize;
            float _Breath, _Blink, _IdlePose, _PlumePhase, _PlumeStrength;
            float4 _Grip; // engagement, reach, extension, tail phase
            float4 _MainTex_TexelSize;
            struct Input { float4 p:POSITION; float2 uv:TEXCOORD0; float4 dye:COLOR; };
            struct Data { float4 p:SV_POSITION; float2 local:TEXCOORD1; float2 uv:TEXCOORD0; float4 dye:COLOR; };
            Data Vert(Input v)
            {
                Data o;
                // Leave room beneath the original cell for the lowered tail.
                if(_IdlePose>0 && v.p.y<0)
                {
                    v.uv.y+=v.p.y*50*_MainTex_TexelSize.y;
                    v.p.y*=1.5;
                }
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
                    if(_Grip.x>0)
                    {
                        // MofuCarry uses 400-unit cells. Bend the wrists below the cheeks, keeping fingers on the seams.
                        float2 p=200*float2(1+i.local.x/_PlumeHalfSize.x,1-i.local.y/_PlumeHalfSize.y);
                        float reach=1-_Grip.y;
                        // Sample the original MofuFlight descent pose, in the atlas's 800-unit design space.
                        float2 dive=float2(128+(203-p.x)/1.1,735+(p.y-235)/1.1);
                        dive.x+=max(0,dive.x-186)*.4;
                        float plumeMask=smoothstep(155,298,dive.x);
                        dive.y-=plumeMask*(32+24*sin(_Grip.w-dive.x*.009));
                        half4 head=tex2D(_DiveAtlas,float2(dive.x,800-dive.y)/800);
                        if(dive.x<12 || dive.x>390 || dive.y<526 || dive.y>740) head=0;

                        // Keep only the original cuff and fingers. Draw a continuous sleeve to the moving wrist.
                        bool left=p.x<201;
                        float2 wrist=float2(left?132:272,288)+float2((left?-1:1)*(10-28*reach),_Grip.z-18*reach);
                        float2 shoulder=float2(left?166:238,220);
                        float2 axis=wrist-shoulder;
                        float along=saturate(dot(p-shoulder,axis)/dot(axis,axis));
                        float dist=length(p-shoulder-along*axis);
                        half4 sleeve=tex2D(_MainTex,i.uv+(float2(148,246)-p)*float2(1,-1)*_PlumeHalfSize/200*_MainTex_TexelSize.xy);
                        half4 outline=half4(.015,.005,.045,1);
                        sleeve=lerp(sleeve,outline,smoothstep(14,16,dist));
                        sleeve.a=1-smoothstep(18,20,dist);
                        float2 finger=p-wrist+float2(left?132:272,288);
                        half4 paw=tex2D(_MainTex,i.uv+(clamp(finger,2,398)-p)*float2(1,-1)*_PlumeHalfSize/200*_MainTex_TexelSize.xy);
                        if(abs(p.x-wrist.x)>24 || p.y<wrist.y-20 || p.y>wrist.y+24) paw=0;
                        half4 body=tex2D(_MainTex,i.uv+float2(0,(p.y-clamp(p.y,221,275)))*_PlumeHalfSize/200*_MainTex_TexelSize.xy);
                        if(p.x<163 || p.x>237 || p.y<224 || p.y>268) body=0;
                        body=lerp(body,sleeve,sleeve.a);
                        body=lerp(body,paw,paw.a);
                        return lerp(body,head,head.a)*i.dye;
                    }
                    if(_IdlePose>0)
                    {
                        float2 q=i.local/_PlumeHalfSize;
                        if(q.x<-.19 && q.y<-.445)
                        {
                            float2 p=128*float2(1+q.x,1-q.y);
                            float paw=(1-smoothstep(16,35,length((p-float2(53,201))*float2(.68,2.25))));
                            float2 shift=float2(-3.0-1.45*sin(_Breath),-1.2-1.5*sin(_Breath-.5));
                            return tex2D(_MainTex,i.uv+shift*paw*_PlumeHalfSize/128*_MainTex_TexelSize.xy)*i.dye;
                        }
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
                        if(q.y<=-1 && q.x<.2) return 0;
                        // Mask the crest, ear and wing before moving the entire plume down as one piece.
                        const float drop=.432;
                        if(q.x>-.16 && q.x<.04 && q.y>.002 && q.y<.13)
                        {
                            float2 probe=float2(-.16,q.y+(q.x+.16)*.66);
                            if(probe.y<.134) return tex2D(_MainTex,i.uv+(probe-q)*_PlumeHalfSize*_MainTex_TexelSize.xy)*i.dye;
                        }
                        if(q.y>.12 && q.x<-.06) {
                            half4 sprout=tex2D(_MainTex,i.uv);
                            return q.x<-.16+.30*(q.y-.12) || sprout.r>sprout.b ? sprout*i.dye : 0;
                        }
                        float cut=.004-.048*smoothstep(-.065,.145,q.x);
                        float edge=.19+.073*(1-smoothstep(-.35,-.18,q.y));
                        if(q.x<-.157 || (q.y<cut && q.x<edge))
                        {
                            half4 body=tex2D(_MainTex,i.uv);
                            if(body.a>.5 || q.x<-.157 || q.y<-.63) return body*i.dye;
                        }
                        q.y+=drop;
                        if(abs(q.y)>=.998) return 0;
                        i.uv.y+=drop*_PlumeHalfSize.y*_MainTex_TexelSize.y;
                        i.local.y=q.y*_PlumeHalfSize.y;
                        if(q.x<.195 && q.y<cut-.04) return 0;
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
