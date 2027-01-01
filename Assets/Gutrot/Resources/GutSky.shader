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
                float3 c = lerp(_GutFog.rgb, _GutSkyHigh.rgb, smoothstep(0.0, 0.55, d.y));
                float s = saturate(dot(d, GetMainLight().direction));
                c += float3(1, 0.72, 0.45) * (pow(s, 6) * 0.3 + pow(s, 900) * 2) * (1 - _GutRot);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
