Shader "PetProto/Study/PlateauGouache" {
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
 Pass {
 Tags {"LightMode"="UniversalForward"}
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 struct V { float4 p:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float4 c:COLOR; };
 V vert(float4 p:POSITION,float3 n:NORMAL,float4 c:COLOR){
 V o; o.w=TransformObjectToWorld(p.xyz);o.p=TransformWorldToHClip(o.w);o.n=TransformObjectToWorldNormal(n);o.c=c;return o;}
 float hash2(float2 p){ float3 h=frac(p.xyx*float3(.1031,.1030,.0973)); h+=dot(h,h.yzx+33.33);return frac((h.x+h.y)*h.z);}
 float brush(float2 p){
 float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
 return lerp(lerp(hash2(i),hash2(i+float2(1,0)),f.x),lerp(hash2(i+float2(0,1)),hash2(i+1),f.x),f.y)-.5;}
 half4 frag(V i):SV_Target{
 float3 n=normalize(i.n),w=i.w;
 float2 uv=float2(w.x+w.z*.45,w.z*.86-w.x*.28+w.y*1.7);
 float grain=brush(uv*float2(2,5))*.13+brush(uv*float2(9,28))*.07+brush(uv*.71)*.14;
 Light sun=GetMainLight(TransformWorldToShadowCoord(w));
 float d=dot(n,sun.direction);
 float k=(.32*smoothstep(-.12,.16,d+grain*.24)+.68*saturate(d))*sun.shadowAttenuation;
 float3 base=i.c.rgb*(1+grain);
 float3 c=base*(float3(.43,.39,.55)+float3(1.06,.87,.57)*k)+float3(.023,.012,.033)*(1-k);
 float3 v=normalize(GetCameraPositionWS()-w);
 c+=float3(.13,.065,.018)*pow(1-saturate(abs(dot(n,v))),4)*k;
 if(i.c.a<.25) c=base*1.35;
 else if(i.c.a<.65) {
 float2 f=uv*float2(1.8,18);
 float r=brush(f+float2(.35,.56)*_Time.y)+brush(f*.54-float2(.2,.4)*_Time.y);
 c=lerp(c,base,.56)+float3(.55,.65,.51)*smoothstep(.53,.76,r);
 }
 float haze=smoothstep(5,21,w.z+w.x*.22)*.64;
 return half4(lerp(c,float3(.86,.54,.38),haze),1);
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
