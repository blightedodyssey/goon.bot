Shader "Gutrot/Sky"
{
    // Painted panoramas _Sky0..2, set as global textures by Look.Build from Resources/Paint/sky_0..2.
    // Each covers 180 degrees of yaw and mirrors for the rest; horizon row on the horizon, clamped above.
    // The fog colour is matched to the picture's lowest row in Look.Build.
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Common.hlsl"
            TEXTURE2D(_Sky0); SAMPLER(sampler_Sky0);
            TEXTURE2D(_Sky1); SAMPLER(sampler_Sky1);
            TEXTURE2D(_Sky2); SAMPLER(sampler_Sky2);

            struct V { float4 p : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float3 p : POSITION) { V o; o.p = TransformObjectToHClip(p); o.d = p; return o; }

            float SkyMask(float u, float v, float seed)
            {
                return saturate(GutNoise(float3(u * 3.1, v * 4.3, seed)) * 0.65
                              + GutNoise(float3(u * 6.8 + 3.0, v * 8.6, seed + 4.0)) * 0.35);
            }

            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d);
                float az = atan2(d.x, d.z);
                // Half a turn of yaw per panorama, mirrored on the far half, drifting very slowly.
                float a = frac((az / PI + _Time.y * 0.004 + 1.0) * 0.5) * 2.0 - 1.0;
                float f = a > 0.5 ? 1.0 - a : a < -0.5 ? -1.0 - a : a;
                float u = saturate(0.5 + f);
                // Bottom row sits on the horizon; clamped above and below.
                float el = asin(clamp(d.y, -1.0, 1.0));
                float v = saturate(el / (PI * 0.42));
                float rot = saturate(_GutRot);

                float3 s0 = SAMPLE_TEXTURE2D(_Sky0, sampler_Sky0, float2(u, v)).rgb;
                float3 s1 = SAMPLE_TEXTURE2D(_Sky1, sampler_Sky1, float2(u, v)).rgb;
                float3 s2 = SAMPLE_TEXTURE2D(_Sky2, sampler_Sky2, float2(u, v)).rgb;

                // Soft cloud-shaped mask between the three pictures.
                float m1 = SkyMask(u, v, 1.7);
                float k1 = saturate(rot * 2.0);
                float w1 = saturate((k1 - 0.7 * m1) / max(1.0 - 0.7 * m1, 1e-3));
                w1 = w1 * w1 * (3.0 - 2.0 * w1);
                float3 sky = lerp(s0, s1, w1);

                float m2 = SkyMask(u, v, 8.3);
                float k2 = saturate((rot - 0.5) * 2.0);
                float w2 = saturate((k2 - 0.7 * m2) / max(1.0 - 0.7 * m2, 1e-3));
                w2 = w2 * w2 * (3.0 - 2.0 * w2);
                sky = lerp(sky, s2, w2);
                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
}
