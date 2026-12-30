// Flipbook VFX (sprite sheet): şekil doğrudan sheet'in alpha kanalında, renk _Color'dan gelir.
// Kareler keskin geçer; solma, kontur ve karışım yok.
Shader "VFX/Flipbook Sprite"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Sheet (A = şekil)", 2D) = "black" {}
        _Grid ("Sütun, Satır", Vector) = (3, 3, 0, 0)
        _Frame ("Kare", Float) = 0
        [HDR] _Color ("Renk", Color) = (1, 1, 1, 1)
        _DepthBias ("Kameraya Yaklaştırma", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_TexelSize;
                float4 _Grid;
                half4 _Color;
                float _Frame;
                float _DepthBias;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);

                // Yalnızca derinliği kameraya yaklaştır: efekt gövdenin içinde kaybolmaz, yeri değişmez
                float3 toCamera = SafeNormalize(GetCameraPositionWS() - ws);
                float4 biased = TransformWorldToHClip(ws + toCamera * _DepthBias);
                o.positionCS.z = biased.z / biased.w * o.positionCS.w;

                float frame = clamp(floor(_Frame), 0, _Grid.x * _Grid.y - 1);
                float2 cell = float2(fmod(frame, _Grid.x), _Grid.y - 1 - floor(frame / _Grid.x));
                o.uv = (cell + v.uv) / _Grid.xy;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 color = _Color;
                color.a *= SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a;
                return color;
            }
            ENDHLSL
        }
    }
}
