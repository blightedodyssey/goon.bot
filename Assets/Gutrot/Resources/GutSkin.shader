Shader "Gutrot/Skin"
{
    // The see-through skin. _Side 0: far inner wall. 1: near outer skin. 2: the collar, which is the inside turned out.
    Properties
    {
        _Side ("Side", Float) = 1
        _Skin ("Skin", Color) = (1,0.4,0.35,1)
        _Flesh ("Flesh", Color) = (0.7,0.12,0.2,1)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        _ZWrite ("ZWrite", Float) = 0
        _Crack ("Crack (below 0 follows rot)", Float) = -1
        _GutHollow ("Hollow darkness from the rim", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull] ZWrite [_ZWrite] Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Common.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Skin, _Flesh;
                float _Side, _Cull, _ZWrite, _Crack, _GutHollow;
            CBUFFER_END
            struct A { float3 p : POSITION; float3 n : NORMAL; float4 c : COLOR; };
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float4 c : COLOR; float3 o : TEXCOORD2; };
            V vert(A v)
            {
                V o;
                o.w = TransformObjectToWorld(v.p);
                o.p = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(v.n);
                o.c = v.c;
                o.o = v.p;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n);
                float3 view = normalize(_WorldSpaceCameraPos - i.w);
                Light sun = GetMainLight();
                float facing = abs(dot(n, view));
                float rim = pow(1 - facing, 2.2);
                // A window of sky light on the upper left of the glass, and a thin lower bounce.
                float3 up = normalize(float3(0, 1, 0) + cross(view, float3(0, 1, 0)) * 0.7 + view * 0.9);
                float spec = smoothstep(0.972, 0.992, dot(n, up)) * 0.4 + pow(saturate(dot(n, normalize(view + sun.direction))), 260) * 0.8;
                spec += smoothstep(0.55, 0.8, dot(n, -up + view * 1.0)) * rim * 0.25;
                float3 light = GutAmbient(n) * 1.1 + sun.color * saturate(dot(n, sun.direction) * 0.5 + 0.5) * 0.8;
                float veins = pow(saturate(sin(i.o.x * 9 + sin(i.o.y * 7 + i.o.z * 3) * 1.6) * 0.5 + 0.5), 14);

                if (_Side < 0.5)
                {
                    // Dark violet glass behind, warm where the little world lights it from inside.
                    float3 dark = float3(0.016, 0.006, 0.036);
                    float heart = smoothstep(0.35, 1.0, facing);
                    float3 warm = lerp(float3(0.62, 0.34, 0.08), float3(0.75, 0.08, 0.03), _GutRot);
                    float3 c = dark + float3(0.07, 0.02, 0.13) * step(0.30, rim) + warm * (step(0.72, heart) * 0.10 + step(0.93, heart) * 0.16);
                    return half4(c, 0.93);
                }
                if (_Side > 1.5)
                {
                    float wet = pow(saturate(dot(n, normalize(view + sun.direction))), 40);
                    float3 c = lerp(_Flesh.rgb * 0.9 + _GutGlow.rgb * 0.25, _Skin.rgb, i.c.a) * (light * 0.75 + 0.1) + veins * _Flesh.rgb * 0.8;
                    return half4(c + wet * 0.5 + rim * _Skin.rgb * 0.4, 0.97);
                }
                // Dark glass drawn in flat steps: a violet band near the edge, then ink.
                float edge = 1 - facing;
                float3 s = lerp(float3(0.10, 0.03, 0.20), lerp(float3(0.42, 0.20, 0.66), float3(0.50, 0.06, 0.12), _GutRot), step(0.66, edge));
                s = lerp(s, float3(0.05, 0.015, 0.09), step(0.80, edge));
                float a = edge > 0.80 ? 1 : edge > 0.62 ? 0.62 : edge > 0.42 ? 0.30 : 0.05;
                // The glass cracks as the world rots, and the cracks burn. A body can also crack by damage.
                float line1 = 1 - abs(GutNoise(i.o * 2.6 + 3) * 2 - 1), wide = _Crack >= 0.0 ? saturate(_Crack) : smoothstep(0.3, 1, _GutRot);
                float line2 = 1 - abs(GutNoise(i.o * 5.3 + 11) * 2 - 1);
                line1 = max(line1, line2 - 0.02);
                float crack = step(1 - 0.05 * wide, line1);
                s = lerp(s, lerp(float3(0.75, 0.035, 0.02), float3(2.2, 0.75, 0.25), step(1 - 0.016 * wide, line1)), crack);
                a = max(a, crack);
                // Empty: darkness closes in from the glass rim towards the town.
                if (_GutHollow > 0.001)
                {
                    float he = 1.0 - _GutHollow * 0.84;
                    float ragged = (GutNoise(i.o * 4.0 + 7.0) - 0.5) * 0.12;
                    float hollow = smoothstep(he - 0.05, he + 0.05, edge + ragged);
                    s = lerp(s, float3(0.008, 0.003, 0.014), hollow);
                    a = max(a, hollow * 0.97);
                }
                a = lerp(a, a * 0.4, _GutPeek);
                return half4(s + step(0.18, spec) * 0.9, saturate(a + step(0.18, spec) * 0.9));
            }
            ENDHLSL
        }
    }
}
