Shader "PetProto/Study/PlateauGouache" {
 Properties { _WaterOnly("Water",Float)=0
 _Highland("Highland",Float)=0
 _Landscape("World", Float)=0
 _Style("Treatment", Float)=0 }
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
 #include "Assets/Resources/Cozy/PetVoid.hlsl"
 float _Style, _Landscape, _WaterOnly, _Highland;
 float4 _SingerContact;
 float _FordOutline;
 float4 _FordBalls[3];
 struct V { float4 p:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float4 c:COLOR; half bed:TEXCOORD2; };
 V vert(float4 p:POSITION,float3 n:NORMAL,float4 c:COLOR,float4 tag:TEXCOORD3){
 V o; o.bed=PetRiverPigment(tag);o.w=D2Position(TransformObjectToWorld(p.xyz),tag);o.p=TransformWorldToHClip(o.w);o.n=TransformObjectToWorldNormal(n);o.c=c;return o;}
 float hash2(float2 p){ float3 h=frac(p.xyx*float3(.1031,.1030,.0973)); h+=dot(h,h.yzx+33.33);return frac((h.x+h.y)*h.z);}
 float brush(float2 p){
 float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
 return lerp(lerp(hash2(i),hash2(i+float2(1,0)),f.x),lerp(hash2(i+float2(0,1)),hash2(i+1),f.x),f.y)-.5;}
 half4 frag(V i):SV_Target{
 if(_WaterOnly>.5)i.c=float4(.045,.29,.31,.5);
 float clockD=_Highland>.5 ? _D2Clock : _Time.y;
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
 if(_Style>.5 && i.c.a>.65){
    // World-locked dry pigment, elongated on the faces of the sandstone.
    float rock=(1-abs(n.y))*smoothstep(.05,.22,i.c.r-i.c.g);
    float2 paper=uv+float2(grain*.21,grain*.09);
    float wash=brush(paper*float2(3,8))+.44*brush(paper*float2(14,36));
    float strata=brush(float2(w.x+w.z*.6,w.y*12+grain*2));
    float fleck=floor((wash+.75)*6)/6-.67;
    float3 pigment=base*(1+fleck*.24+rock*strata*.29);
    float exposure=d+wash*.085;
    float band=.46*smoothstep(.04,.12,exposure)+.54*smoothstep(.52,.60,exposure);
    band*=smoothstep(.32,.76,sun.shadowAttenuation);
    float3 shade=pigment*float3(.34,.32,.51)+float3(.014,.009,.023);
    float3 light=pigment*float3(1.37,1.16,.95)+float3(.026,.013,.005);
    c=lerp(shade,light,band);
    float rim=1-smoothstep(.02,.23,abs(dot(n,v)));
    c+=float3(.18,.099,.038)*rim*band;
 }
 if(i.c.a<.25) c=base*1.35;
 else if(i.c.a<.65) {
 float2 f=uv*float2(1.8,18);
 if(i.c.a<.32){
    float streak=brush(float2(w.x*15,w.y*1.8+clockD*4.5));
    c=base*(1.13+streak*.28)+.24*smoothstep(.09,.36,streak);
 }else{
 float r=brush(f+float2(.35,.56)*clockD)+brush(f*.54-float2(.2,.4)*clockD);
 c=lerp(c,base,.56)+float3(.55,.65,.51)*smoothstep(.53,.76,r);
 if(_Highland>.5 && abs(w.y-_D2Walker.y)<.48){
    float dist=length(w.xz-_D2Walker.xz);
    float ring=frac(clockD*1.16-dist*1.35);
    c+=float3(.15,.22,.18)*(1-smoothstep(.03,.14,abs(ring-.5)))*(1-smoothstep(.15,1.24,dist));
 }
 }
 }
 float haze=smoothstep(5,21,w.z+w.x*.22)*.64;
 if(_Landscape>.5){
    haze=smoothstep(12,48,dot(w-GetCameraPositionWS(),-UNITY_MATRIX_V[2].xyz)-_Landscape)*.72;
    float2 cloud=w.xz*.075-float2(.024,.011)*clockD;
    float shadeCloud=smoothstep(.03,.34,brush(cloud)+.32*brush(cloud*2.3));
    c*=lerp(float3(1,1,1),float3(.78,.83,.94),shadeCloud*saturate(sun.color.r)*_Highland);
    c*=lerp(float3(.12,.10,.18),float3(1,1,1),saturate(sun.color.r*1.3));
 }
 // Paint the occlusion onto the ledge itself, independent of shadow-map bias.
 float3 foot=w-_SingerContact.xyz;
 if(_SingerContact.w>0 && dot(foot,foot)<1.0 && abs(foot.y)<.12){
    float2 p=float2(foot.x-foot.z,foot.x+foot.z)*.70710678;
    float2 a=p-float2(.185,.065), b=p+float2(.185,.065);
    float contact=exp2(-94*min(dot(a,a),dot(b,b)));
    float2 lightXZ=-sun.direction.xz/max(.25,sun.direction.y);
    float2 leg=.52*float2(lightXZ.x-lightXZ.y,lightXZ.x+lightXZ.y)*.70710678;
    float invLength=rcp(max(.001,dot(leg,leg)));
    float2 da=a-leg*saturate(dot(a,leg)*invLength);
    float2 db=b-leg*saturate(dot(b,leg)*invLength);
    float legShadow=exp2(-520*min(dot(da,da),dot(db,db)));
    float2 shade=(p-float2(.14,.04))*float2(1.9,3.6);
    float occlusion=saturate(.57*contact+.33*exp2(-dot(shade,shade)*1.6)+.36*legShadow);
    c*=lerp(float3(1,1,1),float3(.29,.20,.35),occlusion);
 }
 c=lerp(c,float3(.86,.54,.38),haze);
 if(_Landscape>.5 && i.bed>0) c=PetVoidDesat(c,i.bed);
 // Project the three clay silhouettes only onto stone between them and the camera.
 if(_FordOutline>.5){
    float3 eye=GetCameraPositionWS();
    float3 ray=normalize(w-eye);
    float edge=10;
    [unroll] for(int j=0;j<3;j++){
        float3 center=_FordBalls[j].xyz-eye;
        float radius=_FordBalls[j].w;
        if(radius>0 && dot(center-(w-eye),ray)>radius)
            edge=min(edge,length(cross(center,ray))-radius);
    }
    float pixel=max(.001,2*length(w-eye)/(_ScreenParams.y*abs(UNITY_MATRIX_P._m11)));
    half3 ink=lerp(half3(.27,.075,.03),half3(1,.82,.42),smoothstep(-pixel,0,edge));
    c=lerp(c,ink,.85*(1-smoothstep(pixel,2*pixel,edge)));
 }
 return half4(c,1);
 }
 ENDHLSL
 }
 Pass {
 Name "ContactAndInk"
 Tags {"LightMode"="PlateauInk"}
 ZTest Always ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex Full
 #pragma fragment Ink
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_ValleyDepth); SAMPLER(sampler_ValleyDepth);
 float _Style;
 struct ScreenVertex {float4 pos:SV_POSITION;};
 ScreenVertex Full(uint id:SV_VertexID){
    ScreenVertex o; o.pos=GetFullScreenTriangleVertexPosition(id);return o;
 }
 float DepthAt(float2 uv){
    return SAMPLE_TEXTURE2D_LOD(_ValleyDepth,sampler_ValleyDepth,saturate(uv),0).r;
 }
 half4 Ink(ScreenVertex i):SV_Target{
    float2 px=1/_ScaledScreenParams.xy, uv=i.pos.xy*px;
    float z=DepthAt(uv);
    float width=2*unity_OrthoParams.y*px.y;
    float edge=0,cavity=0,lip=0,thin=0;
    [unroll] for(int axis=0;axis<2;axis++){
        float2 stepUV=axis==0?float2(px.x,0):float2(0,px.y);
        float a=DepthAt(uv+stepUV)-z,b=DepthAt(uv-stepUV)-z;
        thin=max(thin,smoothstep(3,9,min(a,b)/width));
        // Second differences reject planar slopes, including the river surface.
        edge=max(edge,smoothstep(2.4,7,abs(a+b)/width)*step(.0,max(a,b)));
        float2 offset=stepUV*clamp(.075/width,2,8);
        float u=DepthAt(uv+offset)-z,v=DepthAt(uv-offset)-z;
        cavity+=saturate(-(u+v)*5)*(1-smoothstep(.45,1.6,max(abs(u),abs(v))));
        lip+=saturate((u+v)*7)*(1-smoothstep(.25,.9,max(abs(u),abs(v))));
    }
    if(_Style>2.5 && edge>.01){
        // Use the visible surface only. Neighbouring scenery cannot tint the stroke.
        float3 albedo=SAMPLE_TEXTURE2D_LOD(_ValleyDepth,sampler_ValleyDepth,uv,0).gba;
        float peak=max(max(albedo.r,albedo.g),albedo.b);
        float3 hue=albedo/max(peak,.001);
        // Cool yellow-green foliage slightly as it darkens.
        float leaf=smoothstep(.0,.16,hue.g-hue.r)*smoothstep(.2,.6,hue.g-hue.b);
        hue.r*=1-.42*leaf;
        float3 inkColor=float3(.005,.004,.008)+pow(saturate(hue),1.25)*(.024+.077*saturate(peak));
        return half4(inkColor,edge*lerp(.81,.36,thin));
    }
    if(_Style>1.5 && edge>.01)return half4(.066,.021,.028,edge*.78);
    if(cavity>lip)return half4(.045,.023,.075,saturate(cavity*.20));
    return half4(1,.65,.29,saturate(lip*.085));
 }
 ENDHLSL
 }
 Pass {
 Name "StudyDepth"
 Tags {"LightMode"="StudyDepth"}
 ZWrite On Cull Off
 HLSLPROGRAM
 #pragma vertex DepthVertex
 #pragma fragment DepthFragment
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct D {float4 pos:SV_POSITION;float eye:TEXCOORD0;float3 tint:TEXCOORD1;};
 D DepthVertex(float3 p:POSITION,float4 tint:COLOR){
   D o;o.tint=tint.rgb;o.pos=TransformObjectToHClip(p);o.eye=-TransformWorldToView(TransformObjectToWorld(p)).z;return o;
 }
 float4 DepthFragment(D i):SV_Target{return float4(i.eye,i.tint);}
 ENDHLSL
 }
 Pass {
 Name "ShadowCaster"
 Tags {"LightMode"="ShadowCaster"}
 ZWrite On ColorMask 0 Cull Off
 HLSLPROGRAM
 #pragma vertex Shadow
 #pragma fragment Empty
 #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #include "Assets/Resources/Cozy/PetVoid.hlsl"
 float3 _LightDirection, _LightPosition;
 float4 Shadow(float3 p:POSITION,float3 n:NORMAL,float4 tag:TEXCOORD3):SV_POSITION{
    float3 ws=D2Position(TransformObjectToWorld(p),tag);
    float3 dir=_LightDirection;
    #if _CASTING_PUNCTUAL_LIGHT_SHADOW
    dir=normalize(_LightPosition-ws);
    #endif
    float4 pos=TransformWorldToHClip(ApplyShadowBias(ws,TransformObjectToWorldNormal(n),dir));
    #if UNITY_REVERSED_Z
    pos.z=min(pos.z,pos.w*UNITY_NEAR_CLIP_VALUE);
    #else
    pos.z=max(pos.z,pos.w*UNITY_NEAR_CLIP_VALUE);
    #endif
    return pos;
 }
 half4 Empty():SV_Target{return 0;}
 ENDHLSL
 }
 Pass {
 Name "DepthOnly"
 Tags {"LightMode"="DepthOnly"}
 ZWrite On ColorMask R Cull Off
 HLSLPROGRAM
 #pragma vertex Depth
 #pragma fragment Empty
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Assets/Resources/Cozy/PetVoid.hlsl"
 float4 Depth(float3 p:POSITION,float4 tag:TEXCOORD3):SV_POSITION{
    return TransformWorldToHClip(D2Position(TransformObjectToWorld(p),tag));
 }
 half4 Empty():SV_Target{return 0;}
 ENDHLSL
 }
 }
}

