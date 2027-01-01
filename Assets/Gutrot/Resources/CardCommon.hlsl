#ifndef GUTROT_CARD_COMMON
#define GUTROT_CARD_COMMON
#include "Common.hlsl"

TEXTURE2D(_A); SAMPLER(sampler_A);
TEXTURE2D(_B); SAMPLER(sampler_B);
TEXTURE2D(_C); SAMPLER(sampler_C);

CBUFFER_START(UnityPerMaterial)
    float4 _Tear;
    float4 _Pull;
    float _HasB, _HasC, _Aspect, _Sway, _Turn, _Light, _Part, _Grey, _Fade;
CBUFFER_END

// The shared card wind. The card adds this to its local vertex; scenery scales it by height.
float3 CardWind(float3 w0, float bend)
{
    return float3(bend * (sin(_Time.y * 1.6 + w0.x * 0.35 + w0.z * 0.21) * 0.08 + 0.02), 0.0,
                  bend * sin(_Time.y * 1.1 + w0.z * 0.27 + w0.x * 0.17) * 0.03);
}

// GutCard's vertex placement: sway bends the top in the wind; the foot stays planted.
// _Pull stretches a meal card toward the mouth; zero when not pulled.
float3 CardWorld(float3 p, float2 uv)
{
    float3 lp = p;
    float pull = saturate(_Pull.z);
    if (pull > 0.001)
    {
        float2 dir = _Pull.xy;
        float dl = length(dir);
        if (dl > 1e-4)
        {
            dir /= dl;
            float2 d = float2(lp.x, lp.y - 0.5);
            d += dir * (dot(d, dir) * pull * 0.28 + pull * 0.03);
            lp.x = d.x;
            lp.y = d.y + 0.5;
        }
    }
    float3 w0 = TransformObjectToWorld(lp);
    float bend = uv.y * uv.y * _Sway;
    lp += CardWind(w0, bend);
    return TransformObjectToWorld(lp);
}

// Blocky mask in card space: 1/96 of the card per block.
float CardBlock(float2 cell, float seed)
{
    float n = GutNoise(float3(cell.x * 0.21, cell.y * 0.21, seed));
    float g = GutHash(float3(cell, seed));
    return saturate(n * 0.8 + g * 0.2);
}

// _Tear.xy is card-space speed. Zero when still. On the trailing side pixels snap to
// square blocks and are dragged backwards in rows of different length, strongest at the back edge.
float2 CardTear(float2 uv)
{
    float speed = length(_Tear.xy);
    float moving = saturate((speed - 0.03) / 0.7);
    float2 vel = float2(_Tear.x * _Aspect, _Tear.y);
    float sl = length(vel);
    float2 dir = vel / max(sl, 1e-4);
    float2 q = float2(uv.x * _Aspect, uv.y);
    float2 qc = q - float2(0.5 * _Aspect, 0.5);
    float h = max(0.5 * (abs(dir.x) * _Aspect + abs(dir.y)), 1e-3);
    float along = dot(qc, dir) / h;
    float back = saturate(0.5 - 0.5 * along);
    float strength = moving * back * back;
    const float N = 64.0;
    float2 cell = floor(q * N);
    float rnd = GutHash(float3(cell.y, floor(_Time.y * 12.0), 5.0));
    float len = (0.25 + 0.75 * rnd) * strength * 0.14;
    float2 c = (cell + 0.5) / N;
    float2 sc = floor((c + dir * len) * N);
    float2 sq = (sc + 0.5) / N;
    float2 torn = float2(sq.x / _Aspect, sq.y);
    return len > 0.022 ? torn : uv;
}

float3 CardGrade(float rot)
{
    return rot < 0.5 ? lerp(float3(1.0, 0.99, 0.97), float3(0.93, 0.86, 0.90), rot * 2.0)
                     : lerp(float3(0.93, 0.86, 0.90), float3(1.0, 0.74, 0.66), (rot - 0.5) * 2.0);
}

// Peel: A until 0.2, B at 0.5, C from 0.9. Without B it goes straight A to C.
// The front of the peel is a dark red band of blocks.
// _Turn eats the flayed C picture in from the card edge in blocks (hunters), whatever _GutRot is.
float4 CardColor(float2 uv, float2 tuv)
{
    float4 a = SAMPLE_TEXTURE2D(_A, sampler_A, tuv);
    float4 b = SAMPLE_TEXTURE2D(_B, sampler_B, tuv);
    float4 texC = SAMPLE_TEXTURE2D(_C, sampler_C, tuv);
    float rot = saturate(_GutRot);
    float2 cell = floor(uv * 96.0);
    float hasB = step(0.5, _HasB);
    float hasC = step(0.5, _HasC);
    const float3 Edge = float3(0.16, 0.012, 0.015);

    float can1 = saturate(hasB + hasC);
    float span = lerp(0.7, 0.3, hasB);
    float t1 = can1 * saturate((rot - 0.2) / span);
    float n1 = CardBlock(cell, 1.0 + hasB);
    float d1 = t1 - n1;
    bool p1 = t1 > 0.0 && d1 > 0.0;
    float4 second = hasB > 0.5 ? b : texC;
    float4 col = p1 ? second : a;
    float e1 = (p1 && d1 < 0.06 && t1 < 0.999) ? 1.0 : 0.0;
    col.rgb = lerp(col.rgb, Edge, e1);

    float t2 = hasB * hasC * saturate((rot - 0.5) / 0.4);
    float n2 = CardBlock(cell, 7.0);
    float d2 = t2 - n2;
    bool p2 = t2 > 0.0 && d2 > 0.0;
    col = p2 ? texC : col;
    float e2 = (p2 && d2 < 0.06 && t2 < 0.999) ? 1.0 : 0.0;
    col.rgb = lerp(col.rgb, Edge, e2);

    float turn = saturate(_Turn);
    if (turn > 0.001)
    {
        float2 cc = (cell + 0.5) / 96.0;
        float edge = min(min(cc.x, 1.0 - cc.x), min(cc.y, 1.0 - cc.y));
        float th = turn * 0.62 + GutHash(float3(cell, 5.0)) * 0.1 - 0.05;
        if (edge < th)
        {
            float d = th - edge;
            col = texC;
            if (d < 0.03 && turn < 0.999) col.rgb = lerp(col.rgb, Edge, 1.0);
        }
    }
    return col;
}

// Pulled meal cards: blocks near the mouth side tear away and vanish, the rest slide toward the mouth.
float2 CardPull(float2 uv, out bool hole)
{
    hole = false;
    float pull = saturate(_Pull.z);
    if (pull <= 0.001) return uv;
    float2 dir = _Pull.xy;
    float dl = length(dir);
    if (dl < 1e-4) return uv;
    dir /= dl;
    float2 cell = floor(uv * 96.0);
    float2 cc = (cell + 0.5) / 96.0;
    float rnd = GutHash(float3(cell, 17.0));
    float active = step(rnd, pull);
    float along = dot(cc - 0.5, dir);
    float mouth = 0.5 - along;
    hole = active > 0.5 && mouth < pull * (0.25 + 0.35 * rnd);
    float2 shift = dir * active * pull * (0.02 + 0.05 * rnd);
    return uv - shift;
}

// Lit cards: darken with the evening sky, brighten near the orb and the lamps it carries.
float3 CardLight(float3 alb, float3 w, float3 n)
{
    Light sun = GetMainLight();
    float3 amb = max(GutAmbient(n), float3(0.20, 0.13, 0.15)); // Shapes stay readable in the dark.
    float ndl = saturate(dot(n, sun.direction) * 0.5 + 0.5);
    float3 lit = amb * 0.85 + sun.color * (0.10 + 0.08 * ndl);
    lit += min(GutOrbLight(w, n) * 1.1, 0.9);
    return alb * lit;
}

float3 CardFog(float3 c, float3 w)
{
    return lerp(c, GutFog(c, w), 0.55); // Painted things stay crisp far away.
}
#endif
