// 異域（失色區）＋風＋提燈的光：所有溫馨 shader 共用。
// _PetVoid：xyz＝異域中心（世界座標），w＝半徑；半徑 0＝沒有異域（大地圖、測試都不受影響）。
// _PetLight：xyz＝提燈（角色）位置，w＝光圈半徑；光圈裡照出「現實」：顏色回來、風回來（使用者 2026-12-10）。
// _PetFix[4]：已經放回原位的地方（xyz＝位置，w＝半徑），永久恢復顏色。
// 異域裡：顏色被抽掉、風停了（草和樹不動），像時間停住。
#ifndef PET_VOID_INCLUDED
#define PET_VOID_INCLUDED

float4 _PetVoid;
float4 _PetLight;
float4 _PetFix[4];

// 沿著一條線的異域（使用者 2026-12-12：赤土高原的乾河道＝一條沒有顏色的河）。
// _PetVoidSeg[k]：一段線（xy＝起點 xz、zw＝終點 xz）；_PetVoidSegR＝帶子的半寬（0＝關掉）。
float4 _PetVoidSeg[6];
float _PetVoidSegR;

float PetVoidBand(float3 ws)
{
    float r = _PetVoidSegR;
    if (r < 0.01) return 0;
    float d = 1e5;
    [unroll] for (int k = 0; k < 6; k++)
    {
        float2 a = _PetVoidSeg[k].xy, ab = _PetVoidSeg[k].zw - a;
        float L2 = dot(ab, ab);
        if (L2 < 1e-4) continue;
        float t = saturate(dot(ws.xz - a, ab) / L2);
        d = min(d, distance(ws.xz, a + ab * t));
    }
    float n = sin(ws.x * 1.3 + ws.z * 0.4) * sin(ws.z * 1.1 - ws.x * 0.3) * 0.25 + sin(ws.x * 0.37 + ws.z * 0.53) * 0.3;
    return saturate((r + n * min(r, 1.0) - d) / 1.2);
}

// 在異域範圍裡多少（不管燈）。
// 圓形的異域（不含帶子）。
float PetVoidCircle(float3 ws)
{
    float r = _PetVoid.w;
    if (r < 0.01) return 0;
    float d = distance(ws.xz, _PetVoid.xz);
    // 邊緣不是正圓：兩層波紋讓邊界彎彎曲曲。
    float n = sin(ws.x * 1.3 + ws.z * 0.4) * sin(ws.z * 1.1 - ws.x * 0.3) * 0.45
            + sin(ws.x * 0.37 + ws.z * 0.53) * 0.7;
    n *= min(r, 1.0);
    return saturate((r + n - d) / 1.6);
}

float PetVoidRaw(float3 ws) { return max(PetVoidCircle(ws), PetVoidBand(ws)); }

// _PetLights[3]：拆開時每一疊各自的光（使用者 2026-12-12：乾河道異域，三顆球各自是一盞燈）。w＝0 表示沒有。
float4 _PetLights[3];

float PetLightOne(float3 ws, float4 L)
{
    float r = L.w;
    if (r < 0.01) return 0;
    float d = distance(ws.xz, L.xz);
    float a = atan2(ws.z - L.z, ws.x - L.x);
    r += sin(a * 5 + _Time.y * 2.1) * 0.12 + sin(a * 3 - _Time.y * 1.3) * 0.1;
    return saturate((r - d) / 1.1);
}

// 被提燈照到多少（0..1），邊緣柔和、微微晃動像燭光。
float PetLightAmt(float3 ws)
{
    float a = PetLightOne(ws, _PetLight);
    [unroll] for (int k = 0; k < 3; k++) a = max(a, PetLightOne(ws, _PetLights[k]));
    return a;
}

// 已經修好的地方。
float PetFixAmt(float3 ws)
{
    float f = 0;
    [unroll] for (int k = 0; k < 4; k++)
    {
        float r = _PetFix[k].w;
        if (r > 0.01) f = max(f, saturate((r - distance(ws.xz, _PetFix[k].xz)) / 1.4));
    }
    return f;
}

// Only circular anomalies tint nearby objects. River gameplay still uses
// PetVoidRaw in PetRealmClip, independently of the terrain's fixed colour.
float PetVoidMask(float3 ws)
{
    float raw = PetVoidCircle(ws);
    if (raw <= 0) return 0;
    return raw * (1 - PetLightAmt(ws)) * (1 - PetFixAmt(ws));
}

// Use only the three carried flames, with height attenuation between shelves.
float RiverLight(float3 ws)
{
    float light=0;
    [unroll] for(int j=0;j<3;j++)
    {
        float4 flame=_PetLights[j];
        light=max(light,PetLightOne(ws,flame)*(1-smoothstep(1.2,2.9,abs(ws.y-flame.y))));
    }
    return light;
}
float _PetRiverFade;
float PetRiverPigment(float4 tag)
{
    return tag.w == -1 ? saturate(tag.x) * _PetRiverFade : 0;
}

float PetDither(float4 positionCS)
{
    const float bayer[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    uint2 px = (uint2)positionCS.xy % 4;
    return (bayer[px.x + px.y * 4] + 0.5) / 16.0;
}

// 現實／異域才有的東西：realm 1＝只存在現實（異域裡要燈照到才看得到，例如斷掉的橋、遺失的東西）；
// realm 2＝只存在異域（燈一照就消失，例如黑暗中的水晶台階）。
void PetRealmClip(float3 ws, float4 positionCS, half realm)
{
    if (realm < 0.5) return;
    float dark = PetVoidRaw(ws) * (1 - PetLightAmt(ws)) * (1 - PetFixAmt(ws));
    float vis = realm < 1.5 ? 1 - dark : dark;
    clip(vis - PetDither(positionCS));
}

// 透視圈（使用者 2026-12-10：樹擋住角色時直接消失很突兀）：
// _PetSee：xy＝角色在畫面上的位置（0..1），z＝圈的半徑（畫面高度的比例；0＝關掉），w＝角色離鏡頭的距離。
// 只有「比角色更靠近鏡頭」、又在圈裡的部分會用網點慢慢變淡，圈外照常；影子不受影響。
float4 _PetSee;

void PetSeeThroughClip(float3 ws, float4 positionCS, half enabled)
{
    if (enabled <= 0 || _PetSee.z <= 0) return;
    float2 suv = GetNormalizedScreenSpaceUV(positionCS);
    float2 dd = (suv - _PetSee.xy) * float2(_ScreenParams.x / _ScreenParams.y, 1);
    float depth = -TransformWorldToView(ws).z;
    half a = smoothstep(_PetSee.z, _PetSee.z * 0.45, length(dd)) * saturate((_PetSee.w - depth - 0.6) / 2.5);
    clip(PetDither(positionCS) - a * 0.82);
}

// 黑暗圈（開場廢墟，使用者 2026-12-10：小景浮在黑暗裡，點火後光往外推）：
// _PetDark：xyz＝光的中心，w＝看得到的半徑（0＝關掉，其他場景不受影響）。圈外慢慢暗到全黑，邊緣像火光一樣微微晃動。
float4 _PetDark;

half PetDarkAmt(float3 ws)
{
    float r = _PetDark.w;
    if (r < 0.01) return 1;
    // 球形（使用者 2026-12-11）：連高度一起算，開場頭頂的屋頂落在圈外、是黑的。中心抬到身體中間的高度。
    float3 dv = ws - (_PetDark.xyz + float3(0, 0.4, 0));
    dv.y *= 1.2;
    float d = length(dv);
    float a = atan2(ws.z - _PetDark.z, ws.x - _PetDark.x);
    r += sin(a * 4 + _Time.y * 1.7) * 0.25 + sin(a * 7 - _Time.y * 2.6) * 0.12 + sin(_Time.y * 9.0) * 0.06;
    half k = saturate((r - d) / (1.5 + r * 0.25));
    return k * k * (3 - 2 * k);
}

half3 PetDarken(half3 col, float3 ws) { return col * PetDarkAmt(ws); }

// 失色：轉成偏冷的灰。
half3 PetVoidDesat(half3 c, half m)
{
    half l = dot(c, half3(0.3, 0.59, 0.11));
    return lerp(c, half3(l * 0.85 + 0.03, l * 0.87 + 0.03, l * 0.95 + 0.05), m);
}

// 風：一陣一陣的；h＝離地高度（或草葉的 0..1），amount＝擺動幅度。異域裡沒有風（燈照到的地方有）。
float3 PetWind(float3 ws, float h, float amount)
{
    float t = _Time.y;
    float gust = 0.55 + 0.45 * sin(t * 0.55 + ws.x * 0.07 + ws.z * 0.05);
    float s = sin(t * 1.6 + ws.x * 0.45 + ws.z * 0.3) * 0.7 + sin(t * 2.9 + ws.x * 1.1 - ws.z * 0.4) * 0.3;
    float calm = 1 - PetVoidMask(ws);
    return float3(s, 0, s * 0.45) * (h * h) * amount * gust * calm;
}

// D2 meshes only. Unmarked geometry, including the other scenes, stays fixed.
float3 _D2Walker;
float _D2Clock;
float3 D2Position(float3 ws,float4 tag)
{
    if(tag.w<70.9 || tag.w>73.1)return ws;
    float t=_D2Clock;
    float2 axis=float2(.91,.41);
    float x=dot(tag.xy,axis);
    float gust=smoothstep(-.6,.9,sin(t*.83-x*.46)+.35*sin(t*1.32-x*.7+tag.y*.31));
    if(tag.w>72.5){
        float life=frac(t*(.13+.07*tag.z)+tag.z*19);
        float scale=smoothstep(0,.14,life)*(1-smoothstep(.66,1,life));
        ws.xz=tag.xy+(ws.xz-tag.xy)*scale+axis*(life-.5)*3.6;
        ws.y+=.26*sin(life*4.7)+.07*sin(t*2+tag.z*15);
        return ws;
    }
    if(tag.z<=0)return ws;
    float weight=tag.z;
    if(_PetVoidSegR>.01) weight*=1-PetVoidMask(float3(tag.x,ws.y,tag.y));
    float wave=sin(t*2.1-x*.94+ws.z*.33);
    if(tag.w>71.5){
        ws.xz+=axis*weight*(.095*gust+.045*wave+.018*sin(t*3+ws.x*2));
        ws.y+=.026*weight*wave;
    }else{
        float2 delta=tag.xy-_D2Walker.xz;
        float press=(1-smoothstep(.13,.72,length(delta)))*(1-smoothstep(.55,1.3,abs(ws.y-_D2Walker.y)));
        ws.xz+=weight*(axis*(.018+.11*gust+.029*wave)+delta/max(.12,length(delta))*.16*press);
        ws.y-=weight*(.026*gust+.105*press);
    }
    return ws;
}

#endif
