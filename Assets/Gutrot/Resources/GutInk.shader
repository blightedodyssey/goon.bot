Shader "Hidden/Gutrot/Ink"
{
    // Thin coloured outline from the resolved depth texture. URP stores that copy with MSAA off
    // (the camera is 4x; this pass never samples Texture2DMS). One pixel wide.
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off ZTest Always Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            float _GutRot;
            float _GutOrtho;
            float4 _GutCamFwd;

            struct A { uint id : SV_VertexID; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };

            V vert(A i)
            {
                V o;
                o.p = GetFullScreenTriangleVertexPosition(i.id);
                o.uv = GetFullScreenTriangleTexCoord(i.id);
                return o;
            }

            float3 At(float2 uv)
            {
                return ComputeWorldSpacePosition(uv, SampleSceneDepth(uv), UNITY_MATRIX_I_VP);
            }

            half4 frag(V i) : SV_Target
            {
                float2 t = _CameraDepthTexture_TexelSize.xy;
                float raw = SampleSceneDepth(i.uv);
                float eye = LinearEyeDepth(raw, _ZBufferParams);
                if (_GutOrtho < 0.5 && eye > 220.0) return half4(0, 0, 0, 0);

                float3 c = ComputeWorldSpacePosition(i.uv, raw, UNITY_MATRIX_I_VP);
                float3 r = At(i.uv + float2(t.x, 0));
                float3 l = At(i.uv - float2(t.x, 0));
                float3 u = At(i.uv + float2(0, t.y));
                float3 d = At(i.uv - float2(0, t.y));
                float3 n = cross(r - l, u - d);
                float nl = dot(n, n);
                if (nl < 1e-8) return half4(0, 0, 0, 0);
                n *= rsqrt(nl);
                float3 view;
                float viewLen;
                if (_GutOrtho > 0.5)
                {
                    view = -_GutCamFwd.xyz;
                    viewLen = 0.0;
                }
                else
                {
                    view = _WorldSpaceCameraPos - c;
                    viewLen = length(view);
                    view /= max(viewLen, 1e-3);
                }
                if (dot(n, view) < 0) n = -n;

                // A real crease leaves the tangent plane. A flat meadow, even edge-on, does not.
                float gap = max(abs(dot(n, r - c)), abs(dot(n, u - c)));
                float reach = max(length(r - c), length(u - c));
                float edge = gap > max(0.045, reach * 0.16) ? 1.0 : 0.0;
                float face = saturate(dot(n, view));
                float flatGround = saturate((n.y - 0.62) * 3.0) * saturate((0.4 - face) * 2.5);
                edge *= 1.0 - flatGround;
                float nearer, fade;
                if (_GutOrtho > 0.5)
                {
                    float dc = dot(c - _WorldSpaceCameraPos, _GutCamFwd.xyz);
                    float dr = dot(r - _WorldSpaceCameraPos, _GutCamFwd.xyz);
                    float du = dot(u - _WorldSpaceCameraPos, _GutCamFwd.xyz);
                    nearer = dc <= min(dr, du) ? 1.0 : 0.0;
                    fade = 1.0;
                }
                else
                {
                    nearer = viewLen <= min(length(_WorldSpaceCameraPos - r), length(_WorldSpaceCameraPos - u)) ? 1.0 : 0.0;
                    fade = saturate((14.0 - viewLen) / 10.0);
                }
                edge *= nearer;
                float3 ink = lerp(float3(0.055, 0.085, 0.15), float3(0.22, 0.035, 0.040), _GutRot);
                return half4(ink, edge * fade * 0.92);
            }
            ENDHLSL
        }
    }
}
