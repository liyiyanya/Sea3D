#ifndef OCEANCUBE_WATER
#define OCEANCUBE_WATER
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

// xyz 是晴天、黄昏、月夜的混合权重，w 是第一关已确认的航程。
float4 _HarborSky, _HarborBoat, _HarborTarget;
float4x4 _HarborInverse;
float _HarborWaterY;
float3 guideColor() {
    if(_HarborTarget.w>2.5) return float3(1,.33,.12);
    if(_HarborTarget.w>1.5) return float3(.38,1,.76);
    return float3(1,.765,.273);
}
#define night _HarborSky.z
#define dusk _HarborSky.y
#define seconds _Time.y
float3 palette(float3 dayColor, float3 evening, float3 moonlight) {
    return dayColor * _HarborSky.x + evening * dusk + moonlight * night;
}
float hash21(float2 p) {
    float3 a = frac(p.xyx * float3(.1031,.1030,.0973));
    a += dot(a,a.yzx+33.33);
    return frac((a.x+a.y)*a.z);
}
float mist(float2 p) {
    float2 i = floor(p), f = frac(p);
    f = f*f*(3-2*f);
    return lerp(lerp(hash21(i),hash21(i+float2(1,0)),f.x),
                lerp(hash21(i+float2(0,1)),hash21(i+1),f.x),f.y);
}
// 方块中心在世界原点。三个分量分别为到各对玻璃内壁的有符号距离，内部为正。
float3 harborMargins(float3 world) {
    return 3.0 - abs(mul((float3x3)_HarborInverse, world));
}
float sunLace(float2 uv) {
    float t = seconds*.53;
    float2 p = uv * 4.5 + t*.2;
    p += .65 * sin(p.yx*1.17 + float2(t,-t)) + .38 * cos(p.xy * 2.11 + t);
    float a = sin(p.x + sin(p.y*1.21+t)) + cos(p.y + cos(p.x*1.46-t))*.86;
    return .7*exp(-abs(a)*10) + .3*exp(-abs(a-.14)*6);
}
float3 pool(float depth) {
    return lerp(palette(float3(.094,.797,.802),float3(.17,.585,.68),float3(.067,.43,.55)),
                palette(float3(.012,.255,.42),float3(.033,.17,.36),float3(.011,.047,.184)),saturate(depth));
}
struct Input {
    float4 vertex:POSITION;
    float3 normal:NORMAL;
    float4 color:COLOR;
    float2 uv:TEXCOORD0;
};
struct Pixel {
    float4 position:SV_POSITION;
    float3 pos:TEXCOORD0;
    float3 normal:TEXCOORD1;
    float4 color:COLOR;
    float2 uv:TEXCOORD2;
    float3 local:TEXCOORD3;
};
Pixel vert(Input i) {
    Pixel o;
    o.local=i.vertex.xyz;
    o.pos=TransformObjectToWorld(i.vertex.xyz);
    o.position=TransformWorldToHClip(o.pos);
    o.normal=TransformObjectToWorldNormal(i.normal);
    o.color=i.color;
    o.uv=i.uv;
    return o;
}
#endif
