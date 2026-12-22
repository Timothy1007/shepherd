// 溫馨卡通 shader：顏色來自頂點色（Blender 畫好的），兩階明暗＋偏冷的影子＋柔和輪廓光。
// 頂點色的 alpha = 0 表示「自己發光、不受光」（眼睛、高光、提燈的燈罩）。
Shader "PetProto/CozyToon"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _Workshop ("Workshop finish", Float) = 0
        [HideInInspector] _Color ("Color (舊程式讀寫用，不影響畫面)", Color) = (1,1,1,1)
        _ShadowColor ("Shadow Color", Color) = (0.62, 0.6, 0.78, 1)
        _ShadeEdge ("Shade Edge", Range(-1,1)) = 0.05
        _ShadeSoft ("Shade Softness", Range(0.001,0.5)) = 0.08
        _RimColor ("Rim Color", Color) = (1, 0.96, 0.88, 1)
        _RimStrength ("Rim Strength", Range(0,1)) = 0.22
        _EmitBoost ("Emissive Boost", Float) = 1.0
        _Flash ("Flash", Range(0,1)) = 0
        _FlashColor ("Flash Color", Color) = (1,1,1,1)
        _Wind ("Wind (樹＝0.02，0＝不動)", Float) = 0
        _ShelfAsh ("Bleached sandstone", Range(0,1)) = 0
        _VoidImmune ("Void Immune (角色＝1，不會失色)", Float) = 0
        _SeeThrough ("See Through (樹、小屋＝1：擋住角色時那一圈變淡)", Float) = 0
        _SelfLight ("Self Light (陶土球＝1：自己的光、餘燼不照在身上)", Float) = 0
        _Realm ("Realm (1＝只存在現實：異域裡要燈照到才看得到；2＝只存在異域：燈一照就消失)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            half _Workshop;
            half4 _Color;
            half4 _ShadowColor;
            half _ShadeEdge;
            half _ShadeSoft;
            half4 _RimColor;
            half _RimStrength;
            half _EmitBoost;
            half _Flash;
            half4 _FlashColor;
            half _Wind;
            half _VoidImmune;
            half _ShelfAsh;
            half _SeeThrough;
            half _Realm;
            half _SelfLight;
        CBUFFER_END
        float4 _PetNoSelf[6];   // 不照陶土球的燈的位置（w＝1 有效）
        #include "PetVoid.hlsl"

        float3 PetObjectWind(float3 ws)
        {
            if (_Wind <= 0) return ws;
            float originY = GetObjectToWorldMatrix()._m13;
            return ws + PetWind(ws, max(0, ws.y - originY), _Wind);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ SINGER_WEAVE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes {
                float4 terrainTag : TEXCOORD3;
                float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR;
                #if defined(SINGER_WEAVE)
                    float2 loom : TEXCOORD1;
                #endif
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half4 color : COLOR;
                half fog : TEXCOORD2;
                half bed : TEXCOORD4;
                #if defined(SINGER_WEAVE)
                    float2 loom : TEXCOORD3;
                #endif
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 ws = PetObjectWind(TransformObjectToWorld(v.positionOS.xyz));
                o.positionCS = TransformWorldToHClip(ws);
                o.positionWS = ws;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = half4(SRGBToLinear(v.color.rgb), v.color.a);
                o.fog = ComputeFogFactor(o.positionCS.z);
                o.bed = PetRiverPigment(v.terrainTag);
                #if defined(SINGER_WEAVE)
                    o.loom = v.loom;
                #endif
                return o;
            }

            float ClayWash(float2 p)
            {
                float2 b = floor(p), f = frac(p);
                f = f*f*(3-2*f);
                float4 h = frac(float4(0, .11369, .13787, .25156) + dot(b,float2(.11369,.13787)));
                h = frac(h * (h + 19.19) * (h + 2.17));
                return lerp(lerp(h.x,h.y,f.x),lerp(h.z,h.w,f.x),f.y);
            }

            // 工坊局部反射光。沿用原本的火光、陰影、失色和黑暗範圍。
            half3 WorkshopPaint(float3 p, float3 n, half3 baseColor, half3 litColor)
            {
                float2 uv = abs(n.y) > .65 ? p.xz : float2(abs(n.x)>.65 ? p.z : p.x,p.y);
                float cloud = ClayWash(uv*2.5);
                float strokes = ClayWash(uv*float2(9,42)+cloud*1.9);
                float grain = (cloud-.5)*.27 + (strokes-.5)*.14;
                if (_Workshop > 2.5)
                {
                    float2 tile = uv * float2(1.23,2.55) + (strokes-.5)*.018 + cloud*.036;
                    tile.x += floor(tile.y)*.49;
                    float2 gap = abs(frac(tile)-.5);
                    float seam = smoothstep(.468,.499,max(gap.x,gap.y));
                    float wash = ClayWash(floor(tile)*4);
                    grain += wash*.29 - .145 - seam*.32;
                    baseColor *= half3(1.35,.95,.75);
                }
                float2 shaft = p.xz + float2(.16,.44)*(2.9-p.y);
                float2 a = shaft - float2(2.88,-.03), b = shaft - float2(-.55,3.9);
                float moon = exp2(-min(dot(a,a),dot(b,b))*1.24);
                float3 d = p - float3(1.4,.42,1.87);
                float ember = exp2(-dot(d,d)*.84) * (.96+.04*sin(_Time.y*3));
                half3 bounce = half3(.12,.15,.33) * (.66+.34*saturate(.5+n.y));
                if (_Workshop > 2.5) bounce *= half3(.87,.86,.79);
                bounce += half3(.5,.64,.92)*moon + half3(.82,.29,.065)*ember;
                return (litColor + baseColor*bounce)*(1+grain);
            }

            half4 frag(Varyings i) : SV_Target
            {
                PetSeeThroughClip(i.positionWS, i.positionCS, _SeeThrough);
                PetRealmClip(i.positionWS, i.positionCS, _Realm);
                half ash = max(_ShelfAsh,i.bed);
                half vm = max(ash,PetVoidMask(i.positionWS))*(1-_VoidImmune);
                half3 albedo = PetVoidDesat(i.color.rgb * _Tint.rgb, vm);
                #if defined(SINGER_WEAVE)
                    // Fade thread-scale detail before it aliases at gameplay distance.
                    float t = i.loom.x;
                    float u = frac(i.loom.y * .1 + .00001) * 10;
                    float2 threadUV = float2(t * 96, u * 19);
                    float2 fade = saturate(1.0 - 2.0 * fwidth(threadUV));
                    float2 grain = sin(threadUV * 6.283185 + sin(threadUV.yx * .17));
                    float motif = t * 10;
                    float aa = clamp(fwidth(motif) + fwidth(u), .025, .36);
                    float diamond = abs(frac(motif) - .5) + abs(u - .5);
                    float stripe = 1 - smoothstep(.068, .068 + aa, abs(diamond - .35));
                    float stitch = abs(abs(u - .5) - .413);
                    // Feather UVs follow each swept barb, including splits along the vane.
                    float along = -6 - t;
                    float across = abs(i.loom.y);
                    float barb = along * 33 + .28 * sin(along * 41) + .6 * across * across + .4 * sin(13 * along + i.loom.y * 3);
                    float visibility = saturate(1 - 1.8 * fwidth(barb));
                    float shaftWidth = clamp(fwidth(i.loom.y), .015, .5);
                    if (t <= -5.99 && t > -8)
                    {
                        float shaft = 1 - smoothstep(.018, .018 + shaftWidth, across);
                        float brush = sin(barb * 6.283) * visibility;
                        albedo *= 1 + .11 * brush + .066 * sin(barb * 1.73) + .13 * i.loom.y;
                        albedo = lerp(albedo, half3(1,.82,.54), shaft * .36 * (1 - along) * saturate(.14 / shaftWidth));
                    }
                    else if (t > 0)
                    {
                        albedo *= 1 + dot(grain * fade, float2(.085,.13)) +
                            .052 * sin(u*42 + 2*sin(t*16)) + .04*cos(t*59 + u*26);
                        if (u <= 1 && t > .13)
                        {
                            half3 yarn = frac(motif*.5) < .5 ? half3(.43,.068,.019) : half3(.036,.19,.17);
                            half3 band = lerp(half3(.82,.355,.064), yarn, stripe);
                            band += half3(.17,.13,.05) * (1-smoothstep(.014,.014+aa*.45,stitch))
                                    * (.66+.34*cos(motif*31.416));
                            albedo = lerp(albedo,PetVoidDesat(band,vm),.82*saturate(1-aa*2.2));
                        }
                    }
                #endif
                float3 n = normalize(i.normalWS);
                #if defined(SINGER_WEAVE)
                    // Soft wrap on the down, with the underside still in shade.
                    if (t < -8) n = normalize(n * .43 + float3(0, .68 + .28 * i.loom.y, 0));
                #endif
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));

                float4 sc = TransformWorldToShadowCoord(i.positionWS);
                Light L = GetMainLight(sc);
                half ndl = dot(n, L.direction);
                half lit = smoothstep(_ShadeEdge - _ShadeSoft, _ShadeEdge + _ShadeSoft, ndl);
                half sh = smoothstep(0.35, 0.65, L.shadowAttenuation);
                lit *= sh;

                #if defined(_SCREEN_SPACE_OCCLUSION)
                    float2 suv = GetNormalizedScreenSpaceUV(i.positionCS);
                    AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(suv);
                    half occ = ao.indirectAmbientOcclusion;
                #else
                    half occ = 1;
                #endif

                half3 ambient = SampleSH(n) * occ;
                half3 shadowTint = lerp(_ShadowColor.rgb, half3(1,1,1), lit);
                half3 col = albedo * (L.color * shadowTint * lerp(0.5, 0.82, lit) + ambient * 0.32);

                // 點光源（火、球的光）。用 Forward+：不會因為「每個物件最多 4 盞燈」而一閃一閃（使用者 2026-12-13）
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = i.positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                    uint count = GetAdditionalLightsCount();
                    #if USE_FORWARD_PLUS
                    for (uint di = 0; di < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); di++)
                    {
                        Light a = GetAdditionalLight(di, i.positionWS, half4(1, 1, 1, 1));
                        col += albedo * a.color * a.distanceAttenuation * a.shadowAttenuation * saturate(dot(n, a.direction) * 0.5 + 0.5);
                    }
                    #endif
                    LIGHT_LOOP_BEGIN(count)
                        // 陶土球自己發光：球自己的光、餘燼的光不照在球身上（Forward+ 不吃 Light.cullingMask，改用位置比對）
                        #if USE_FORWARD_PLUS
                            uint gi = lightIndex;
                        #else
                            uint gi = GetPerObjectLightIndex(lightIndex);
                        #endif
                        #if USE_STRUCTURED_BUFFER_FOR_LIGHT_DATA
                            float3 lpos = _AdditionalLightsBuffer[gi].position.xyz;
                        #else
                            float3 lpos = _AdditionalLightsPosition[gi].xyz;
                        #endif
                        bool skip = false;
                        if (_SelfLight > 0.5)
                            for (int k = 0; k < 6; k++)
                                if (_PetNoSelf[k].w > 0.5 && distance(lpos, _PetNoSelf[k].xyz) < 0.03) skip = true;
                        if (!skip)
                        {
                            Light a = GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1));
                            half d = saturate(dot(n, a.direction) * 0.5 + 0.5);
                            col += albedo * a.color * a.distanceAttenuation * a.shadowAttenuation * d;
                        }
                    LIGHT_LOOP_END
                #endif

                half rim = pow(1 - saturate(dot(n, v)), 3) * _RimStrength * (0.4 + 0.6 * lit) * (1 - vm * 0.7);
                col += _RimColor.rgb * rim;
                // 異域邊界：一圈淡淡的冷光。
                // 只畫在異域本身的邊界，不畫在光圈的邊緣（使用者 2026-12-12：暗的異域裡光圈外會多一圈白光）
                half vr = PetVoidCircle(i.positionWS) * (1 - _VoidImmune);   // 只有圓形的異域有冷光邊（沿著河的帶子沒有，不然整條溝的岩壁都在發光）
                half edge = vr * (1 - vr) * 4;
                col += half3(0.55, 0.6, 0.85) * edge * 0.12;

                UNITY_BRANCH if (_Workshop > 0 && i.positionWS.x < 6)
                    col = WorkshopPaint(i.positionWS,n,albedo,col);
                // alpha 0 = 自己發光
                half emit = 1 - i.color.a;
                col = lerp(col, albedo * _EmitBoost, emit);
                col = lerp(col, _FlashColor.rgb, _Flash);
                col = MixFog(col, i.fog);
                col = PetDarken(col, i.positionWS);
                return half4(col, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 _LightDirection;
            float3 _LightPosition;
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            float4 vert(A v) : SV_POSITION
            {
                float3 ws = PetObjectWind(TransformObjectToWorld(v.positionOS.xyz));
                float3 nws = TransformObjectToWorldNormal(v.normalOS);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 ld = normalize(_LightPosition - ws);
                #else
                    float3 ld = _LightDirection;
                #endif
                float4 cs = TransformWorldToHClip(ApplyShadowBias(ws, nws, ld));
                #if UNITY_REVERSED_Z
                    cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return cs;
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct A { float4 positionOS : POSITION; };
            float4 vert(A v) : SV_POSITION { return TransformObjectToHClip(v.positionOS.xyz); }
            half frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct V { float4 positionCS : SV_POSITION; float3 n : TEXCOORD0; };
            V vert(A v) { V o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.n = TransformObjectToWorldNormal(v.normalOS); return o; }
            half4 frag(V i) : SV_Target { return half4(NormalizeNormalPerPixel(i.n), 0); }
            ENDHLSL
        }
    }
}
