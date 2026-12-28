Shader "PetProto/MillPaper"
{
    Properties
    {
        [PerRendererData] _MainTex("Art",2D)="white"{}
        _Depth("Plane",Float)=0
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
            float4 _Foot, _Friend;
            float _Depth;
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
                half4 paper=tex2D(_MainTex,i.uv)*i.color;
                float2 d=i.world-_Foot.xy;
                float2 m=i.world-_Friend.xy;
                float2 atFeet=d*float2(.76,3.7);
                half pool=exp2(-dot(atFeet,atFeet))*_Foot.w;
                half pink=exp2(-dot(d,d)*.32)*_Foot.w;
                half blue=exp2(-dot(m,m)*.59)*_Friend.w;
                if(_Depth<0)
                {
                    // Compress contrast on the far side of the drop, including the ink outlines.
                    half mist=smoothstep(.3,3.6,-i.world.y);
                    half3 air=lerp(half3(.005,.004,.019),half3(.009,.009,.038),mist);
                    float ray=i.world.x-.36*i.world.y;
                    half band=exp2(-.24*ray*ray)+.58*exp2(-.42*(ray-8)*(ray-8));
                    air+=half3(.006,.007,.021)*band;
                    paper.rgb=paper.rgb*half3(.48,.55,.77)*(1-.55*mist)+air;
                }
                else if(_Depth>0) paper.rgb*=half3(.29,.27,.42);
                else
                {
                    half3 fill=half3(.39,.38,.54)+pink*half3(.94,.61,.53)+blue*half3(.24,.36,.48);
                    paper.rgb=paper.rgb*fill+pool*(half3(.08,.022,.017)+paper.rgb*half3(.93,.61,.42));
                }
                return paper;
            }
            ENDHLSL
        }
    }
}
