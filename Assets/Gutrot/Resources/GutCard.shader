Shader "Gutrot/Card"
{
    // Unlit cutout card. Still is clean; motion tears it into square blocks; _GutRot peels A -> B -> C.
    // _Turn reveals C from the edge for hunters; _Pull tears blocks toward the mouth; _Light lights by the world.
    Properties
    {
        _A ("A", 2D) = "white" {}
        _B ("B", 2D) = "white" {}
        _C ("C", 2D) = "white" {}
        _HasB ("Has B", Float) = 1
        _HasC ("Has C", Float) = 1
        _Aspect ("Aspect (w/h)", Float) = 1
        _Sway ("Sway", Float) = 0
        _Tear ("Tear (xy card speed)", Vector) = (0, 0, 0, 0)
        _Pull ("Pull (xy card dir, z amount)", Vector) = (0, 0, 0, 0)
        _Turn ("Turn (flayed from edge)", Float) = 0
        _Light ("Light", Float) = 0
        _Part ("Comes apart in front of you", Float) = 0
        _Grey ("Grey (wilted petal)", Float) = 0
        _Fade ("Fade", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "CardCommon.hlsl"
        #include "Between.hlsl"
        void Part(float2 uv, float3 w)
        {
            if (_Part > 0.5) clip(frac(sin(dot(floor(uv * 40), float2(12.99, 78.23))) * 43758.5) - GutBetween(w, 2.4) * 1.02);
        }
        void CardKeep(float4 sp, float3 w)
        {
            float keep = saturate(_Fade);
            if (_GutWaterOn > 0.5) keep = min(keep, saturate((w.y - _GutWaterY) / 0.10));
            if (keep < 0.999)
            {
                float2 cell = floor(sp.xy);
                float h = frac(52.9829189 * frac(dot(cell, float2(0.06711056, 0.00583715)) * 31.7));
                clip(keep - h);
            }
        }

        struct A { float3 p : POSITION; float2 uv : TEXCOORD0; };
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
                o.w = CardWorld(v.p, v.uv);
                o.p = TransformWorldToHClip(o.w);
                o.uv = v.uv;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                bool hole;
                float2 src = CardPull(i.uv, hole);
                if (hole) discard;
                float4 col = CardColor(i.uv, CardTear(src));
                clip(col.a - 0.5);
                CardKeep(i.p, i.w);
                Part(i.uv, i.w);
                col.rgb *= CardGrade(saturate(_GutRot));
                if (_Grey > 0.001)
                {
                    float g = dot(col.rgb, float3(0.30, 0.50, 0.20));
                    col.rgb = lerp(col.rgb, g.xxx * 0.72 + float3(0.045, 0.045, 0.052), saturate(_Grey));
                }
                if (_Light > 0.5)
                {
                    float3 n = normalize(_WorldSpaceCameraPos - i.w);
                    col.rgb = CardLight(col.rgb, i.w, n);
                }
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
            V vert(A v) { V o; o.uv = v.uv; o.w = CardWorld(v.p, v.uv); o.p = TransformWorldToHClip(o.w); return o; }
            half4 frag(V i) : SV_Target
            {
                bool hole;
                float2 src = CardPull(i.uv, hole);
                if (hole) discard;
                float4 col = CardColor(i.uv, CardTear(src));
                clip(col.a - 0.5);
                CardKeep(i.p, i.w);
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
                float4 p = TransformWorldToHClip(ApplyShadowBias(CardWorld(v.p, v.uv), float3(0, 1, 0), _LightDirection));
                #if UNITY_REVERSED_Z
                p.z = min(p.z, UNITY_NEAR_CLIP_VALUE);
                #else
                p.z = max(p.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.p = p; o.uv = v.uv;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                bool hole;
                float2 src = CardPull(i.uv, hole);
                if (hole) discard;
                float4 col = CardColor(i.uv, CardTear(src));
                clip(col.a - 0.5);
                return 0;
            }
            ENDHLSL
        }
    }
}
