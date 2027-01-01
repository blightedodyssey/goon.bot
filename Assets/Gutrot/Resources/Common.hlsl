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
float  _GutPeek;
float  _GutRot;      // 0 lush dusk, 1 only living things glow

float3 GutAmbient(float3 n)
{
    return n.y > 0 ? lerp(_GutSkyMid.rgb, _GutSkyTop.rgb, n.y) : lerp(_GutSkyMid.rgb, _GutSkyLow.rgb, -n.y);
}

float3 GutFog(float3 c, float3 positionWS)
{
    float d = distance(positionWS, _WorldSpaceCameraPos) * _GutFog.w;
    return lerp(_GutFog.rgb, c, exp(-d * d));
}

float3 GutOrbLight(float3 positionWS, float3 n)
{
    float3 to = _GutOrb.xyz - positionWS;
    float d = length(to);
    float fall = saturate(1 - d / _GutGlow.w);
    return _GutGlow.rgb * fall * fall * saturate(dot(n, to / max(d, 1e-3)) * 0.5 + 0.5);
}
#endif
