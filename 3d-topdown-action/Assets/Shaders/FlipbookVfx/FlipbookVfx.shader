// Flipbook VFX: düz dolgu + kontur. Sheet'in alpha kanalında şeklin kenarına uzaklık (SDF) durur:
//   0.5 = kenar, büyüdükçe içeri, küçüldükçe dışarı.
// Bu sayede şekil her boyutta keskin kalır ve ara kareler solma yerine şekil değiştirerek geçer.
Shader "VFX/Flipbook"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Sheet (A = SDF)", 2D) = "black" {}
        _Grid ("Sütun, Satır", Vector) = (6, 6, 0, 0)
        _Frame ("Kare", Float) = 0
        [HDR] _Color ("Dolgu", Color) = (1, 1, 1, 1)
        _OutlineColor ("Kontur", Color) = (0, 0, 0, 1)
        _OutlineWidth ("Kontur Kalınlığı", Range(0, 0.45)) = 0.2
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
                half4 _OutlineColor;
                float _Frame;
                float _OutlineWidth;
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

                o.uv = v.uv;
                return o;
            }

            float SampleFrame(float2 uv, float frame)
            {
                if (frame < 0 || frame >= _Grid.x * _Grid.y) return 0; // sheet bitti
                float2 cell = float2(fmod(frame, _Grid.x), _Grid.y - 1 - floor(frame / _Grid.x));
                float2 inset = _MainTex_TexelSize.xy * _Grid.xy; // komşu kareden sızmasın
                return SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, (cell + clamp(uv, inset, 1 - inset)) / _Grid.xy, 0).a;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float frame = floor(_Frame);
                float d = lerp(SampleFrame(i.uv, frame), SampleFrame(i.uv, frame + 1), _Frame - frame);

                float aa = max(fwidth(d) * 0.75, 0.0005);
                float fill = smoothstep(0.5 - aa, 0.5 + aa, d);
                float edge = 0.5 - _OutlineWidth;
                float shape = smoothstep(edge - aa, edge + aa, d);

                half4 color = lerp(_OutlineColor, _Color, fill);
                color.a *= shape;
                return color;
            }
            ENDHLSL
        }
    }
}
