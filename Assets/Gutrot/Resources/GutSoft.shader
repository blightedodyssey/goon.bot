Shader "Gutrot/Soft"
{
    // Everything solid. Colour is in the vertices (rgb linear, a is how much it glows), so one material draws it all.
    Properties
    {
        _Receive ("Receive shadows", Float) = 1
        _Sway ("Grass sway", Float) = 0
        _Inside ("Inside the orb", Float) = 0
        _Flesh ("Wet living wall", Float) = 0
        _Turned ("Turned into a hunter", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Common.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _Receive, _Sway, _Inside, _Cull, _Flesh, _Turned;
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
                float wet = 0;
                if (_Turned > 0)
                {
                    float crack = pow(1 - abs(GutNoise(i.o * 3.5) * 2 - 1), 9);
                    i.c.rgb = lerp(i.c.rgb * 0.12, float3(0.05, 0.012, 0.05), 0.5) + crack * float3(1, 0.13, 0.05) * 0.5;
                    i.c.a = crack * (0.9 + 0.5 * sin(_Time.y * 6));
                }
                if (_Flesh > 0)
                {
                    float big = GutNoise(i.w * 0.55), fine = GutNoise(i.w * 2.3 + big * 2);
                    float vein = pow(1 - abs(GutNoise(i.w * 0.8 + fine * 0.35 + 7) * 2 - 1), 14);
                    float h = big * 0.5 + fine * 0.22 + vein * 0.2;
                    // Turns the height into a bump without needing tangents.
                    float3 px = ddx(i.w), py = ddy(i.w), r1 = cross(py, n), r2 = cross(n, px);
                    float det = dot(px, r1);
                    float3 slope = (ddx(h) * r1 + ddy(h) * r2) * sign(det) / max(abs(det), 1e-5);
                    n = normalize(n - clamp(slope, -1.2, 1.2) * 0.4);
                    float beat = exp(-frac(_Time.y / 1.1 - distance(i.w, _GutBody.xyz) * 0.05) * 5);
                    i.c.rgb *= lerp(0.55, 1.25, big) * lerp(0.85, 1.12, fine);
                    i.c.rgb = lerp(i.c.rgb, i.c.rgb * float3(1.5, 0.75, 0.7) + float3(0.05, 0.004, 0.01), vein * 0.8);
                    i.c.a += vein * (0.06 + 0.5 * beat);
                    wet = 0.35 + 0.65 * smoothstep(0.35, 0.7, fine);
                }
                float shade = 1;
                if (_Receive > 0) shade = MainLightRealtimeShadow(TransformWorldToShadowCoord(i.w));
                Light sun = GetMainLight();
                float wrap = saturate(dot(n, sun.direction) * 0.6 + 0.4);
                float lit = smoothstep(0.12, 0.62, wrap) * lerp(0.3, 1, shade);
                float3 light = GutAmbient(n) + sun.color * lit + GutOrbLight(i.w, n);
                if (_Inside > 0) light = light * 0.55 + float3(1.0, 0.66, 0.32) * (0.45 + 0.75 * saturate(n.y));
                float rim = pow(1 - saturate(dot(n, view)), 3);
                float thin = _Sway > 0 ? 0.9 : (_Cull < 0.5 ? 0.7 : 0);
                light += sun.color * shade * thin * pow(saturate(dot(-view, sun.direction)), 3);
                float3 c = i.c.rgb * (light + rim * _GutSkyTop.rgb * 0.7) + i.c.rgb * i.c.a * (_Sway > 0 ? 0.6 : 2.6);
                c += i.c.rgb * rim * _GutRot * 0.7;
                if (wet > 0)
                {
                    float3 to = normalize(_GutOrb.xyz + float3(0, 1.5, 0) - i.w);
                    float shine = pow(saturate(dot(n, normalize(to + view))), 110) * saturate(1 - distance(i.w, _GutOrb.xyz) / (_GutGlow.w * 1.2));
                    shine += pow(saturate(dot(n, normalize(sun.direction + view))), 90) * shade * 0.5;
                    c += wet * (shine * (_GutGlow.rgb * 0.9 + 0.25) + rim * rim * _GutSkyTop.rgb * 0.5);
                }
                if (_Inside > 0) return half4(c, 1);
                return half4(GutFog(c, i.w), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ColorMask 0 Cull Off
            HLSLPROGRAM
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
            #pragma vertex vert
            #pragma fragment frag
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; };
            V vert(A v) { V o; o.w = World(v); o.p = TransformWorldToHClip(o.w); return o; }
            half4 frag(V i) : SV_Target { Cutaway(i.w, i.p.xy); return 0; }
            ENDHLSL
        }
    }
}
