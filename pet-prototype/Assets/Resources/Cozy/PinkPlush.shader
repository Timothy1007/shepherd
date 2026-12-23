Shader "PetProto/PinkPlush"
{
    Properties { _Flash ("Flash", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            struct Input { float4 pos:POSITION; float3 norm:NORMAL; half4 color:COLOR; float2 plane:TEXCOORD0; float2 depth:TEXCOORD1; };
            struct Data { float4 pos:SV_POSITION; float3 normal:TEXCOORD0; float3 view:TEXCOORD1; half3 color:COLOR; float3 cloth:TEXCOORD2; };
            float _Flash;
            Data Vert(Input v)
            {
                Data o;
                o.cloth = float3(v.plane,v.depth.x);
                o.pos = TransformObjectToHClip(v.pos.xyz);
                o.normal = TransformObjectToWorldNormal(v.norm);
                o.view = GetWorldSpaceViewDir(TransformObjectToWorld(v.pos.xyz));
                o.color = SRGBToLinear(v.color.rgb);
                return o;
            }
            half4 Frag(Data i):SV_Target
            {
                float3 n = normalize(i.normal);
                half light = dot(n, normalize(float3(-.4,.85,-.35)));
                half rim = 1 - saturate(dot(n,normalize(i.view)));
                half3 tone = lerp(half3(.53,.39,.66),half3(1,.94,.98),smoothstep(-.23,.12,light));
                float2 uv = i.cloth.xy;
                float pixel = clamp(length(fwidth(uv)),.001,.013);
                half3 dye = i.color;
                // 背上的星形布貼與縫線，依像素大小柔化邊緣。
                if (i.cloth.z > .07)
                {
                    float2 p = uv - float2(-.018,.595);
                    float a = atan2(p.y,p.x+.000001);
                    float edge = length(p) - .112 - .031*cos(5*(a-1.5708));
                    float seam = abs(uv.x-.008*sin(11*uv.y));
                    float stitch = abs(frac(uv.y*25)-.5);
                    if (uv.y < .52 && uv.y > .08)
                    {
                        dye *= 1-.32*(1-smoothstep(0,.014,seam));
                        dye = lerp(dye,half3(1,.69,.48),(1-smoothstep(.006,.006+pixel,seam))*step(stitch,.32));
                    }
                    dye = lerp(dye,half3(.51,.135,.19),1-smoothstep(0,pixel,edge-.007));
                    dye = lerp(dye,half3(1,.64,.20),1-smoothstep(0,pixel,edge));
                    dye = lerp(dye,half3(1,.92,.62),step(0,sin(a*24))*(1-smoothstep(.003,.003+pixel,abs(edge+.014))));
                }
                float2 cloth = float2(uv.x+.43*i.cloth.z,uv.y);
                float fibers = sin(417*cloth.x+sin(281*cloth.y))*sin(358*cloth.y);
                dye *= 1 + .055*fibers*(1-smoothstep(.003,.009,pixel));
                half3 color = dye * tone * (.76+.24*saturate(light+.2));
                color *= .7+.3*smoothstep(.01,.2,uv.y);
                color *= 1-.22*smoothstep(.32,.78,rim);
                color += smoothstep(.46,.88,rim) * half3(.16,.08,.1) * saturate(light + .42);
                color *= 1 - .48 * smoothstep(.80,1,rim);
                return half4(lerp(color,1,saturate(_Flash)),1);
            }
            ENDHLSL
        }
        UsePass "PetProto/CozyToon/ShadowCaster"
        UsePass "PetProto/CozyToon/DepthOnly"
        UsePass "PetProto/CozyToon/DepthNormals"
    }
}
