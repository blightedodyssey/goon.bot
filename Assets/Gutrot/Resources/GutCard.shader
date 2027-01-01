Shader "Gutrot/Card"
{
    // Unlit cutout card. Still is clean; motion tears it into square blocks; _GutRot peels A -> B -> C.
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
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Common.hlsl"
        TEXTURE2D(_A); SAMPLER(sampler_A);
        TEXTURE2D(_B); SAMPLER(sampler_B);
        TEXTURE2D(_C); SAMPLER(sampler_C);
        CBUFFER_START(UnityPerMaterial)
            float4 _Tear;
            float _HasB, _HasC, _Aspect, _Sway;
        CBUFFER_END

        struct A { float3 p : POSITION; float2 uv : TEXCOORD0; };

        // _Sway bends the top in the wind; the foot stays planted.
        float3 CardWorld(A v)
        {
            float3 w0 = TransformObjectToWorld(v.p);
            float bend = v.uv.y * v.uv.y * _Sway;
            float3 lp = v.p;
            lp.x += bend * (sin(_Time.y * 1.6 + w0.x * 0.35 + w0.z * 0.21) * 0.08 + 0.02);
            lp.z += bend * sin(_Time.y * 1.1 + w0.z * 0.27 + w0.x * 0.17) * 0.03;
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
            const float N = 48.0;
            float2 cell = floor(q * N);
            float rnd = GutHash(float3(cell.y, floor(_Time.y * 12.0), 5.0));
            float len = (0.25 + 0.75 * rnd) * strength * 0.14;
            float2 c = (cell + 0.5) / N;
            float2 sc = floor((c + dir * len) * N);
            float2 sq = (sc + 0.5) / N;
            float2 torn = float2(sq.x / _Aspect, sq.y);
            return len > 0.004 ? torn : uv;
        }

        float3 CardGrade(float rot)
        {
            return rot < 0.5 ? lerp(float3(1.0, 0.99, 0.97), float3(0.93, 0.86, 0.90), rot * 2.0)
                             : lerp(float3(0.93, 0.86, 0.90), float3(1.0, 0.74, 0.66), (rot - 0.5) * 2.0);
        }

        // Peel: A until 0.2, B at 0.5, C from 0.9. Without B it goes straight A to C.
        // The front of the peel is a dark red band of blocks.
        float4 CardColor(float2 uv, float2 tuv)
        {
            float4 a = SAMPLE_TEXTURE2D(_A, sampler_A, tuv);
            float4 b = SAMPLE_TEXTURE2D(_B, sampler_B, tuv);
            float4 c = SAMPLE_TEXTURE2D(_C, sampler_C, tuv);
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
            float4 second = hasB > 0.5 ? b : c;
            float4 col = p1 ? second : a;
            float e1 = (p1 && d1 < 0.06 && t1 < 0.999) ? 1.0 : 0.0;
            col.rgb = lerp(col.rgb, Edge, e1);

            float t2 = hasB * hasC * saturate((rot - 0.5) / 0.4);
            float n2 = CardBlock(cell, 7.0);
            float d2 = t2 - n2;
            bool p2 = t2 > 0.0 && d2 > 0.0;
            col = p2 ? c : col;
            float e2 = (p2 && d2 < 0.06 && t2 < 0.999) ? 1.0 : 0.0;
            col.rgb = lerp(col.rgb, Edge, e2);
            return col;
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
                o.w = CardWorld(v);
                o.p = TransformWorldToHClip(o.w);
                o.uv = v.uv;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float4 col = CardColor(i.uv, CardTear(i.uv));
                clip(col.a - 0.5);
                col.rgb *= CardGrade(saturate(_GutRot));
                col.rgb = lerp(col.rgb, GutFog(col.rgb, i.w), 0.55); // Painted things stay crisp far away.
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
            V vert(A v) { V o; o.uv = v.uv; o.p = TransformWorldToHClip(CardWorld(v)); return o; }
            half4 frag(V i) : SV_Target
            {
                float4 col = CardColor(i.uv, CardTear(i.uv));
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
                float4 p = TransformWorldToHClip(ApplyShadowBias(CardWorld(v), float3(0, 1, 0), _LightDirection));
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
                float4 col = CardColor(i.uv, CardTear(i.uv));
                clip(col.a - 0.5);
                return 0;
            }
            ENDHLSL
        }
    }
}
