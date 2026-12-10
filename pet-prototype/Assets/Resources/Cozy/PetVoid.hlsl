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

// 在異域範圍裡多少（不管燈）。
float PetVoidRaw(float3 ws)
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

// 被提燈照到多少（0..1），邊緣柔和、微微晃動像燭光。
float PetLightAmt(float3 ws)
{
    float r = _PetLight.w;
    if (r < 0.01) return 0;
    float d = distance(ws.xz, _PetLight.xz);
    float a = atan2(ws.z - _PetLight.z, ws.x - _PetLight.x);
    r += sin(a * 5 + _Time.y * 2.1) * 0.12 + sin(a * 3 - _Time.y * 1.3) * 0.1;
    return saturate((r - d) / 1.1);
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

// 現在看起來失色多少（燈照到、修好的地方都不失色）。
float PetVoidMask(float3 ws)
{
    float raw = PetVoidRaw(ws);
    if (raw <= 0) return 0;
    return raw * (1 - PetLightAmt(ws)) * (1 - PetFixAmt(ws));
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

#endif
