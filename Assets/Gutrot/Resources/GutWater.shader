Shader "Gutrot/Water"
{
    // The tide. uv.x is how high the ground is below each point, so the shore is exact without a depth texture.
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-50" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Common.hlsl"
            struct A { float3 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float ground : TEXCOORD1; };
            V vert(A v)
            {
                V o;
                o.w = TransformObjectToWorld(v.p);
                o.w.y += sin(o.w.x * 0.7 + _Time.y * 1.3) * 0.03 + sin(o.w.z * 0.9 - _Time.y) * 0.03;
                o.p = TransformWorldToHClip(o.w);
                o.ground = v.uv.x;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float deep = i.w.y - i.ground;
                clip(deep);
                float3 q = float3(i.w.x, _Time.y * 0.5, i.w.z);
                float a = GutNoise(q * float3(1.1, 1, 1.1)), b = GutNoise(q * float3(1.1, 1, 1.1) + float3(0.25, 0, 0)), c0 = GutNoise(q * float3(1.1, 1, 1.1) + float3(0, 0, 0.25));
                float3 n = normalize(float3(a - b, 0.8, a - c0));
                float3 view = normalize(_WorldSpaceCameraPos - i.w);
                Light sun = GetMainLight();
                float rim = pow(1 - saturate(dot(n, view)), 4);
                float3 c = lerp(float3(0.1, 0.42, 0.44), float3(0.02, 0.1, 0.17), saturate(deep * 0.7)) * (GutAmbient(n) + sun.color * 0.35 + GutOrbLight(i.w, n));
                c += rim * lerp(_GutFog.rgb, _GutSkyTop.rgb, 0.5) * 0.9;
                c += pow(saturate(dot(n, normalize(view + sun.direction))), 120) * sun.color * 1.2;
                float foam = smoothstep(0.16, 0.0, deep - GutNoise(q * 3) * 0.09) + smoothstep(0.72, 0.8, GutNoise(q * float3(0.8, 1, 0.8) + 9)) * 0.1;
                c += foam * (_GutSkyTop.rgb * 0.7 + 0.12);
                return half4(GutFog(c, i.w), saturate(0.55 + deep * 0.3 + rim * 0.3 + foam * 0.4));
            }
            ENDHLSL
        }
    }
}
