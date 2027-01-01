Shader "Gutrot/Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Common.hlsl"
            float4 _GutSkyHigh;
            struct V { float4 p : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float3 p : POSITION) { V o; o.p = TransformObjectToHClip(p); o.d = p; return o; }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d);
                float3 c = lerp(_GutFog.rgb, _GutSkyHigh.rgb, smoothstep(0.0, 0.34, d.y));
                // Long soft clouds, lit from below where they are near the sun.
                float a = atan2(d.x, d.z);
                float2 q = float2(a * 3.0 + _Time.y * 0.004, d.y * 16.0);
                float band = sin(q.x * 1.3 + sin(q.y * 1.1) * 1.2) * 0.5 + sin(q.y * 2.1 + sin(q.x * 2.0) * 0.9 + q.x) * 0.5;
                float cloud = smoothstep(0.1, 0.9, band) * smoothstep(0.05, 0.16, d.y) * (1 - smoothstep(0.4, 0.7, d.y));
                c = lerp(c, lerp(_GutFog.rgb * 1.25, float3(1, 0.66, 0.5), 0.35 * (1 - _GutRot)), cloud * 0.55);
                float s = saturate(dot(d, GetMainLight().direction));
                c += float3(1, 0.72, 0.45) * (pow(s, 6) * 0.3 + pow(s, 900) * 2) * (1 - _GutRot);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
