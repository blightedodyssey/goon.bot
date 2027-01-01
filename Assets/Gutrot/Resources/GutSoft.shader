Shader "Gutrot/Soft"
{
    // Everything solid. Colour is in the vertices (rgb linear, a is how much it glows), so one material draws it all.
    Properties
    {
        _Receive ("Receive shadows", Float) = 1
        _Sway ("Grass sway", Float) = 0
        _Inside ("Inside the orb", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Common.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _Receive, _Sway, _Inside, _Cull;
        CBUFFER_END

        struct A { float3 p : POSITION; float3 n : NORMAL; float4 c : COLOR; float2 uv : TEXCOORD0; };

        float3 World(A v)
        {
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
            return w;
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

            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float4 c : COLOR; };

            V vert(A v)
            {
                V o;
                o.w = World(v);
                o.p = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(v.n);
                o.c = v.c;
                return o;
            }

            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 n = normalize(i.n) * (front || _Sway > 0 ? 1 : -1);
                float3 view = normalize(_WorldSpaceCameraPos - i.w);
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
            float4 vert(A v) : SV_POSITION { return TransformWorldToHClip(World(v)); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
