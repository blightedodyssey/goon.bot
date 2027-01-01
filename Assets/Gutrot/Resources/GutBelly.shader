Shader "Gutrot/Belly"
{
    // Rooms inside the belly. World-space paintings, 1 tile per 5 m, a second sample at 0.37 scale
    // so the repeat breaks. Three flat light steps. Peel follows _GutRot in ragged blocks, as GutSoft does.
    // Walls and floor stay darker than threats. No fog wash and no pink rim: the ink pass draws the edge.
    Properties
    {
        _RoomTint ("Room", Color) = (1, 1, 1, 1)
        _Calm ("Wall or floor", Float) = 0
        _Prop ("Moving part", Float) = 0
        _Alarm ("Floor warning", Float) = 0
        _Receive ("Receive shadows", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Common.hlsl"
        TEXTURE2D(_BellyFloor0); SAMPLER(sampler_BellyFloor0);
        TEXTURE2D(_BellyFloor2); SAMPLER(sampler_BellyFloor2);
        TEXTURE2D(_BellyWall0); SAMPLER(sampler_BellyWall0);
        TEXTURE2D(_BellyWall2); SAMPLER(sampler_BellyWall2);
        TEXTURE2D(_Meat2); SAMPLER(sampler_Meat2);
        float _BellyFloorOn, _BellyWallOn, _BellyMeatOn;
        CBUFFER_START(UnityPerMaterial)
            float4 _RoomTint;
            float _Calm, _Prop, _Alarm, _Receive;
        CBUFFER_END

        struct A { float3 p : POSITION; float3 n : NORMAL; float4 c : COLOR; };

        SAMPLER(sampler_linear_repeat);
        #include "Between.hlsl"
        // Walls come apart into blocks where they would hide you, and end in ragged blocks under the open sky.
        void Part(float3 w, float3 n)
        {
            if (_Calm < 0.5 || n.y > 0.62) return;
            float3 cell = floor(w * 5.0) + 0.5;
            float grain = GutHash(cell), up = w.y - TransformObjectToWorld(float3(0, 0, 0)).y;
            clip(grain * 0.96 + 0.02 - GutBetween(w, 5.0));
            clip(3.1 + GutNoise(w * 0.45) * 2.2 + grain * 0.5 - up);
        }
        // Inline repeat sampler so a clamped import still tiles.
        float3 Sample2(TEXTURE2D_PARAM(tex, samp), float2 uv)
        {
            float3 a = SAMPLE_TEXTURE2D(tex, sampler_linear_repeat, uv).rgb;
            float3 b = SAMPLE_TEXTURE2D(tex, sampler_linear_repeat, uv * 0.37 + 0.31).rgb;
            return a * saturate(0.55 + 1.8 * b);
        }

        float3 Tri(TEXTURE2D_PARAM(tex, samp), float3 w, float3 n)
        {
            float3 an = abs(n);
            float3 tw = max(an - min(an.x, min(an.y, an.z)), 0.0);
            tw /= max(tw.x + tw.y + tw.z, 1e-4);
            float3 p = w / 5.0;
            return Sample2(TEXTURE2D_ARGS(tex, samp), p.zy) * tw.x
                 + Sample2(TEXTURE2D_ARGS(tex, samp), p.xz) * tw.y
                 + Sample2(TEXTURE2D_ARGS(tex, samp), p.xy) * tw.z;
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float4 c : COLOR; };

            V vert(A v)
            {
                V o;
                o.w = TransformObjectToWorld(v.p);
                o.p = TransformWorldToHClip(o.w);
                // Warnings sit on the floor. Pull them toward the camera so the paint cannot cover them.
                if (_Alarm > 0.5)
                {
                    #if UNITY_REVERSED_Z
                    o.p.z += 0.0015 * o.p.w;
                    #else
                    o.p.z -= 0.0015 * o.p.w;
                    #endif
                }
                o.n = TransformObjectToWorldNormal(v.n);
                o.c = v.c;
                return o;
            }

            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                // One alarm colour, unlit, the same red the meshes were painted with.
                if (_Alarm > 0.5) return half4(pow(float3(1.0, 0.26, 0.16), 2.2), 1.0);

                float3 n = normalize(i.n) * (front ? 1.0 : -1.0);
                Part(i.w, n);
                float flat = step(0.62, n.y) * step(i.w.y - TransformObjectToWorld(float3(0, 0, 0)).y, 0.7);
                float3 room = _RoomTint.rgb;
                float3 paint, peeled;
                float tex = 0.0;
                if (_Prop > 0.5)
                {
                    float3 meat = _BellyMeatOn > 0.5 ? Tri(TEXTURE2D_ARGS(_Meat2, sampler_Meat2), i.w * 3.5, n) : float3(1, 1, 1);
                    paint = i.c.rgb * lerp(float3(0.86, 0.86, 0.86), lerp(float3(1, 1, 1), meat * 1.3, 0.22), _BellyMeatOn);
                    peeled = _BellyMeatOn > 0.5 ? meat : paint;
                    tex = _BellyMeatOn;
                }
                else if (flat > 0.5 && _BellyFloorOn > 0.5)
                {
                    float2 uv = i.w.xz / 5.0;
                    paint = Sample2(TEXTURE2D_ARGS(_BellyFloor0, sampler_BellyFloor0), uv);
                    peeled = Sample2(TEXTURE2D_ARGS(_BellyFloor2, sampler_BellyFloor2), uv);
                    tex = 1.0;
                }
                else if (flat < 0.5 && _BellyWallOn > 0.5)
                {
                    paint = Tri(TEXTURE2D_ARGS(_BellyWall0, sampler_BellyWall0), i.w, n);
                    peeled = Tri(TEXTURE2D_ARGS(_BellyWall2, sampler_BellyWall2), i.w, n);
                    tex = 1.0;
                }
                else paint = peeled = i.c.rgb;

                // A painting takes a third of the room's food colour. No painting: keep the mesh colour.
                if (tex > 0.5 && _Calm > 0.5)
                {
                    float3 tint = lerp(float3(1, 1, 1), room / max(max(room.r, room.g), max(room.b, 0.05)), 0.33);
                    paint *= tint;
                    peeled *= tint;
                    if (flat > 0.5) paint = lerp(dot(paint, float3(0.3, 0.6, 0.1)).xxx * float3(1.06, 0.98, 0.86), paint, 0.68);
                }

                // Same ragged block peel as GutSoft: two noises, a hard step, a thin lip, a dark seam.
                float pf = _Prop > 0.5 ? 1.9 : flat > 0.5 ? 0.42 : 1.15;
                float3 pp = i.w;
                float nse = GutNoise(pp * pf) * 0.76 + GutNoise(pp * pf * 3.3 + 11.0) * 0.24;
                float cover = GutCover();
                float resist = saturate(1.0 - i.c.a * 1.6) * (1.0 - GutWarn(i.c.rgb));
                float peel = step(nse, cover) * step(0.001, cover) * resist * tex;
                float band = max(fwidth(nse) * 1.7, 0.0035);
                float dlt = nse - cover;
                float lip = step(0.0, dlt) * step(dlt, band) * step(0.001, cover) * resist * tex;
                float ink = step(0.0, -dlt) * step(-dlt, band) * step(0.001, cover) * resist * tex;
                float3 pale = lerp(float3(0.94, 0.89, 0.80), float3(0.80, 0.74, 0.64), _GutRot * 0.4);
                float3 alb = lerp(lerp(paint, peeled, peel), pale, lip);
                // Painted rooms stay calmer and a little darker than anything you have to read.
                float calm = _Calm > 0.5 && tex > 0.5 ? 1.0 : 0.0;
                if (calm > 0.5) alb *= flat > 0.5 ? 0.95 : 0.92;

                Light sun = GetMainLight();
                float ndl = dot(n, sun.direction);
                float sh = 1.0;
                if (_Receive > 0.5) sh = step(0.55, MainLightRealtimeShadow(TransformWorldToShadowCoord(i.w)));
                float tone = ndl > 0.16 ? 2.0 : ndl > -0.50 ? 1.0 : 0.0;
                if (sh < 0.5) tone = min(tone, 1.0);
                float hold = saturate(max(peel, lip));
                float3 litC = alb * (calm > 0.5 ? float3(1.0, 0.96, 0.90) : float3(1.08, 1.02, 0.96));
                float3 midC = GutShift(alb, 0.0, hold) * (calm > 0.5 ? 0.88 : 1.05);
                float3 deepC = GutShift(alb, 1.0, hold) * (calm > 0.5 ? 0.85 : 1.0);
                float3 c = tone > 1.5 ? litC : tone > 0.5 ? midC : deepC;
                c = lerp(c, float3(0.05, 0.012, 0.018), ink);
                if (calm > 0.5) c += alb * min(GutOrbLight(i.w, n), 0.5);
                if (_Prop > 0.5)
                {
                    c += GutOrbLight(i.w, n);
                    c += i.c.rgb * i.c.a * 1.7;
                }
                return half4(c, 1.0);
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
                float3 w = TransformObjectToWorld(v.p);
                float3 n = TransformObjectToWorldNormal(v.n);
                float4 p = TransformWorldToHClip(ApplyShadowBias(w, n, _LightDirection));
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
            ZWrite On ColorMask R Cull Back
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; };
            V vert(A v) { V o; o.w = TransformObjectToWorld(v.p); o.p = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(v.n); return o; }
            half4 frag(V i) : SV_Target { Part(i.w, normalize(i.n)); return 0; }
            ENDHLSL
        }
    }
}
