Shader "Custom/EstradaAvatarEnergia"
{
    Properties
    {
        [Header(Cores e Brilho)]
        _CorTopoBase ("Cor Topo Base", Color) = (0.05, 0.14, 0.32, 1)
        [HDR] _CorFluxoTopo ("Cor Filetes Topo (HDR)", Color) = (0.35, 1.30, 1.55, 1)
        [HDR] _CorEspiritualSecundaria ("Cor Espiritual Secundaria (HDR)", Color) = (0.72, 0.30, 1.45, 1)
        _MisturaEspiritual ("Mistura Cor Secundaria", Range(0.0, 1.0)) = 0.45
        _CorCachoeiraBase ("Cor Cachoeira Base", Color) = (0.05, 0.18, 0.38, 1)
        [HDR] _CorCachoeiraFios ("Cor Fios Cachoeira (HDR)", Color) = (0.45, 1.35, 1.60, 1)
        _MultiplicadorBrilho ("Brilho Geral", Range(0.3, 2.5)) = 1.15
        _BrilhoFios ("Brilho dos Fios (Bloom)", Range(0.0, 3.0)) = 1.25
        _ForcaBordaFresnel ("Brilho Borda Fresnel", Range(0.0, 2.0)) = 0.45
        _BrilhoQuina ("Brilho Quina Queda", Range(0.0, 2.0)) = 0.55

        [Header(Topo Fluxo Espiritual)]
        _OpacidadeTopo ("Opacidade Topo", Range(0.1, 1.0)) = 0.58
        _EscalaFluxoTopo ("Escala Fluxo Topo", Float) = 0.75
        _VelocidadeTopo ("Velocidade Fluxo Topo", Float) = 0.45
        _NitidezTopo ("Nitidez Filetes Topo", Range(1.0, 6.0)) = 2.1

        [Header(Poeira Estelar)]
        _EscalaEstrelas ("Escala Poeira Estelar", Float) = 2.6
        _IntensidadeEstrelas ("Brilho Poeira Estelar", Range(0.0, 3.5)) = 1.35
        _DensidadeEstrelas ("Corte Densidade Estrelas", Range(0.75, 0.99)) = 0.92
        _VelocidadeCintilacao ("Velocidade Cintilacao", Float) = 2.2

        [Header(Lateral Cachoeira HD)]
        _OpacidadeCachoeira ("Opacidade Cachoeira", Range(0.1, 1.0)) = 0.78
        _EscalaLarguraCachoeira ("Escala Largura Fios", Float) = 1.35
        _EscalaAlturaCachoeira ("Escala Altura Fios", Float) = 0.28
        _VelocidadeCachoeira ("Velocidade Queda", Float) = 2.4
        _NitidezCachoeira ("Nitidez Fios Cachoeira", Range(1.0, 6.0)) = 3.0

        [Header(Ressoar dos Passos)]
        [HDR] _CorOndaPasso ("Cor Onda Passo (HDR)", Color) = (0.85, 1.65, 1.85, 1)
        _IntensidadeOndaPasso ("Brilho Onda Passo", Range(0.0, 4.0)) = 1.65
        _RaioMaxOndaPasso ("Raio Maximo Onda", Float) = 2.6
        _DuracaoOndaPasso ("Duracao Onda (Seg)", Float) = 0.85
        _EspessuraAnelOnda ("Espessura Anel", Range(0.05, 0.8)) = 0.22
        _AlcanceVerticalOnda ("Alcance Vertical Onda", Float) = 1.6

        [Header(Fade Inferior)]
        [Enum(Local Y (Cilindro), 0, World Y (Estrada), 1)] _ModoFade ("Modo Altura Fade", Float) = 0
        _InicioFade ("Altura Inicio Fade (Visivel)", Float) = 0.65
        _FimFade ("Altura Fim Fade (Invisivel)", Float) = -0.85
        _IrregularidadeFade ("Irregularidade Pontas Fade", Range(0.0, 2.0)) = 0.45

        [PerRendererData] _OpacidadeTrecho ("Opacidade Trecho", Range(0.0, 1.0)) = 1.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }

            Stencil
            {
                Ref 17
                Comp NotEqual
                Pass Replace
            }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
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

            float _TempoOndasEstrada;
            float4 _OndasEstradaPosTempo[12];
            float _OndasEstradaForca[12];

            CBUFFER_START(UnityPerMaterial)
                half4 _CorTopoBase;
                half4 _CorFluxoTopo;
                half4 _CorEspiritualSecundaria;
                half _MisturaEspiritual;
                half4 _CorCachoeiraBase;
                half4 _CorCachoeiraFios;
                half _MultiplicadorBrilho;
                half _BrilhoFios;
                half _ForcaBordaFresnel;
                half _BrilhoQuina;
                half _OpacidadeTopo;
                float _EscalaFluxoTopo;
                float _VelocidadeTopo;
                float _NitidezTopo;
                float _EscalaEstrelas;
                half _IntensidadeEstrelas;
                float _DensidadeEstrelas;
                float _VelocidadeCintilacao;
                half _OpacidadeCachoeira;
                float _EscalaLarguraCachoeira;
                float _EscalaAlturaCachoeira;
                float _VelocidadeCachoeira;
                float _NitidezCachoeira;
                half4 _CorOndaPasso;
                half _IntensidadeOndaPasso;
                float _RaioMaxOndaPasso;
                float _DuracaoOndaPasso;
                float _EspessuraAnelOnda;
                float _AlcanceVerticalOnda;
                float _ModoFade;
                float _InicioFade;
                float _FimFade;
                float _IrregularidadeFade;
                half _OpacidadeTrecho;
            CBUFFER_END

            float Hash21(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            float2 Hash22(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.xx + p3.yz) * p3.zy);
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

            float Ridged2D(float2 p)
            {
                float n = Noise2D(p);
                return 1.0 - abs(n * 2.0 - 1.0);
            }

            float VoronoiCaustic(float2 uv, float tempo)
            {
                float2 g = floor(uv);
                float2 f = frac(uv);
                float distMin = 8.0;

                for (int y = -1; y <= 1; y++)
                {
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 vizinho = float2(x, y);
                        float2 ponto = Hash22(g + vizinho);
                        ponto = 0.5 + 0.42 * sin(tempo + 6.2831 * ponto);
                        float2 diff = vizinho + ponto - f;
                        float d = length(diff);
                        distMin = min(distMin, d);
                    }
                }

                return saturate(distMin);
            }

            float PoeiraEstelar(float2 uv, float tempo)
            {
                float2 celula = floor(uv);
                float2 local = frac(uv);

                float sorteio = Hash21(celula + 17.31);
                if (sorteio < _DensidadeEstrelas)
                {
                    return 0.0;
                }

                float2 centro = 0.15 + 0.70 * Hash22(celula + 4.19);
                float dist = length(local - centro);
                float brilhoPonto = smoothstep(0.14, 0.0, dist);
                float pulso = 0.35 + 0.65 * sin(tempo * (_VelocidadeCintilacao + sorteio * 2.5) + sorteio * 6.2831);
                return brilhoPonto * pulso;
            }

            float AmostrarCachoeiraHD(float coordH, float coordY, float tempo, out float mascaraFade)
            {
                float2 uvOnda = float2(coordH * (_EscalaLarguraCachoeira * 0.45), coordY * (_EscalaAlturaCachoeira * 0.6) + tempo * (_VelocidadeCachoeira * 0.65));
                float distorcao = (Noise2D(uvOnda) - 0.5) * 0.45;

                float2 uvFio1 = float2((coordH + distorcao) * _EscalaLarguraCachoeira, coordY * _EscalaAlturaCachoeira + tempo * _VelocidadeCachoeira);
                float2 uvFio2 = float2((coordH - distorcao * 0.6) * (_EscalaLarguraCachoeira * 2.15) + 7.3, coordY * (_EscalaAlturaCachoeira * 1.55) + tempo * (_VelocidadeCachoeira * 1.45));
                float2 uvFioFino = float2(coordH * (_EscalaLarguraCachoeira * 4.2) + 19.1, coordY * (_EscalaAlturaCachoeira * 2.4) + tempo * (_VelocidadeCachoeira * 2.1));

                float r1 = pow(Ridged2D(uvFio1), _NitidezCachoeira);
                float r2 = pow(Ridged2D(uvFio2), _NitidezCachoeira + 0.8);
                float r3 = pow(Ridged2D(uvFioFino), _NitidezCachoeira + 1.5);

                mascaraFade = Noise2D(uvOnda);
                return saturate(r1 * 0.72 + r2 * 0.52 + r3 * 0.35);
            }

            float CalcularOndasPassos(float3 posWS)
            {
                float somaOndas = 0.0;

                for (int i = 0; i < 12; i++)
                {
                    float forca = _OndasEstradaForca[i];
                    if (forca <= 0.001) continue;

                    float idade = _TempoOndasEstrada - _OndasEstradaPosTempo[i].w;
                    float duracao = max(_DuracaoOndaPasso * lerp(0.85, 1.35, saturate(forca - 0.5)), 0.05);
                    if (idade < 0.0 || idade > duracao) continue;

                    float progresso = idade / duracao;
                    float3 diff = posWS - _OndasEstradaPosTempo[i].xyz;
                    float distY = abs(diff.y);
                    float mascaraY = 1.0 - smoothstep(_AlcanceVerticalOnda * 0.35, _AlcanceVerticalOnda, distY);
                    if (mascaraY <= 0.001) continue;

                    float distPlana = length(diff.xz);
                    float curvaExpansao = 1.0 - pow(1.0 - progresso, 2.3);
                    float raioAtual = lerp(0.10, _RaioMaxOndaPasso * clamp(forca, 0.55, 1.85), curvaExpansao);

                    float anelPrincipal = 1.0 - smoothstep(0.0, _EspessuraAnelOnda, abs(distPlana - raioAtual));
                    float anelSecundario = (1.0 - smoothstep(0.0, _EspessuraAnelOnda * 1.15, abs(distPlana - raioAtual * 0.62))) * 0.45;
                    float flashCentro = (1.0 - smoothstep(0.0, 0.55 * clamp(forca, 0.6, 1.5), distPlana)) * (1.0 - smoothstep(0.0, 0.32, progresso)) * 0.55;

                    float fadeTempo = (1.0 - progresso) * (1.0 - progresso);
                    somaOndas += (anelPrincipal + anelSecundario + flashCentro) * fadeTempo * mascaraY * forca;
                }

                return saturate(somaOndas);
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
                clip(_OpacidadeTrecho - 0.005h);

                float3 normalWS = normalize(IN.normalWS);

                clip(normalWS.y + 0.35);

                float tempo = _Time.y;

                float2 uvNebula = IN.positionWS.xz * (_EscalaFluxoTopo * 0.32) + float2(tempo * 0.08, -tempo * 0.12);
                float fatorNebula = smoothstep(0.25, 0.80, Noise2D(uvNebula)) * _MisturaEspiritual;

                float2 uvTopo1 = IN.positionWS.xz * _EscalaFluxoTopo + float2(tempo * _VelocidadeTopo * 0.25, tempo * _VelocidadeTopo * 0.65);
                float2 uvTopo2 = IN.positionWS.xz * (_EscalaFluxoTopo * 1.65) + float2(-tempo * _VelocidadeTopo * 0.38, tempo * _VelocidadeTopo * 0.32) + float2(11.3, 5.7);

                float c1 = VoronoiCaustic(uvTopo1, tempo * _VelocidadeTopo * 1.2);
                float c2 = VoronoiCaustic(uvTopo2, tempo * _VelocidadeTopo * 1.6);

                float filetesTopo = saturate(pow(c1, _NitidezTopo) * 0.72 + pow(c2, _NitidezTopo + 0.5) * 0.58);
                float ondasBase = Noise2D(uvTopo1 * 0.75) * 0.42;

                half3 corFluxoMisturada = lerp(_CorFluxoTopo.rgb, _CorEspiritualSecundaria.rgb, (half)fatorNebula);
                half3 corTopo = lerp(_CorTopoBase.rgb, corFluxoMisturada, saturate(ondasBase + filetesTopo));
                corTopo += corFluxoMisturada * (half)(filetesTopo * _BrilhoFios);

                float estrelas1 = PoeiraEstelar(IN.positionWS.xz * _EscalaEstrelas + float2(0.0, tempo * 0.08), tempo);
                float estrelas2 = PoeiraEstelar(IN.positionWS.xz * (_EscalaEstrelas * 1.65) + float2(31.7, -tempo * 0.05), tempo * 1.3);
                float brilhoEstrelas = saturate(estrelas1 + estrelas2 * 0.75);
                corTopo += lerp(_CorFluxoTopo.rgb, _CorEspiritualSecundaria.rgb, 0.35h) * (half)(brilhoEstrelas * _IntensidadeEstrelas);

                half alphaTopo = _OpacidadeTopo * lerp(0.72h, 1.0h, (half)saturate(ondasBase + filetesTopo + brilhoEstrelas * 0.5));

                float3 absN = pow(abs(normalWS), 4.0);
                float somaXZ = max(absN.x + absN.z, 0.0001);

                float fadeX;
                float fadeZ;
                float fiosX = AmostrarCachoeiraHD(IN.positionWS.z, IN.positionWS.y, tempo, fadeX);
                float fiosZ = AmostrarCachoeiraHD(IN.positionWS.x, IN.positionWS.y, tempo, fadeZ);

                float fiosLateral = (fiosX * absN.x + fiosZ * absN.z) / somaXZ;
                float ruidaoFade = (fadeX * absN.x + fadeZ * absN.z) / somaXZ;

                float alturaRef = lerp(IN.positionOS.y, IN.positionWS.y, step(0.5, _ModoFade));
                float alturaComRuido = alturaRef + (ruidaoFade - 0.5) * _IrregularidadeFade;
                float fadeVertical = smoothstep(_FimFade, _InicioFade, alturaComRuido);

                half3 corFiosMisturada = lerp(_CorCachoeiraFios.rgb, _CorEspiritualSecundaria.rgb, (half)(fatorNebula * 0.85));
                half3 corLateral = lerp(_CorCachoeiraBase.rgb, corFiosMisturada, fiosLateral);
                corLateral += corFiosMisturada * (half)(fiosLateral * _BrilhoFios * fadeVertical);
                half alphaLateral = _OpacidadeCachoeira * (half)fadeVertical * lerp(0.32h, 1.0h, (half)fiosLateral);

                float mascaraTopo = smoothstep(0.45, 0.78, normalWS.y);
                float mascaraQuina = smoothstep(0.15, 0.58, normalWS.y) * (1.0 - smoothstep(0.58, 0.92, normalWS.y));

                half3 corFinal = lerp(corLateral, corTopo, mascaraTopo);
                half alphaFinal = lerp(alphaLateral, alphaTopo, mascaraTopo);

                corFinal += corFluxoMisturada * (half)(mascaraQuina * _BrilhoQuina);

                float ondasPassos = CalcularOndasPassos(IN.positionWS);
                float mascaraOnda = lerp(0.35 * fadeVertical, 1.0, mascaraTopo);
                corFinal += _CorOndaPasso.rgb * (half)(ondasPassos * _IntensidadeOndaPasso * mascaraOnda);
                alphaFinal = saturate(alphaFinal + (half)(ondasPassos * 0.35 * mascaraOnda));

                float3 viewDirWS = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float fresnel = pow(1.0 - saturate(dot(normalWS, viewDirWS)), 2.8);
                corFinal += corFluxoMisturada * (half)(fresnel * _ForcaBordaFresnel) * lerp((half)fadeVertical, 1.0h, (half)mascaraTopo);

                corFinal *= _MultiplicadorBrilho;
                alphaFinal *= _OpacidadeTrecho;

                clip(alphaFinal - 0.01h);

                return half4(corFinal, saturate(alphaFinal));
            }
            ENDHLSL
        }
    }
}