Shader "PetProto/LivingFire" {
 SubShader {
 // Render after PetInk, with depth testing and writes for the overlapping tongues.
 Tags {"Queue"="Transparent-490" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline"}
 Pass {
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct Out {float4 p:SV_POSITION; float heat:TEXCOORD0;};
 Out vert(float3 p:POSITION,float2 uv:TEXCOORD0){
    Out o;
    float t=_Time.y, h=uv.x, id=uv.y;
    float phase=id*3.71+GetObjectToWorldMatrix()._m03;
    float wave=t*6.8+phase-4*h;
    if(id<6.5){
        p.xz+=h*float2(.17*sin(wave)+.09*sin(4*t),.14*cos(wave*.83));
        p.y*=1+.16*sin(7*t+phase)+.09*sin(11*t+phase*1.6);
        o.heat=1-h+.085*sin(wave);
    } else {
        float age=frac(t*(.59+.15*sin(id))+phase);
        p.y=.38+age*2.35+(p.y-.07)*sin(age*3.14159);
        p.xz=lerp(.44*float2(cos(id*2.4),sin(id*2.4)),p.xz,sin(age*3.14159))*(1-age*.46);
        // Translate the entire ember along one path so its tip stays with its base.
        float drift=t*6.8+phase;
        p.xz+=age*float2(.31+.21*sin(drift),.27*cos(drift));
        o.heat=.9-.68*age;
    }
    o.p=TransformObjectToHClip(p);return o;
 }
 half4 frag(Out i):SV_Target {
    float3 c=lerp(float3(1.1,.054,.004),float3(1.6,.39,.012),smoothstep(.06,.44,i.heat));
    c=lerp(c,float3(2,1.22,.24),smoothstep(.48,.75,i.heat));
    return half4(c,1);
 }
 ENDHLSL
 }
 }
}