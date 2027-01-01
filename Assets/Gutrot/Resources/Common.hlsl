#ifndef GUTROT_COMMON
#define GUTROT_COMMON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

// Set once per frame from Look.cs.
float4 _GutOrb;      // xyz centre, w radius
float4 _GutGlow;     // rgb light colour, w reach
float4 _GutSkyTop;
float4 _GutSkyMid;
float4 _GutSkyLow;
float4 _GutFog;      // rgb colour, w density
float4 _GutBody;     // xyz the orb you steer, w 1 while you are inside the belly
float  _GutPeek;
float  _GutRot;      // 0 late morning, 1 flayed
float  _GutOrtho;    // 1 in the painted orthographic dungeon
float4 _GutCamFwd;   // xyz camera forward, set once in Look.Build
float  _GutWaterOn;  // 1 in dungeon mode: soft waterline on cards
float  _GutWaterY;   // pool water height

// Set once per frame from Orb.cs: how the player's own belly is being eaten.
float  _GutHunger;   // 0..1 the town dims and its lights go out
float  _GutEmpty;    // 0..1 red cracks and darkness creep over the town
float4 _GutRelief;   // x wave front 0..1, y warm glow 0..1, zw unused
float4 _GutMouth;    // xyz world point the warm light floods from

float3 GutAmbient(float3 n)
{
    return n.y > 0 ? lerp(_GutSkyMid.rgb, _GutSkyTop.rgb, n.y) : lerp(_GutSkyMid.rgb, _GutSkyLow.rgb, -n.y);
}

float3 GutFog(float3 c, float3 positionWS)
{
    float d = _GutOrtho > 0.5 ? dot(positionWS - _WorldSpaceCameraPos, _GutCamFwd.xyz) : distance(positionWS, _WorldSpaceCameraPos);
    d *= _GutFog.w;
    return lerp(_GutFog.rgb, c, exp(-d * d));
}

float3 GutOrbLight(float3 positionWS, float3 n)
{
    float3 to = _GutOrb.xyz - positionWS;
    float d = length(to);
    float fall = saturate(1 - d / _GutGlow.w);
    return _GutGlow.rgb * fall * fall * saturate(dot(n, to / max(d, 1e-3)) * 0.5 + 0.5);
}

float GutHash(float3 p) { p = frac(p * 0.3183 + 0.1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }

float GutNoise(float3 p)
{
    float3 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    return lerp(lerp(lerp(GutHash(i), GutHash(i + float3(1, 0, 0)), f.x), lerp(GutHash(i + float3(0, 1, 0)), GutHash(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(GutHash(i + float3(0, 0, 1)), GutHash(i + float3(1, 0, 1)), f.x), lerp(GutHash(i + float3(0, 1, 1)), GutHash(i + 1), f.x), f.y), f.z);
}

// 0 at rot 0.2 and below, about a third at 0.5, all at 1.
float GutCover() { return saturate((_GutRot - 0.2) * 1.25); }

// Four flat brush patches. One octave, quantised.
float GutDab(float3 p) { return floor(saturate(GutNoise(p)) * 4.0) * 0.333333; }

// How clearly this is the warning red, so flaying and hue shift leave it readable.
float GutWarn(float3 c) { return saturate(c.r * 1.15 - max(c.g, c.b) - 0.25); }

// Shadow tone: cool violet-green at dawn of the game, dried blood at the end. shade 0 mid, 1 deep.
float3 GutShift(float3 alb, float shade, float hold)
{
    float luma = dot(alb, float3(0.30, 0.52, 0.18));
    float3 cool = lerp(float3(0.42, 0.56, 0.50), float3(0.40, 0.36, 0.60), 0.5);
    float3 dry = float3(0.48, 0.11, 0.10);
    float3 hue = lerp(cool, dry, _GutRot);
    hue *= lerp(1.0, 0.62, shade);
    float3 shifted = lerp(alb, luma * hue * 1.65, 0.72);
    float3 held = alb * lerp(0.78, 0.36, shade);
    return lerp(lerp(shifted, held, hold), alb * lerp(0.7, 0.4, shade), GutWarn(alb));
}
#endif
