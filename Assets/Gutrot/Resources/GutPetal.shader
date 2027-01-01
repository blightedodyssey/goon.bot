Shader "Gutrot/Petal"
{
    // The painted petals, peeled and graded like GutCard, tinted per vertex.
    // Vertex alpha 0 multiplies the painting; 1 recolours its light into the tint (own colours, bone).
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
        _Grey ("Grey (wilted petal)", Float) = 0
        _Fade ("Fade", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "CardCommon.hlsl"
        struct A { float3 p : POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; };
        ENDHLSL

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off ZWrite On ZTest LEqual AlphaToMask On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; float4 c : COLOR; };
            V vert(A v)
            {
                V o;
                o.w = CardWorld(v.p, v.uv);
                o.p = TransformWorldToHClip(o.w);
                o.uv = v.uv;
                o.c = v.c;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float4 col = CardColor(i.uv, i.uv);
                clip(col.a - 0.5);
                float3 tex = col.rgb;
                float lum = dot(tex, float3(0.30, 0.50, 0.20));
                float a = saturate(i.c.a);
                float3 tint = i.c.rgb;
                col.rgb = (tex * tint * (1.0 - a) + lum * tint * 2.0 * a) * CardGrade(saturate(_GutRot));
                if (_Grey > 0.001)
                {
                    float g = dot(col.rgb, float3(0.30, 0.50, 0.20));
                    col.rgb = lerp(col.rgb, g.xxx * 0.72 + float3(0.045, 0.045, 0.052), saturate(_Grey));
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
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A v) { V o; o.uv = v.uv; o.p = TransformWorldToHClip(CardWorld(v.p, v.uv)); return o; }
            half4 frag(V i) : SV_Target
            {
                float4 col = CardColor(i.uv, i.uv);
                clip(col.a - 0.5);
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
                float4 col = CardColor(i.uv, i.uv);
                clip(col.a - 0.5);
                return 0;
            }
            ENDHLSL
        }
    }
}
