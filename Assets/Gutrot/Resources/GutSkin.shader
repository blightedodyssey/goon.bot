Shader "Gutrot/Skin"
{
    // The see-through skin. _Side 0: far inner wall. 1: near outer skin. 2: the collar, which is the inside turned out.
    Properties
    {
        _Side ("Side", Float) = 1
        _Skin ("Skin", Color) = (1,0.4,0.35,1)
        _Flesh ("Flesh", Color) = (0.7,0.12,0.2,1)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        _ZWrite ("ZWrite", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull] ZWrite [_ZWrite] Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Common.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Skin, _Flesh;
                float _Side, _Cull, _ZWrite;
            CBUFFER_END
            struct A { float3 p : POSITION; float3 n : NORMAL; float4 c : COLOR; };
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float4 c : COLOR; float3 o : TEXCOORD2; };
            V vert(A v)
            {
                V o;
                o.w = TransformObjectToWorld(v.p);
                o.p = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(v.n);
                o.c = v.c;
                o.o = v.p;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n);
                float3 view = normalize(_WorldSpaceCameraPos - i.w);
                Light sun = GetMainLight();
                float facing = abs(dot(n, view));
                float rim = pow(1 - facing, 2.2);
                float spec = pow(saturate(dot(n, normalize(view + sun.direction))), 90);
                float3 light = GutAmbient(n) * 1.1 + sun.color * saturate(dot(n, sun.direction) * 0.5 + 0.5) * 0.8;
                float veins = pow(saturate(sin(i.o.x * 9 + sin(i.o.y * 7 + i.o.z * 3) * 1.6) * 0.5 + 0.5), 14);

                if (_Side < 0.5)
                {
                    float3 c = _Flesh.rgb * (light * 0.55 + _GutGlow.rgb * 0.35) + _Flesh.rgb * veins * 0.35;
                    return half4(c, lerp(0.62, 0.3, _GutPeek));
                }
                if (_Side > 1.5)
                {
                    float wet = pow(saturate(dot(n, normalize(view + sun.direction))), 40);
                    float3 c = lerp(_Flesh.rgb * 1.5, _Skin.rgb, i.c.a * 0.5) * (light + 0.25) + veins * _Flesh.rgb * 0.5;
                    return half4(c + wet * 0.8 + rim * _Skin.rgb * 0.4, 0.97);
                }
                float3 s = _Skin.rgb * light + _Skin.rgb * rim * 0.5;
                float a = lerp(0.07, 0.93, rim);
                a = lerp(a, a * 0.4, _GutPeek);
                return half4(s + spec * 1.6, saturate(a + spec));
            }
            ENDHLSL
        }
    }
}
