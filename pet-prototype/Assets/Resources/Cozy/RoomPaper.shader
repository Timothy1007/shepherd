// Indoor scenery lit by the two characters: dark but clear, no blur and no haze. See docs/design/TOY_SIDE_INDOOR_AIR.md.
// Nothing here depends on one room; each material only says which layer it paints.
Shader "PetProto/RoomPaper"
{
    Properties
    {
        [PerRendererData] _MainTex("Art",2D)="white"{}
        _Level("Light without anyone near",Float)=.2
        _Reach("How much the characters add",Float)=.8
        _Spread("Falloff of their light",Float)=.085
        _Dusty("How far the colours fade back",Float)=0
        _Sky("What a high window adds",Float)=0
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
            float _Level, _Reach, _Spread, _Dusty, _Sky;
            // Position and strength of each character's glow, and the heights a window's light starts and ends at.
            float4 _RoomHero, _RoomFriend, _RoomSky;
            struct Input { float3 vertex:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 world:TEXCOORD1; half4 color:COLOR; };
            Varyings Vert(Input v)
            {
                Varyings o;
                o.pos=TransformObjectToHClip(v.vertex);
                o.world=TransformObjectToWorld(v.vertex).xy;
                o.uv=v.uv;
                o.color=v.color;
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                half4 paper=tex2D(_MainTex,i.uv)*i.color;
                float2 h=i.world-_RoomHero.xy, f=i.world-_RoomFriend.xy;
                half warm=exp2(-dot(h,h)*_Spread)*_RoomHero.w;
                half cool=exp2(-dot(f,f)*_Spread*1.5)*_RoomFriend.w;
                half sky=smoothstep(_RoomSky.x,_RoomSky.y,i.world.y);
                half3 rgb=lerp(paper.rgb,dot(paper.rgb,half3(.3,.5,.2)).xxx,_Dusty);
                half3 light=_Level*half3(.86,.92,1.08)+_Sky*sky*half3(.86,.95,1.1)
                    +_Reach*(warm*half3(1.12,.78,.74)+cool*half3(.4,.74,1.02));
                return half4(rgb*light,paper.a);
            }
            ENDHLSL
        }
    }
}