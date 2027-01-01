Shader "Gutrot/Scenery"
{
    // Still painted plants, batched as quads. One vertex stream: foot xyz + (corner xy, height, flip).
    // Turned to the camera about Y in the vertex shader, swayed by the wind and bent away from the orb.
    Properties
    {
        _A ("A", 2D) = "white" {}
        _B ("B", 2D) = "white" {}
        _C ("C", 2D) = "white" {}
        _HasB ("Has B", Float) = 0
        _HasC ("Has C", Float) = 1
        _Aspect ("Aspect (w/h)", Float) = 1
        _Sway ("Sway", Float) = 1
        _Tear ("Tear (xy card speed)", Vector) = (0, 0, 0, 0)
        _Pull ("Pull (xy card dir, z amount)", Vector) = (0, 0, 0, 0)
        _Turn ("Turn (flayed from edge)", Float) = 0
        _Light ("Light", Float) = 1
        _Grey ("Grey (wilted petal)", Float) = 0
        _Fade ("Fade", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "CardCommon.hlsl"
        #include "Between.hlsl"

        // Plants in front of you come apart into blocks, so they never hide you.
        void Part(float2 uv, float3 w) { clip(frac(sin(dot(floor(uv * float2(40, 40)), float2(12.99, 78.23))) * 43758.5) - max(GutBetween(w, 2.1), saturate(1.6 - distance(w, _WorldSpaceCameraPos) / (_GutOrb.w * 3.0))) * 1.02); }

        struct A { float3 foot : POSITION; float4 data : TEXCOORD0; };

        float3 SceneryWorld(A v, out float2 uv)
        {
            float3 foot = TransformObjectToWorld(v.foot);
            float2 corner = v.data.xy;
            float h = max(v.data.z, 0.001);
            float flip = v.data.w;
            float width = h * max(_Aspect, 0.001);
            float2 to = _WorldSpaceCameraPos.xz - foot.xz;
            float tl = length(to);
            to = tl > 1e-4 ? to / tl : float2(0.0, 1.0);
            float3 right = float3(-to.y, 0.0, to.x);
            float3 pos = foot + right * ((corner.x - 0.5) * width * flip) + float3(0.0, corner.y * h, 0.0);
            float bend = corner.y * corner.y * _Sway;
            if (bend > 0.0)
            {
                pos += CardWind(foot, bend) * h;
                // Bend away from the orb.
                float2 away = pos.xz - _GutOrb.xz;
                float d = max(length(away), 1e-3);
                float push = saturate(1.0 - d / (_GutOrb.w * 2.1 + 0.25));
                pos.xz += away / d * push * bend * h * 0.35;
                pos.y -= push * bend * h * 0.18;
            }
            uv = corner;
            return pos;
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off ZWrite On ZTest LEqual AlphaToMask On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; };
            V vert(A v)
            {
                V o;
                float2 uv;
                o.w = SceneryWorld(v, uv);
                o.p = TransformWorldToHClip(o.w);
                o.uv = uv;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float4 col = CardColor(i.uv, i.uv);
                clip(col.a - 0.5);
                Part(i.uv, i.w);
                col.rgb *= CardGrade(saturate(_GutRot));
                float3 n = normalize(_WorldSpaceCameraPos - i.w);
                col.rgb = CardLight(col.rgb, i.w, n);
                col.rgb = CardFog(col.rgb, i.w);
                return half4(col.rgb, col.a);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; };
            V vert(A v)
            {
                V o;
                float2 uv;
                float3 w = SceneryWorld(v, uv);
                o.p = TransformWorldToHClip(w); o.w = w;
                o.uv = uv;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float4 col = CardColor(i.uv, i.uv);
                clip(col.a - 0.5);
                Part(i.uv, i.w);
                return 0;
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
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A v)
            {
                V o;
                float2 uv;
                float3 w = SceneryWorld(v, uv);
                float4 p = TransformWorldToHClip(ApplyShadowBias(w, float3(0, 1, 0), _LightDirection));
                #if UNITY_REVERSED_Z
                p.z = min(p.z, UNITY_NEAR_CLIP_VALUE);
                #else
                p.z = max(p.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.p = p; o.uv = uv;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float4 col = CardColor(i.uv, i.uv);
                clip(col.a - 0.5);
                return 0;
            }
            ENDHLSL
        }
    }
}
