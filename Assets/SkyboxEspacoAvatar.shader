Shader "Custom/SkyboxEspacoAvatar"
{
    Properties
    {
        [Header(Cores do Vazio Espacial)]
        _CorTopo("Cor do Topo (Espaco Profundo)", Color) = (0.015, 0.015, 0.04, 1)
        _CorHorizonte("Cor do Horizonte", Color) = (0.04, 0.05, 0.12, 1)
        _CorAbismo("Cor de Baixo (Abismo)", Color) = (0.01, 0.03, 0.06, 1)

        [Header(Nebulosas)]
        [HDR] _CorNebulosa1("Cor Nebulosa Roxa", Color) = (0.28, 0.08, 0.45, 1)
        [HDR] _CorNebulosa2("Cor Nebulosa Ciano", Color) = (0.04, 0.42, 0.48, 1)
        _EscalaNebulosa("Escala da Nebulosa", Range(1.0, 8.0)) = 2.8
        _IntensidadeNebulosa("Intensidade da Nebulosa", Range(0.0, 2.5)) = 0.95
        _VelocidadeNebulosa("Velocidade de Movimento", Range(0.0, 0.5)) = 0.03

        [Header(Estrelas)]
        _DensidadeEstrelas("Densidade das Estrelas", Range(20.0, 140.0)) = 75.0
        _QuantidadeEstrelas("Filtro de Quantidade (Menor = Mais)", Range(0.6, 0.98)) = 0.86
        _BrilhoEstrelas("Brilho das Estrelas", Range(0.2, 4.0)) = 1.8
        _ForcaPiscar("Intensidade do Piscar", Range(0.0, 1.0)) = 0.45
        _RotacaoCeu("Rotacao Inicial (Graus)", Range(0.0, 360.0)) = 0.0
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dir        : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _CorTopo;
                half4 _CorHorizonte;
                half4 _CorAbismo;
                half4 _CorNebulosa1;
                half4 _CorNebulosa2;
                float _EscalaNebulosa;
                float _IntensidadeNebulosa;
                float _VelocidadeNebulosa;
                float _DensidadeEstrelas;
                float _QuantidadeEstrelas;
                float _BrilhoEstrelas;
                float _ForcaPiscar;
                float _RotacaoCeu;
            CBUFFER_END

            float Hash31(float3 p3)
            {
                p3 = frac(p3 * 0.1031);
                p3 += dot(p3, p3.zyx + 31.32);
                return frac((p3.x + p3.y) * p3.z);
            }

            float3 Hash33(float3 p3)
            {
                p3 = frac(p3 * float3(0.1031, 0.1030, 0.0973));
                p3 += dot(p3, p3.yxz + 33.33);
                return frac((p3.xxy + p3.yxx) * p3.zyx);
            }

            float Noise3D(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float n000 = Hash31(i + float3(0.0, 0.0, 0.0));
                float n100 = Hash31(i + float3(1.0, 0.0, 0.0));
                float n010 = Hash31(i + float3(0.0, 1.0, 0.0));
                float n110 = Hash31(i + float3(1.0, 1.0, 0.0));
                float n001 = Hash31(i + float3(0.0, 0.0, 1.0));
                float n101 = Hash31(i + float3(1.0, 0.0, 1.0));
                float n011 = Hash31(i + float3(0.0, 1.0, 1.0));
                float n111 = Hash31(i + float3(1.0, 1.0, 1.0));

                float nx00 = lerp(n000, n100, f.x);
                float nx10 = lerp(n010, n110, f.x);
                float nx01 = lerp(n001, n101, f.x);
                float nx11 = lerp(n011, n111, f.x);

                float nxy0 = lerp(nx00, nx10, f.y);
                float nxy1 = lerp(nx01, nx11, f.y);

                return lerp(nxy0, nxy1, f.z);
            }

            float FBM3D(float3 p)
            {
                float valor = 0.0;
                float amplitude = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    valor += amplitude * Noise3D(p);
                    p = p * 2.05 + float3(1.7, 9.2, 4.3);
                    amplitude *= 0.5;
                }
                return valor;
            }

            float3 RotacionarY(float3 v, float radianos)
            {
                float s, c;
                sincos(radianos, s, c);
                return float3(v.x * c - v.z * s, v.y, v.x * s + v.z * c);
            }

            float CamadaEstrelas(float3 dir, float escala, float limiar, float brilhoBase, float piscar)
            {
                float3 p = dir * escala;
                float3 id = floor(p);
                float3 gv = frac(p) - 0.5;
                float3 rnd = Hash33(id);

                if (rnd.x < limiar) return 0.0;

                float3 offset = (rnd - 0.5) * 0.52;
                float d = length(gv - offset);
                float tamanho = lerp(0.035, 0.11, rnd.y);
                float ponto = smoothstep(tamanho, 0.0, d);
                float pulso = lerp(1.0, 0.55 + 0.45 * sin(_Time.y * (1.2 + rnd.z * 3.0) + rnd.x * 62.83), piscar);

                return ponto * ponto * brilhoBase * pulso;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.dir = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 dir = normalize(IN.dir);
                float angulo = radians(_RotacaoCeu) + _Time.y * _VelocidadeNebulosa * 0.35;
                float3 dirRot = RotacionarY(dir, angulo);

                half3 corBase = dir.y >= 0.0
                    ? lerp(_CorHorizonte.rgb, _CorTopo.rgb, pow(saturate(dir.y), 0.65))
                    : lerp(_CorHorizonte.rgb, _CorAbismo.rgb, pow(saturate(-dir.y), 0.75));

                float3 q = dirRot * _EscalaNebulosa;
                float distorcao = FBM3D(q + float3(0.0, _Time.y * _VelocidadeNebulosa, 0.0));
                float nuvemRoxa = FBM3D(q + distorcao * 1.45);
                float nuvemCiano = FBM3D(q * 1.55 - distorcao * 1.15 + float3(3.4, 1.8, 5.1));

                float mascaraRoxa = smoothstep(0.42, 0.82, nuvemRoxa);
                float mascaraCiano = smoothstep(0.48, 0.85, nuvemCiano);

                half3 nebulosa = (_CorNebulosa1.rgb * mascaraRoxa + _CorNebulosa2.rgb * mascaraCiano) * _IntensidadeNebulosa;

                float estrelasPequenas = CamadaEstrelas(dirRot, _DensidadeEstrelas, _QuantidadeEstrelas, _BrilhoEstrelas, _ForcaPiscar);
                float estrelasGrandes = CamadaEstrelas(dirRot + float3(0.37, 0.19, 0.71), _DensidadeEstrelas * 0.52, min(0.985, _QuantidadeEstrelas + 0.08), _BrilhoEstrelas * 1.45, _ForcaPiscar);

                half3 corEstrelas = half3(0.88, 0.96, 1.0) * (estrelasPequenas + estrelasGrandes);
                half3 corFinal = corBase + nebulosa + corEstrelas;

                return half4(corFinal, 1.0);
            }
            ENDHLSL
        }
    }
}