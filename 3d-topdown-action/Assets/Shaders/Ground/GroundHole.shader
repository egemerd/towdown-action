// Zemindeki deliğin duvarı: zeminin kesilmiş kenarı. Yuvarlak boşluğu GroundHoles.hlsl açar, altı boştur.
Shader "Environment/Ground Hole"
{
    Properties
    {
        _RimColor ("Kenar Çizgisi", Color) = (1, 1, 1, 1)
        _WallColor ("Duvar (üst)", Color) = (0.35, 0.35, 0.35, 1)
        _BottomColor ("Duvar (alt)", Color) = (0, 0, 0, 1)
        _LipDepth ("Kenarın İçeri İndiği Pay", Range(0, 0.5)) = 0.06
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _RimColor;
            half4 _WallColor;
            half4 _BottomColor;
            float _LipDepth;
        CBUFFER_END

        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
        struct Varyings { float4 positionCS : SV_POSITION; float depth : TEXCOORD0; float3 normalWS : TEXCOORD1; };

        Varyings vert(Attributes v)
        {
            Varyings o;
            o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
            o.depth = -v.positionOS.y; // 0 = zemin, 1 = duvarın altı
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
                half4 color = lerp(_WallColor, _BottomColor, smoothstep(0, 1, i.depth));
                float aa = max(fwidth(i.depth), 0.0005);
                return lerp(_RimColor, color, smoothstep(_LipDepth - aa, _LipDepth + aa, i.depth));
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
            half frag(Varyings i) : SV_Target { return i.positionCS.z; }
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
            half4 frag(Varyings i) : SV_Target { return half4(NormalizeNormalPerPixel(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
