#ifndef GUT_BETWEEN
#define GUT_BETWEEN
// 1 where a point hides the orb from the camera, falling to 0 around it. Needs _GutOrb.
float GutBetween(float3 w, float wide)
{
    float3 toOrb = _GutOrb.xyz - _WorldSpaceCameraPos, toPoint = w - _WorldSpaceCameraPos;
    float far = max(length(toOrb), 1e-3), along = dot(toPoint, toOrb / far);
    float off = length(toPoint * (far / max(along, 1e-2)) - toOrb);
    return step(0.0, along) * step(along, far - _GutOrb.w * 0.3) * saturate((_GutOrb.w * wide - off) / (_GutOrb.w * 0.55));
}
#endif
