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
            struct Data { float4 pos:SV_POSITION; float3 normal:TEXCOORD0; float3 view:TEXCOORD1; half3 color:COLOR; float3 cloth:TEXCOORD2; float eye:TEXCOORD3; };
            float _Flash, _Step, _Blink, _Ghost, _FloorY, _Contact;
            float4 _Trail;
            Data Vert(Input v)
            {
                Data o;
                o.cloth = float3(v.plane,v.depth.x);
                float3 world = TransformObjectToWorld(v.pos.xyz);
                float hem = 1 - smoothstep(.015,.21,v.plane.y);
                world.y += hem * (.032 * saturate(-_Step * v.plane.x * 4) - .006 * abs(_Step));
                // UV1.y = 2 為布袖。只約束末端，肩頭跟著身體上下移動。
                if (v.depth.y > 1.5)
                {
                    float weight = 1-smoothstep(.025,.45,v.plane.y);
                    world.xz += weight * _Trail.xz;
                    float ground = _FloorY + .78 * v.plane.y;
                    world.y = lerp(world.y, ground, weight * _Contact);
                    world.y = max(world.y, _FloorY + .002);
                }
                o.eye = v.depth.y;
                o.pos = TransformWorldToHClip(world);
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
                half3 tone = lerp(half3(.48,.35,.6),half3(1,.94,.98),smoothstep(-.23,.12,light));
                float2 uv = i.cloth.xy;
                float pixel = clamp(length(fwidth(uv)),.001,.013);
                half3 dye = i.color;
                if (i.eye > .5 && i.eye < 1.5)
                {
                    float2 pEye = uv - (uv.x > 0 ? float2(.043,.656) : float2(-.068,.664));
                    float lid = max(.004, .064 - .06 * _Blink);
                    clip(lid - abs(pEye.y - .12 * pEye.x));
                    float glint = 1 - smoothstep(.006, .010, length(pEye - float2(-.006, .016)));
                    dye = lerp(dye, half3(1,.92,.75), glint*(1-_Blink));
                }
                // 背上的星形布貼與縫線，依像素大小柔化邊緣。
                if (i.cloth.z > .07 && i.eye < .5)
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
                // 面具周圍的布邊略暗，袖根和身體交疊處保留色差。
                if (i.cloth.z < -.13 && dye.g < .5 && dye.r > .4)
                {
                    float2 face = uv - float2(-.018,.65);
                    float border = length(face*float2(1, .985));
                    float shadow = 1-smoothstep(.188,.249,border);
                    dye *= lerp(1,half3(.69,.53,.77),shadow);
                }
                float2 cloth = float2(uv.x+.43*i.cloth.z,uv.y);
                // 細短纖維沿著布面變化，遠看逐漸消退。
                float2 grid = floor(cloth * 420);
                float noise = frac(52.982 * frac(dot(grid,float2(.06711,.005837))));
                float grain = (noise-.5)*(1-smoothstep(.002,.007,pixel));
                float fibers = sin(417*cloth.x+sin(281*cloth.y))*sin(358*cloth.y);
                dye *= 1 + grain*.24 + .038*fibers*(1-smoothstep(.003,.009,pixel));
                half fabric = saturate((i.color.r-i.color.g)*2.3);
                float seam = abs(uv.y-.062-.006*cos(uv.x*45));
                float cuff = smoothstep(.245,.29,abs(uv.x))*(1-smoothstep(.076,.088,uv.y));
                if (_Ghost > .5)
                {
                    cuff = step(1.5,i.eye) * (1-smoothstep(.077,.085,uv.y));
                    seam = i.eye > 1.5 ? abs(uv.y-.063-.007*cos((uv.x+i.cloth.z)*29)) : 1;
                    dye *= lerp(1,half3(.88,.77,.88),step(1.5,i.eye)*smoothstep(.22,.46,uv.y));
                }
                dye = lerp(dye,half3(.63,.114,.246),fabric*cuff*.44);
                float thread = (1-smoothstep(.0016,.0016+pixel,seam))*smoothstep(.23,.275,abs(uv.x));
                dye = lerp(dye,half3(1,.76,.53),thread * step(.32,frac((uv.x + .35*i.cloth.z*_Ghost)*32)));
                half3 color = dye * tone * (.63+.37*saturate(light+.12));
                color *= .48+.52*smoothstep(.01,.19,uv.y);
                color *= 1-.22*smoothstep(.32,.78,rim);
                color += smoothstep(.46,.88,rim) * half3(.16,.08,.1) * saturate(light + .42);
                color *= 1 - .48 * smoothstep(.80,1,rim);
                color += fabric * (.24 + .12 * grain) * pow(rim,3) * half3(1,.62,.54);
                if (_Ghost > .5)
                {
                    float edgeNap = smoothstep(.39,.94,rim + grain*.29);
                    color += fabric*edgeNap*half3(.19,.108,.09);
                    color *= 1-.13*(1-smoothstep(.25,.48,uv.y))*fabric;
                }
                return half4(lerp(color,1,saturate(_Flash)),1);
            }
            ENDHLSL
        }
        UsePass "PetProto/CozyToon/ShadowCaster"
        UsePass "PetProto/CozyToon/DepthOnly"
        UsePass "PetProto/CozyToon/DepthNormals"
    }
}
