Shader "Custom/EstradaAvatarProfundidade"
{
    Properties
    {
        _EscalaLarguraCachoeira ("Escala Largura Fios", Float) = 1.35
        _EscalaAlturaCachoeira ("Escala Altura Fios", Float) = 0.28
        _VelocidadeCachoeira ("Velocidade Queda", Float) = 2.4
        [Enum(Local Y (Cilindro), 0, World Y (Estrada), 1)] _ModoFade ("Modo Altura Fade", Float) = 0
        _InicioFade ("Altura Inicio Fade (Visivel)", Float) = 0.65
        _FimFade ("Altura Fim Fade (Invisivel)", Float) = -0.85
        _IrregularidadeFade ("Irregularidade Pontas Fade", Range(0.0, 2.0)) = 0.45
        _CorteProfundidade ("Corte Fade Profundidade", Range(0.01, 0.5)) = 0.05
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent-50"
        }

        Pass
        {
            Name "DepthPrepass"
            Tags { "LightMode" = "UniversalForward" }

            ColorMask 0
            ZWrite On
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                float _EscalaLarguraCachoeira;
                float _EscalaAlturaCachoeira;
                float _VelocidadeCachoeira;
                float _ModoFade;
                float _InicioFade;
                float _FimFade;
                float _IrregularidadeFade;
                float _CorteProfundidade;
            CBUFFER_END

            float Hash21(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            float Noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionOS = IN.positionOS.xyz;
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionHCS = TransformWorldToHClip(OUT.positionWS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 normalWS = normalize(IN.normalWS);

                clip(normalWS.y + 0.35);

                float mascaraTopo = smoothstep(0.45, 0.78, normalWS.y);

                if (mascaraTopo < 0.95)
                {
                    float tempo = _Time.y;
                    float3 absN = pow(abs(normalWS), 4.0);
                    float somaXZ = max(absN.x + absN.z, 0.0001);

                    float2 uvX = float2(IN.positionWS.z * (_EscalaLarguraCachoeira * 0.45), IN.positionWS.y * (_EscalaAlturaCachoeira * 0.6) + tempo * (_VelocidadeCachoeira * 0.65));
                    float2 uvZ = float2(IN.positionWS.x * (_EscalaLarguraCachoeira * 0.45), IN.positionWS.y * (_EscalaAlturaCachoeira * 0.6) + tempo * (_VelocidadeCachoeira * 0.65));

                    float ruidaoFade = (Noise2D(uvX) * absN.x + Noise2D(uvZ) * absN.z) / somaXZ;
                    float alturaRef = lerp(IN.positionOS.y, IN.positionWS.y, step(0.5, _ModoFade));
                    float alturaComRuido = alturaRef + (ruidaoFade - 0.5) * _IrregularidadeFade;
                    float fadeVertical = smoothstep(_FimFade, _InicioFade, alturaComRuido);

                    float visibilidade = lerp(fadeVertical, 1.0, mascaraTopo);
                    clip(visibilidade - _CorteProfundidade);
                }

                return 0;
            }
            ENDHLSL
        }
    }
}