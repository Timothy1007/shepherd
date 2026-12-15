Shader "PetProto/SewingStudio" {
Properties { _Mode("View",Float)=0 }
SubShader {
Tags {"RenderPipeline"="UniversalPipeline"}
Pass {
Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
float _Mode;
struct V {float4 pos:SV_POSITION;float3 n:TEXCOORD0;float3 bary:TEXCOORD1;float4 c:COLOR;float3 p:TEXCOORD2;};
V vert(float3 p:POSITION,float3 n:NORMAL,float3 bary:TEXCOORD0,float4 c:COLOR){
 V o;o.pos=TransformObjectToHClip(p);o.n=TransformObjectToWorldNormal(n);o.bary=bary;o.c=c;o.p=p;return o;
}
half4 frag(V i):SV_Target{
 float3 n=normalize(i.n),v=float3(0,0,-1);
 float3 l=normalize(float3(-.38,.82,-.48));
 float d=saturate(dot(n,l));
 float3 base=_Mode>.5?float3(.71,.67,.59):i.c.rgb;
 float metal=_Mode>.5?.05:i.c.a;
 float3 c=base*(float3(.29,.32,.39)+float3(.94,.84,.68)*d);
 c+=float3(1,.86,.64)*(.07+metal)*pow(saturate(dot(n,normalize(l+v))),28);
 c+=float3(.62,.77,1)*(.035+.27*metal)*pow(1-saturate(abs(n.z)),3)*(.45+.55*n.y);
 c+=float3(.35,.24,.14)*metal*smoothstep(.81,.97,dot(n,normalize(float3(.85,.3,-.36))));
 c*=.76+.24*smoothstep(.04,.17,i.p.y);
 if(_Mode>1.5){
 float3 a=smoothstep(0,fwidth(i.bary)*.92,i.bary);
 c=lerp(float3(.018,.033,.055),c,min(a.x,min(a.y,a.z)));
 }
 return half4(c,1);
}
ENDHLSL
}
}
}
