Shader "PetProto/Study/Horizon" {
 SubShader {
 Tags {"Queue"="Background" "RenderType"="Background" "RenderPipeline"="UniversalPipeline"}
 Pass {
 Cull Off ZWrite Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct Sky { float4 p:SV_POSITION;float3 ray:TEXCOORD0; };
 Sky vert(float3 pos:POSITION){
     Sky o; o.p=TransformObjectToHClip(pos);o.ray=pos;return o;
 }
 float hash(float x){return frac(sin(x*13.83)*7879.73);}
 float ridge(float a){
    float u=frac(a);
    return lerp(hash(floor(a)),hash(floor(a)+1),smoothstep(.18,.82,u));
 }
 half4 frag(Sky i):SV_Target{
    float3 d=normalize(i.ray);
    float a=atan2(d.z,d.x), h=d.y;
    float glow=length(d-normalize(float3(.75,.106,-.64)));
    float3 c=lerp(float3(1,.68,.37),float3(.17,.56,.72),smoothstep(-.02,.225,h));
    c+=float3(.39,.19,.035)*exp(-glow*6);
    float fog=ridge(a*13)*.019+ridge(a*36)*.006;
    float cloud=abs(h-.111-fog)+.049*ridge(a*4+8)+.003*ridge(a*93);
    c=lerp(c,float3(1,.89,.65),.78*(1-smoothstep(.022,.027,cloud)));
    c+=float3(1,.92,.55)*(1-smoothstep(.029,.031,glow));
    for(int k=0;k<3;k++){
        float u=a*6+32*k;
        float y=-.009-.069*k+ridge(u)*.085+ridge(u*3)*.019+ridge(u*20)*.005;
        float3 rock=lerp(float3(.63,.39,.33),float3(.42,.22,.23),k*.5);
        rock+=float3(.22,.18,.14)*smoothstep(0,.13,y-h);
        c=lerp(c,rock,1-smoothstep(y-.001,y+.001,h));
    }
    return half4(c,1);
 }
 ENDHLSL
 }
 }
}