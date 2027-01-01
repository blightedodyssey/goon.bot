Shader "Gutrot/Flat"
{
    // Flat vertex-colour cutout, graded and lit like the painted cards. Used by the power gems.
    Properties
    {
        _A ("A", 2D) = "white" {}
        _B ("B", 2D) = "white" {}
        _C ("C", 2D) = "white" {}
        _HasB ("Has B", Float) = 0
        _HasC ("Has C", Float) = 0
        _Aspect ("Aspect (w/h)", Float) = 1
        _Sway ("Sway", Float) = 0
        _Tear ("Tear (xy card speed)", Vector) = (0, 0, 0, 0)
        _Pull ("Pull (xy card dir, z amount)", Vector) = (0, 0, 0, 0)
        _Turn ("Turn (flayed from edge)", Float) = 0
        _Light ("Light", Float) = 0
        _Grey ("Grey (wilted petal)", Float) = 0
        _Fade ("Fade", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "CardCommon.hlsl"
        struct A { float3 p : POSITION; float3 n : NORMAL; float4 c : COLOR; };
        ENDHLSL

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float4 c : COLOR; };
            V vert(A v)
            {
                V o;
                o.w = TransformObjectToWorld(v.p);
                o.p = TransformWorldToHClip(o.w);
                o.c = v.c;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float3 alb = i.c.rgb * CardGrade(saturate(_GutRot));
                float3 n = normalize(_WorldSpaceCameraPos - i.w);
                alb = CardLight(alb, i.w, n);
                alb = CardFog(alb, i.w);
                return half4(alb, 1);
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
            struct V { float4 p : SV_POSITION; };
            V vert(A v) { V o; o.p = TransformWorldToHClip(TransformObjectToWorld(v.p)); return o; }
            half4 frag(V i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
