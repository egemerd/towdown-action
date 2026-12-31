// Düz zemin + dünya konumuna sabit ince noktalar. Noktalar hız ve mesafeyi okutur, dikkat çekmez.
Shader "Environment/Ground Dots"
{
    Properties
    {
        _BaseColor ("Zemin", Color) = (0, 0, 0, 1)
        _DotColor ("Nokta", Color) = (0.2, 0.2, 0.2, 1)
        _Spacing ("Aralık", Float) = 1.5
        _DotRadius ("Yarıçap", Float) = 0.035
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "GroundHoles.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _DotColor;
            float _Spacing;
            float _DotRadius;
        CBUFFER_END

        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
        struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };

        Varyings vert(Attributes v)
        {
            Varyings o;
            o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
            return o;
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            half4 frag(Varyings i) : SV_Target
            {
                float2 cell = (frac(i.positionWS.xz / _Spacing) - 0.5) * _Spacing;
                float d = length(cell);
                float aa = max(fwidth(d), 0.0005);
                // Uzakta piksel altına inen noktalar titremesin diye soluklaşır
                float mask = (1 - smoothstep(_DotRadius - aa, _DotRadius + aa, d)) * saturate(_DotRadius / aa);
                mask *= step(0.5, i.normalWS.y); // yalnızca üst yüz
                return ApplyGroundHoles(lerp(_BaseColor, _DotColor, mask), i.positionWS);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half frag(Varyings i) : SV_Target { CutGroundHoles(i.positionWS); return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormalsOnly"
            Tags { "LightMode" = "DepthNormalsOnly" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(Varyings i) : SV_Target { CutGroundHoles(i.positionWS); return half4(NormalizeNormalPerPixel(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
