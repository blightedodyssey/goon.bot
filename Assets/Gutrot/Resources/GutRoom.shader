Shader "Gutrot/Room"
{
    // A painting laid back onto the plain blocks it was painted over. The dungeon camera never turns, so it always fits.
    Properties
    {
        _Day ("Painting", 2D) = "grey" {}
        _Late ("Painting, rotted", 2D) = "grey" {}
        _Wet ("Water", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Common.hlsl"
            TEXTURE2D(_Day); SAMPLER(sampler_Day);
            TEXTURE2D(_Late); SAMPLER(sampler_Late);
            CBUFFER_START(UnityPerMaterial)
                float4 _Day_ST, _Late_ST;
                float _Wet;
            CBUFFER_END
            float4 _RoomLook;          // xyz the point in the middle of the painting, w metres across
            float4 _RoomRight, _RoomUp;
            float4 _RoomLamp[8];       // xyz where, w how far
            float4 _RoomGlow[8];       // rgb
            float4 _RoomFeet[12];      // xyz, w radius: a soft shadow under everyone
            float4 _RoomWet[12];       // xyz, w radius: ripples around feet in water
            struct A { float3 p : POSITION; };
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; };
            V vert(A v) { V o; o.w = TransformObjectToWorld(v.p); o.p = TransformWorldToHClip(o.w); return o; }
            half4 frag(V i) : SV_Target
            {
                float3 d = i.w - _RoomLook.xyz;
                float2 uv = float2(dot(d, _RoomRight.xyz), dot(d, _RoomUp.xyz) * 16.0 / 9.0) / _RoomLook.w + 0.5;
                float glint = 0;
                if (_Wet > 0.5)
                {
                    float2 q = i.w.xz; float t = _Time.y;
                    float2 wave = float2(sin(q.x * 1.9 + t * 1.3) + sin(q.y * 2.7 - t * 1.7 + q.x), cos(q.y * 2.1 + t * 1.1) + sin(q.x * 3.1 + t * 1.9 - q.y));
                    uv += wave * 0.0009;
                    float a = sin(q.x * 2.3 + wave.x * 1.3 + t * 0.7) * sin(q.y * 2.6 + wave.y * 1.2 - t * 0.6);
                    glint = pow(saturate(1 - abs(a) * 3.5), 4) * 0.08;
                }
                float3 c = SAMPLE_TEXTURE2D(_Day, sampler_Day, uv).rgb;
                float3 late = SAMPLE_TEXTURE2D(_Late, sampler_Late, uv).rgb;
                // The rot creeps in from the dark seams first, not as a plain fade.
                float seam = dot(c, float3(0.3, 0.6, 0.1));
                float rot = saturate(_GutRot * 1.6 - seam * 0.6);
                c = lerp(c, late, rot);
                c += glint * lerp(float3(0.6, 1, 0.95), float3(1, 0.35, 0.3), rot);
                float3 n = normalize(cross(ddy(i.w), ddx(i.w)));
                float3 add = 0;
                for (int k = 0; k < 8; k++)
                {
                    float3 to = _RoomLamp[k].xyz - i.w; float far = max(_RoomLamp[k].w, 0.001);
                    float l = saturate(1 - length(to) / far);
                    add += _RoomGlow[k].rgb * l * l * (0.45 + 0.55 * saturate(abs(dot(n, normalize(to + 1e-4)))));
                }
                c += c * add * 2.2 + add * 0.05;
                if (_Wet > 0.5)
                    for (int w = 0; w < 12; w++)
                    {
                        float3 rw = i.w - _RoomWet[w].xyz;
                        float rad = max(_RoomWet[w].w, 0.001);
                        float dist = length(rw.xz);
                        float band = (1 - smoothstep(rad, rad + 0.45, dist)) * smoothstep(rad * 0.35, rad, dist);
                        float wave = 0.5 + 0.5 * sin(dist * 20.0 - _Time.y * 6.0);
                        c += step(abs(rw.y), 0.6) * band * wave * float3(0.55, 0.85, 0.9) * 0.22;
                    }
                for (int s = 0; s < 12; s++)
                {
                    float3 f = i.w - _RoomFeet[s].xyz;
                    float on = saturate(1 - length(f.xz) / max(_RoomFeet[s].w * 1.15, 0.001)) * step(abs(f.y), 0.5);
                    c *= 1 - 0.55 * smoothstep(0, 0.75, on);
                }
                return half4(c, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" }
            Cull Off ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Common.hlsl"
            float4 vert(float3 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
