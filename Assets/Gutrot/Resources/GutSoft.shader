Shader "Gutrot/Soft"
{
    // Everything solid. Colour is in the vertices (rgb linear, a is how much it glows), so one material draws it all.
    // Cel: two hard tones and a small third. Flat ground wears painted ground_0, peeled surfaces ground_2 or meat_2.
    Properties
    {
        _Receive ("Receive shadows", Float) = 1
        _Sway ("Grass sway", Float) = 0
        _Inside ("Inside the orb", Float) = 0
        _Flesh ("Wet living wall", Float) = 0
        _Turned ("Turned into a hunter", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        _GutTown ("Town piece inside the player orb", Float) = 0
        _GutRoomDim ("Room light out", Float) = 0
        _GutRoomFlash ("Room raw red flash", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Common.hlsl"
        TEXTURE2D(_Ground0); SAMPLER(sampler_Ground0);
        TEXTURE2D(_Ground2); SAMPLER(sampler_Ground2);
        TEXTURE2D(_Meat2); SAMPLER(sampler_Meat2);
        CBUFFER_START(UnityPerMaterial)
            float _Receive, _Sway, _Inside, _Cull, _Flesh, _Turned;
            float _GutTown, _GutRoomDim, _GutRoomFlash;
        CBUFFER_END

        struct A { float3 p : POSITION; float3 n : NORMAL; float4 c : COLOR; float2 uv : TEXCOORD0; };

        float3 World(A v)
        {
            if (_Turned > 0)
            {
                // Barbs that push out of the skin and sink back.
                float barb = pow(GutNoise(v.p * 7), 3);
                v.p += v.n * barb * (0.5 + 0.2 * sin(_Time.y * 5 + v.p.y * 4));
            }
            float3 w = TransformObjectToWorld(v.p);
            if (_Sway > 0)
            {
                float bend = v.uv.y * v.uv.y * _Sway;
                w.x += bend * sin(_Time.y * 1.7 + w.x * 0.35 + w.z * 0.2) * 0.07;
                float2 away = w.xz - _GutOrb.xz;
                float d = max(length(away), 1e-3);
                float push = saturate(1 - d / (_GutOrb.w * 2.1 + 0.25));
                w.xz += away / d * push * bend * 0.5;
                w.y -= push * bend * 0.35;
            }
            if (_Flesh > 0 && _GutBody.w > 0)
            {
                // The belly breathes. The floor stays still, so steering stays honest.
                float lift = saturate((w.y + 499) * 0.25);
                w += TransformObjectToWorldNormal(v.n) * (lift * 0.16 * sin(_Time.y * 1.6 + w.x * 0.5 + w.z * 0.4 + w.y * 0.6));
            }
            return w;
        }

        // Hides what stands between the camera and the orb, so you never lose sight of yourself.
        void Cutaway(float3 w, float2 pixel)
        {
            bool inside = _GutBody.w > 0;
            if (_Inside > 0 || _Sway <= 0 && (!inside || w.y < _GutBody.y + 0.35)) return;
            float3 path = _GutBody.xyz - _WorldSpaceCameraPos;
            float along = dot(w - _WorldSpaceCameraPos, path) / dot(path, path);
            float off = distance(w, _WorldSpaceCameraPos + path * saturate(along)) / _GutOrb.w;
            float wide = inside ? lerp(5, 2, saturate(along)) : 1.7;
            float hide = along < 0.97 ? 1 - smoothstep(wide * 0.55, wide, off) : 0;
            float2 cell = floor(fmod(pixel, 4));
            float grain = frac(52.9829189 * frac(dot(cell, float2(0.06711056, 0.00583715)) * 31.7));
            clip(grain * 0.96 + 0.02 - hide);
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float3 o : TEXCOORD2; float4 c : COLOR; };

            V vert(A v)
            {
                V o;
                o.w = World(v);
                o.p = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(v.n);
                o.c = v.c;
                o.o = v.p;
                return o;
            }

            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                Cutaway(i.w, i.p.xy);
                float3 n = normalize(i.n) * (front || _Sway > 0 ? 1 : -1);
                float3 view = normalize(_WorldSpaceCameraPos - i.w);
                if (_Turned > 0)
                {
                    float crack = pow(1 - abs(GutNoise(i.o * 3.5) * 2 - 1), 9);
                    i.c.rgb = lerp(i.c.rgb * 0.12, float3(0.05, 0.012, 0.05), 0.5) + crack * float3(1, 0.13, 0.05) * 0.5;
                    i.c.a = crack * (0.9 + 0.5 * sin(_Time.y * 6));
                }
                if (_Flesh > 0)
                {
                    float big = GutNoise(i.w * 0.55), fine = GutNoise(i.w * 2.3 + big);
                    float vein = pow(1 - abs(GutNoise(i.w * 0.8 + 7) * 2 - 1), 14);
                    float h = big * 0.5 + fine * 0.22 + vein * 0.2;
                    float3 px = ddx(i.w), py = ddy(i.w), r1 = cross(py, n), r2 = cross(n, px);
                    float det = dot(px, r1);
                    float3 slope = (ddx(h) * r1 + ddy(h) * r2) * sign(det) / max(abs(det), 1e-5);
                    n = normalize(n - clamp(slope, -1.2, 1.2) * 0.35);
                    float beat = exp(-frac(_Time.y / 1.1 - distance(i.w, _GutBody.xyz) * 0.05) * 5);
                    i.c.rgb *= lerp(0.62, 1.15, big);
                    i.c.rgb = lerp(i.c.rgb, i.c.rgb * float3(1.35, 0.72, 0.66) + float3(0.05, 0.004, 0.01), vein * 0.75);
                    i.c.a += vein * (0.05 + 0.35 * beat);
                }

                float grass = step(0.5, _Sway);
                float flat = (1.0 - grass) * step(0.62, n.y) * (1.0 - step(0.5, _Flesh)) * (1.0 - step(0.5, _Inside));
                // Ground and grass are big meshes, so object space is the meadow. Props stick to their own mesh.
                float3 pp = grass > 0 || flat > 0 ? (grass > 0 ? i.o : i.w) : i.o;
                // Peel mask: many small wounds, and a second, finer noise to break the edge so it is ragged.
                float pf = grass > 0 ? 1.15 : flat > 0 ? 0.42 : 1.9;
                float nse = GutNoise(pp * pf) * 0.76 + GutNoise(pp * pf * 3.3 + 11.0) * 0.24;
                float dab = GutNoise(pp * (grass > 0 ? 0.7 : flat > 0 ? 0.16 : 1.4));
                float3 paint = i.c.rgb * lerp(0.84, 1.10, floor(dab * 4.0) * 0.333333);

                // Painted ground: ground_0, and ground_2 where peeled. World xz, 1 tile per 9 m,
                // second sample at 0.37 scale to hide repeats; vertex colour only as a gentle tint.
                float2 guv = i.w.xz / 9.0;
                float3 g0 = SAMPLE_TEXTURE2D(_Ground0, sampler_Ground0, guv).rgb;
                g0 *= saturate(0.55 + 1.8 * SAMPLE_TEXTURE2D(_Ground0, sampler_Ground0, guv * 0.37 + 0.31).rgb);
                float3 g2 = SAMPLE_TEXTURE2D(_Ground2, sampler_Ground2, guv).rgb;
                g2 *= saturate(0.55 + 1.8 * SAMPLE_TEXTURE2D(_Ground2, sampler_Ground2, guv * 0.37 + 0.31).rgb);
                float3 tint = saturate(0.72 + 0.7 * i.c.rgb);
                float3 groundPaint = g0 * tint;
                float3 groundMeat = g2 * lerp(float3(1.0, 1.0, 1.0), tint, 0.4);
                float3 clean = lerp(paint, groundPaint, flat);

                // Peeled props: meat_2 triplanar with 2 projections (the weakest axis is dropped).
                float3 an = abs(n);
                float3 tw = max(an - min(an.x, min(an.y, an.z)), 0.0);
                tw /= max(tw.x + tw.y + tw.z, 1e-4);
                float3 mp = i.w * 0.7;
                float3 propMeat = SAMPLE_TEXTURE2D(_Meat2, sampler_Meat2, mp.zy).rgb * tw.x
                                + SAMPLE_TEXTURE2D(_Meat2, sampler_Meat2, mp.xz).rgb * tw.y
                                + SAMPLE_TEXTURE2D(_Meat2, sampler_Meat2, mp.xy).rgb * tw.z;
                float3 meat = lerp(propMeat, groundMeat, flat);

                float cover = GutCover();
                float resist = saturate(1.0 - i.c.a * 1.6) * (1.0 - GutWarn(i.c.rgb));
                float peel = step(nse, cover) * step(0.001, cover) * resist;
                float band = max(fwidth(nse) * 1.7, 0.0035);
                float dlt = nse - cover;
                float lip = step(0.0, dlt) * step(dlt, band) * step(0.001, cover) * resist;
                float ink = step(0.0, -dlt) * step(-dlt, band) * step(0.001, cover) * resist;

                float3 pale = lerp(float3(0.94, 0.89, 0.80), float3(0.80, 0.74, 0.64), _GutRot * 0.4);
                float3 alb = lerp(lerp(clean, meat, peel), pale, lip);

                Light sun = GetMainLight();
                float ndl = dot(n, sun.direction);
                float sh = 1;
                if (_Receive > 0) sh = step(0.55, MainLightRealtimeShadow(TransformWorldToShadowCoord(i.w)));
                // 2 lit, 1 mid, 0 a small deep cap. Cast shadow cuts the lit tone off hard.
                float tone = ndl > 0.16 ? 2.0 : ndl > -0.50 ? 1.0 : 0.0;
                if (sh < 0.5) tone = min(tone, 1.0);
                float hold = saturate(max(peel, lip));
                float3 litC = alb * (float3(0.40, 0.42, 0.44) + sun.color * 0.58);
                float3 midC = GutShift(alb, 0, hold);
                float3 deepC = GutShift(alb, 1, hold);
                float3 c = tone > 1.5 ? litC : tone > 0.5 ? midC : deepC;
                c = lerp(c, float3(0.05, 0.012, 0.018), ink);

                float rim = step(0.68, 1.0 - saturate(dot(n, view))) * step(0.02, ndl) * sh * (1.0 - grass) * (1.0 - flat);
                c += rim * lerp(float3(1.0, 0.84, 0.58), float3(0.82, 0.26, 0.10), _GutRot) * 0.40;
                // No gloss at rot 0. A small hard wet dot from 0.5 on.
                float wet = saturate((_GutRot - 0.5) * 4.0);
                float spec = step(0.955, saturate(dot(n, normalize(view + sun.direction)))) * wet * sh * (1.0 - grass);
                c += spec * float3(0.85, 0.82, 0.78) * 0.55;
                float3 addLight = GutOrbLight(i.w, n);
                float3 addGlow = i.c.rgb * i.c.a * (grass > 0 ? 0.5 : 2.3);
                if (_GutTown > 0.5) { float keep = 1.0 - 0.9 * saturate(_GutRoomDim); addLight *= keep; addGlow *= keep; }
                c += addLight;
                c += addGlow;
                if (_Inside > 0)
                {
                    // The little world is lit like gold from within, and like embers at the end.
                    float l = dot(c, float3(0.3, 0.5, 0.2));
                    float3 gold = lerp(float3(1.5, 0.86, 0.22), float3(1.6, 0.34, 0.08), _GutRot) * (l * 1.15 + 0.08 + 0.2 * saturate(n.y));
                    float3 col = lerp(c * 0.8, gold, 0.68);
                    if (_GutTown > 0.5)
                    {
                        // Hungry: the whole town dims.
                        col *= lerp(1.0, 0.42, saturate(_GutHunger));
                        // A gnawed room flashes raw red.
                        if (_GutRoomFlash > 0.001) col = lerp(col, float3(2.6, 0.16, 0.06), saturate(_GutRoomFlash));
                        // Empty: red cracks creep over the town, and darkness closes in from the glass.
                        float empty = saturate(_GutEmpty);
                        if (empty > 0.001)
                        {
                            float3 q = i.w * 3.1;
                            float line1 = 1.0 - abs(GutNoise(q + 3.0) * 2.0 - 1.0);
                            float line2 = 1.0 - abs(GutNoise(q * 2.17 + 11.0) * 2.0 - 1.0);
                            float streak = max(line1, line2 - 0.02);
                            float crack = step(1.0 - 0.02 - 0.09 * empty, streak);
                            col = lerp(col, float3(2.4, 0.07, 0.03), crack);
                            float rad = length(i.w - _GutOrb.xyz) / max(_GutOrb.w, 1e-3);
                            float edge = lerp(1.08, 0.24, empty) + (GutNoise(i.w * 2.4 + 5.0) - 0.5) * 0.14;
                            float dark = smoothstep(edge - 0.06, edge + 0.06, rad);
                            col = lerp(col, float3(0.012, 0.004, 0.018), dark);
                        }
                        // A real meal floods warm light back from the mouth outwards.
                        float relief = saturate(_GutRelief.y);
                        if (relief > 0.001)
                        {
                            float d = distance(i.w, _GutMouth.xyz) / max(_GutOrb.w, 1e-3);
                            float front = _GutRelief.x * 2.3;
                            float lit = 1.0 - smoothstep(front - 0.35, front, d);
                            col += lit * relief * (col * 0.9 + float3(0.55, 0.32, 0.10));
                        }
                    }
                    return half4(col, 1);
                }
                return half4(GutFog(c, i.w), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            float3 _LightDirection;
            float4 vert(A v) : SV_POSITION
            {
                float3 n = TransformObjectToWorldNormal(v.n);
                float4 p = TransformWorldToHClip(ApplyShadowBias(World(v), n, _LightDirection));
                #if UNITY_REVERSED_Z
                p.z = min(p.z, UNITY_NEAR_CLIP_VALUE);
                #else
                p.z = max(p.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return p;
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; };
            V vert(A v) { V o; o.w = World(v); o.p = TransformWorldToHClip(o.w); return o; }
            half4 frag(V i) : SV_Target { Cutaway(i.w, i.p.xy); return 0; }
            ENDHLSL
        }
    }
}
