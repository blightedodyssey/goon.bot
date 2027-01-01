Shader "Gutrot/Town"
{
    // The little gold town inside the old one: three hard gold tones and a sharp top light.
    Properties
    {
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Back ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Common.hlsl"
            struct A { float3 p : POSITION; float3 n : NORMAL; float4 c : COLOR; };
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float4 c : COLOR; };
            V vert(A v)
            {
                V o;
                o.w = TransformObjectToWorld(v.p);
                o.p = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(v.n);
                o.c = v.c;
                return o;
            }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 n = normalize(i.n) * (front ? 1.0 : -1.0);
                float3 alb = i.c.rgb;
                float l = dot(alb, float3(0.30, 0.50, 0.20));
                float3 gold = lerp(float3(1.55, 0.88, 0.22), float3(1.60, 0.34, 0.08), saturate(_GutRot));
                float q = l > 0.42 ? 1.28 : l > 0.20 ? 0.86 : 0.48;
                float3 c = lerp(alb * 0.85, gold * q, 0.86);
                c += step(0.55, n.y) * gold * 0.22;
                c *= 0.82 + 0.18 * saturate(n.y * 0.5 + 0.5);
                return half4(c, 1);
            }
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
            #include "Common.hlsl"
            struct A { float3 p : POSITION; };
            struct V { float4 p : SV_POSITION; };
            V vert(A v) { V o; o.p = TransformWorldToHClip(TransformObjectToWorld(v.p)); return o; }
            half4 frag(V i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
