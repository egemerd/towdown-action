// Yerdeki saldırı işareti. Şekli ve durumu GroundTelegraphs.cs gönderir, renkler TelegraphStyle asset'indedir.
// Yalnızca zemine boyanır: deliklerin içine, ringin dışına ve yerde duran karakterlerin üstüne taşmaz.
Shader "VFX/Telegraph"
{
    Properties
    {
        _GroundTolerance ("Zemin Payı (yükseklik)", Float) = 0.08
    }

    SubShader
    {
        // Diğer efektlerin altında kalsın
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-50" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _GroundTolerance;
                float4 _Shape; // x: 1 = şerit, 0 = daire ailesi | y: uzunluk / dış yarıçap | z: yarım genişlik / iç yarıçap | w: yarım açı
                float4 _State; // x: doluluk | y: baştan silinen uzunluk | z: çakma | w: saydamlık
                float4 _Line;  // x: sınır kalınlığı | y: ok aralığı | z: okların kayması | w: açılma
                half4 _OutlineColor;
                half4 _AreaColor;
                half4 _FillColor;
                half4 _FlashColor;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float2 local : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);

                float2 scale = float2(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m02_m12_m22));
                o.local = v.positionOS.xz * scale; // unit cinsinden, +y = saldırı yönü
                return o;
            }

            void ClipToGround(Varyings i)
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.positionCS);
                #if UNITY_REVERSED_Z
                float depth = SampleSceneDepth(uv);
                #else
                float depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, SampleSceneDepth(uv));
                #endif
                float3 scene = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);
                clip(_GroundTolerance - abs(scene.y - i.positionWS.y));
            }

            half4 frag(Varyings i) : SV_Target
            {
                ClipToGround(i);

                float2 p = i.local;
                float open = _Line.w;
                float d;     // sınıra uzaklık, içeride eksi
                float reach; // 0 = saldırının başladığı yer, 1 = ulaştığı yer
                float unit;  // reach'in dünya boyu
                float arrows = 0;

                if (_Shape.x > 0.5)
                {
                    float size = _Shape.y;
                    float along = p.y + size * 0.5;
                    d = max(abs(p.x) - _Shape.z * open, abs(p.y) - size * 0.5);
                    reach = along / size;
                    unit = size;
                    clip(along - _State.y);

                    if (_Line.y > 0)
                    {
                        float v = frac((along - abs(p.x) - _Line.z) / _Line.y);
                        float soft = max(fwidth(along) / _Line.y, 0.001);
                        arrows = smoothstep(0.62 - soft, 0.62 + soft, v) * (1 - smoothstep(1 - soft * 2, 1, v));
                    }
                }
                else
                {
                    float r = length(p);
                    float outer = _Shape.y * open;
                    d = max(r - outer, _Shape.z * open - r);
                    if (_Shape.w < PI - 0.01)
                        d = max(d, abs(p.x) * cos(_Shape.w) - p.y * sin(_Shape.w));
                    unit = max(_Shape.y - _Shape.z, 0.001);
                    reach = (r - _Shape.z) / unit;
                }

                float aa = max(fwidth(d), 0.0005);
                half inside = 1 - smoothstep(-aa, aa, d);
                half border = smoothstep(-_Line.x - aa, -_Line.x + aa, d);

                float front = (_State.x - reach) * unit; // dolgunun ucuna uzaklık (unit)
                half filled = smoothstep(-aa, aa, front);
                half edge = filled * (1 - smoothstep(_Line.x - aa, _Line.x + aa, front));

                half4 color = lerp(_AreaColor, _FillColor, filled);
                color = lerp(color, _OutlineColor, max(arrows * 0.45, max(edge, border)));
                color = lerp(color, _FlashColor, _State.z);
                color.a *= inside * _State.w;
                return color;
            }
            ENDHLSL
        }
    }
}
