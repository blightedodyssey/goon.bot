#ifndef GUT_BETWEEN
#define GUT_BETWEEN
// 1 where a point hides the orb from the camera, falling to 0 around it. Needs _GutOrb.
float GutBetween(float3 w, float wide)
{
    if (_GutOrtho > 0.5)
    {
        float3 f = _GutCamFwd.xyz;
        float3 d = _GutOrb.xyz - w;
        float along = dot(d, f);
        float perp = length(d - f * along);
        return step(_GutOrb.w * 0.3, along) * saturate((_GutOrb.w * wide - perp) / (_GutOrb.w * 0.55));
    }
    float3 toOrb = _GutOrb.xyz - _WorldSpaceCameraPos, toPoint = w - _WorldSpaceCameraPos;
    float far = max(length(toOrb), 1e-3), along = dot(toPoint, toOrb / far);
    float off = length(toPoint * (far / max(along, 1e-2)) - toOrb);
    return step(0.0, along) * step(along, far - _GutOrb.w * 0.3) * saturate((_GutOrb.w * wide - off) / (_GutOrb.w * 0.55));
}
#endif
