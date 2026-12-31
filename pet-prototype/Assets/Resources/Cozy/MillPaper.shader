Shader "PetProto/MillPaper"
{
    Properties
    {
        [PerRendererData] _MainTex("Art",2D)="white"{}
        [PerRendererData] _Sway("Cloth: lean, ripple, pinned line, phase",Vector)=(0,0,1,0)
        _Depth("Plane",Float)=0
        _Drive("Running motor",Float)=0
        _Foot("Pillow",Vector)=(0,0,0,0)
        _Friend("Companion",Vector)=(0,0,0,0)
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
            float4 _Foot, _Friend, _Sway;
            float _Depth, _Drive;
            // Hero-lit room, see GiftShelfStudy.HeroLight.cs. Zero keeps the painted light exactly as it is.
            float _MillDark;
            float4 _MillHero;
            struct Input {float3 vertex:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR;};
            struct Varyings {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 world:TEXCOORD1; half4 color:COLOR;};
            Varyings Vert(Input v)
            {
                Varyings o;
                o.pos=TransformObjectToHClip(v.vertex);
                o.world=TransformObjectToWorld(v.vertex).xy;
                o.color=v.color;
                o.uv=v.uv;
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                // Distance loses its ink line. The enamel (-3) and the walkable plane stay sharp.
                float blur=_Depth<-2.5?0:_Depth<-1.5?3.4:_Depth<0?1.7:_Depth>1.5?1.45:0;
                // Dark but clear: the drawings behind keep their own lines, with no softening and no haze over them.
                blur=lerp(blur,_Depth<0?0:blur,_MillDark);
                // Cloth hangs from its pinned line and moves more towards the hem. Zero for everything else.
                float hang=saturate((_Sway.z-i.uv.y)/max(_Sway.z,.001));
                float2 uv=i.uv;
                uv.x-=_Sway.x*hang*sqrt(hang)+_Sway.y*hang*sin(hang*4.5+uv.x*5-_Sway.w);
                uv.y-=_Sway.y*.6*hang*sin(uv.x*11-_Sway.w*1.3);
                half4 paper=tex2Dbias(_MainTex,float4(uv,0,blur))*i.color;
                float2 d=i.world-_Foot.xy;
                float2 m=i.world-_Friend.xy;
                float2 atFeet=d*float2(.76,3.7);
                half pool=exp2(-dot(atFeet,atFeet))*_Foot.w;
                half pink=exp2(-dot(d,d)*.32)*_Foot.w;
                half blue=exp2(-dot(m,m)*.59)*_Friend.w;
                // A slit above the drive casts from upper right to the torn table edge.
                float ray=i.world.x+3.64-.82*i.world.y;
                half slit=(1-smoothstep(.19,1.34,abs(ray)))+.24*(1-smoothstep(.04,.47,abs(ray-1.56)));
                half upper=smoothstep(-3.36,1.05,i.world.y);
                half shaft=slit*smoothstep(-1.52,.27,i.world.y);
                float2 bounce=(i.world.xy-float2(4.24,-7.85))*float2(.41,.77);
                half reflection=exp2(-dot(bounce,bounce))*(.43+.57*_Drive);
                float2 exitDelta=(i.world-float2(16.03,2.48))*float2(.66,.56);
                half lilac=exp2(-dot(exitDelta,exitDelta));
                half3 cool=half3(.053,.084,.164);
                float2 h=i.world-_MillHero.xy;
                half reach=exp2(-dot(h,h)*.085);
                // Real sources keep their light: the slit, the running drive and the exit lamp.
                half source=saturate(shaft*.3+reflection*.3+lilac*.75);
                // The machine is a dark mass until the hero comes near. The layers behind it are set further down.
                const half layer=.15;
                // The glow carries further on the wall behind than on the things beside the hero.
                half behind=exp2(-dot(h,h)*.028);
                half dim=lerp(1,saturate(layer+source+max(reach*.6,behind*.3)),_MillDark);
                if(_Depth<-2.5)
                {
                    float2 axle=(i.world-float2(4.12,1.85))*float2(.51,.51);
                    half rim=_Drive*exp2(-dot(axle,axle));
                    half canopy=1-.28*smoothstep(2.95,5.24,i.world.y);
                    paper.rgb=paper.rgb*(half3(.58,.61,.85)*canopy+shaft*.69)+cool*(.055+shaft*.16);
                    paper.rgb+=paper.rgb*half3(.38,.25,.15)*rim;
                    paper.rgb*=dim;
                }
                else if(_Depth<0)
                {
                    half farPlane=step(_Depth,-1.5);
                    half centre=1-smoothstep(3,12,abs(i.world.x+2));
                    half3 air=half3(.004,.004,.019)+upper*half3(.008,.011,.033)*(1+centre*1.8);
                    air+=cool*(shaft+reflection*1.24)+half3(.035,.018,.058)*lilac;
                    air*=1-.34*smoothstep(0,2,-i.world.y)*smoothstep(-7,-4,i.world.y);
                    air*=1-.36*smoothstep(2.25,5.5,i.world.y);
                    half3 fade=lerp(half3(.44,.45,.62),half3(.21,.25,.35),farPlane);
                    half3 hazy=paper.rgb*fade+air*lerp(.38,1,farPlane);
                    // Light falls on what is drawn there. Only the slit adds a trace of its own, thin enough to see through.
                    half reached=.62+behind*.75+shaft*1.1+reflection*.7+lilac*.9;
                    // Lines stay sharp but softer in tone than anything the hero can stand on, and blues stay dusty.
                    half3 dusty=lerp(dot(paper.rgb,half3(.3,.5,.2)).xxx,paper.rgb,lerp(.72,.5,farPlane));
                    dusty=lerp(dusty,half3(.05,.056,.085),lerp(.26,.34,farPlane));
                    half3 clear=dusty*half3(.74,.82,1.1)*lerp(.36,.56,farPlane)*reached+cool*shaft*.15;
                    paper.rgb=lerp(hazy,clear,_MillDark);
                }
                else if(_Depth>0) paper.rgb*=(_Depth>1.5?half3(.27,.25,.42):half3(.29,.27,.42))*lerp(1,.3,_MillDark);
                else
                {
                    half recess=smoothstep(.25,2.1,-i.world.y)*smoothstep(-7.4,-4.7,i.world.y);
                    recess+=smoothstep(8.35,10.3,-i.world.y);
                    half3 fill=half3(.39,.38,.54)*(1-.31*recess)*lerp(1,.2+.12*behind+.6*source,_MillDark)
                        +_MillDark*reach*half3(.44,.3,.31)+pink*half3(.94,.61,.53)+blue*half3(.24,.36,.48);
                    fill+=half3(.46,.40,.33)*exp2(-dot(i.world.xy-float2(-20.5,.55),i.world.xy-float2(-20.5,.55))*1.6);
                    fill+=cool*(shaft*4.6+reflection*3.6)*lerp(1,.45,_MillDark);
                    fill+=half3(.49,.24,.66)*lilac;
                    fill+=half3(.08,.18,.15)*_Drive*reflection;
                    paper.rgb=paper.rgb*fill+pool*(half3(.08,.022,.017)+paper.rgb*half3(.93,.61,.42));
                }
                return paper;
            }
            ENDHLSL
        }
    }
}
