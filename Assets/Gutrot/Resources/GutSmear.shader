Shader "Gutrot/Smear"
{
    // Screen-space pixels. Each quad snaps to a cell grid and is a whole number of cells wide.
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+1" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off ZTest LEqual Cull Off
            Blend One Zero
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _GutOrb;
            float _GutOrtho;
            float4 _GutCamFwd;
            #include "Between.hlsl"
            float _GutRot;
            float _GutDungeon;

            struct A
            {
                float4 p : POSITION;
                float4 u0 : TEXCOORD0; // corner.xy (0 or 1), age 0..1, seed
                float4 u1 : TEXCOORD1; // wave, world size
                float4 a : TEXCOORD2;
                float4 b : TEXCOORD3;
            };
            struct V
            {
                float4 p : SV_POSITION;
                float age : TEXCOORD0;
                float seed : TEXCOORD1;
                float4 a : TEXCOORD2;
                float4 b : TEXCOORD3;
            };

            V vert(A i)
            {
                V o;
                float4 clip = TransformWorldToHClip(i.p.xyz);
                float4 side = TransformWorldToHClip(i.p.xyz + float3(i.u1.y, 0, 0));
                float2 ndc = clip.xy / max(clip.w, 1e-4);
                float2 ndc2 = side.xy / max(side.w, 1e-4);
                float cell = max(1.0, round(9.0 * _ScaledScreenParams.y / 1080.0 * (_GutDungeon > 0.5 ? 0.25 : 1.0)));
                float pixW = length((ndc2 - ndc) * _ScaledScreenParams.xy * 0.5);
                float cells = clamp(round(pixW / cell), 1.0, lerp(3.0, 5.0, _GutRot));
                float pick = lerp(0.55, 1.0, frac(i.u0.w * 7.13));
                cells = max(1.0, round(lerp(cells, cells * pick, _GutRot)));

                float2 pix = (ndc * 0.5 + 0.5) * _ScaledScreenParams.xy;
                float tail = i.u0.z * i.u0.z;
                float2 rnd = frac(float2(i.u0.w * 17.13, i.u0.w * 43.71)) - 0.5;
                pix += rnd * tail * cell * lerp(2.5, 11.0, _GutRot);
                pix.x += sin(i.u1.x + i.u0.z * 6.2) * cell * lerp(0.0, 1.6, _GutRot) * tail;
                float2 minC = floor((pix - cells * cell * 0.5) / cell) * cell;
                float2 outP = minC + i.u0.xy * cells * cell;
                float2 back = outP / _ScaledScreenParams.xy * 2.0 - 1.0;
                clip.xy = back * clip.w;
                if (GutBetween(i.p.xyz, 1.35) > i.u0.w * 0.9) clip = float4(0, 0, -2, 1); // Never over the world inside you.
                o.p = clip;
                o.age = i.u0.z;
                o.seed = i.u0.w;
                o.a = i.a;
                o.b = i.b;
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                float t = saturate(i.age);
                float id = floor(t * 4.0);
                clip(lerp(0.98, 0.18, t * t) - frac(i.seed * 13.17));
                float3 c0 = i.a.rgb;
                float3 c1 = lerp(i.a.rgb, i.b.rgb, 0.45);
                float3 mid = lerp(i.a.rgb, i.b.rgb, 0.72);
                float3 c2 = lerp(mid, float3(0.03, 0.015, 0.018), smoothstep(0.35, 0.95, _GutRot));
                float3 c = id < 0.5 ? c0 : id < 1.5 ? c1 : id < 2.5 ? c2 : i.b.rgb;
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
