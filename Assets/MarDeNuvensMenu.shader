Shader "Custom/MarDeNuvensMenu"
{
    Properties
    {
        [Toggle(_MODO_NUVEM_3D)] _ModoNuvem3D ("Modo Nuvem 3D (Deformar Vertices)", Float) = 0
        [Enum(Off, 0, On, 1)] _ZWrite ("Escrever Profundidade (On para 3D)", Float) = 0

        [PerRendererData] _BaseColor ("Cor Tint (Dia/Noite)", Color) = (1, 1, 1, 1)
        _CorNuvemTopo ("Cor Topo das Nuvens", Color) = (1.0, 1.0, 1.0, 1.0)
        _CorNuvemSombra ("Cor Sombra das Nuvens", Color) = (0.72, 0.78, 0.88, 1.0)

        [Header(Formato e Movimento Horizontal)]
        _EscalaNuvens ("Escala das Nuvens", Float) = 0.045
        _VelocidadeX ("Velocidade Vento X", Float) = 0.14
        _VelocidadeZ ("Velocidade Vento Z", Float) = 0.02
        _ForcaDistorcao ("Distorcao Organica", Range(0.0, 1.5)) = 0.55

        [Header(Densidade e Cobertura)]
        _CorteNuvens ("Corte das Nuvens", Range(0.0, 0.9)) = 0.35
        _SuavidadeNuvens ("Suavidade das Bordas", Range(0.05, 0.8)) = 0.35
        _OpacidadeMinima ("Opacidade Minima (Base)", Range(0.0, 1.0)) = 0.92
        _OpacidadeMaxima ("Opacidade Maxima (Picos)", Range(0.0, 1.0)) = 1.0

        [Header(Ondulacao e Fade Externo Plano)]
        _AlturaOndas ("Altura Ondulacao Vertices", Float) = 0.45
        _InicioFadeBorda ("Inicio Fade Borda Plano", Range(0.1, 1.0)) = 0.65
        _FimFadeBorda ("Fim Fade Borda Plano", Range(0.2, 1.4)) = 1.0

        [Header(Deformacao e Luz Nuvem 3D)]
        _IntensidadeDeformacao3D ("Deformacao Vertices 3D", Range(0.0, 0.65)) = 0.28
        _EscalaDeformacao3D ("Escala Ruido 3D", Float) = 0.42
        _VelocidadeMorf3D ("Velocidade Mudanca Forma 3D", Float) = 0.35
        _SuavidadeLuz3D ("Suavidade Sombra 3D", Range(0.1, 1.0)) = 0.7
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

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite [_ZWrite]
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma shader_feature_local _MODO_NUVEM_3D

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float fogFactor : TEXCOORD2;
                float3 normalWS : TEXCOORD3;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _CorNuvemTopo;
                half4 _CorNuvemSombra;
                float _EscalaNuvens;
                float _VelocidadeX;
                float _VelocidadeZ;
                float _ForcaDistorcao;
                float _CorteNuvens;
                float _SuavidadeNuvens;
                half _OpacidadeMinima;
                half _OpacidadeMaxima;
                float _AlturaOndas;
                float _InicioFadeBorda;
                float _FimFadeBorda;
                float _IntensidadeDeformacao3D;
                float _EscalaDeformacao3D;
                float _VelocidadeMorf3D;
                float _SuavidadeLuz3D;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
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

            float FBM(float2 p)
            {
                float valor = 0.0;
                float amp = 0.5;
                float freq = 1.0;

                for (int i = 0; i < 4; i++)
                {
                    valor += amp * Noise2D(p * freq);
                    freq *= 2.03;
                    amp *= 0.5;
                }

                return saturate(valor * 1.066);
            }

            float Hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float Noise3D(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float n000 = Hash31(i + float3(0, 0, 0));
                float n100 = Hash31(i + float3(1, 0, 0));
                float n010 = Hash31(i + float3(0, 1, 0));
                float n110 = Hash31(i + float3(1, 1, 0));
                float n001 = Hash31(i + float3(0, 0, 1));
                float n101 = Hash31(i + float3(1, 0, 1));
                float n011 = Hash31(i + float3(0, 1, 1));
                float n111 = Hash31(i + float3(1, 1, 1));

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
                float amp = 0.55;
                float freq = 1.0;

                for (int i = 0; i < 3; i++)
                {
                    valor += amp * Noise3D(p * freq);
                    freq *= 2.07;
                    amp *= 0.48;
                }

                return saturate(valor);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float tempo = _Time.y;

                #if defined(_MODO_NUVEM_3D)
                    float3 posOS = IN.positionOS.xyz;
                    float3 normalOS = normalize(IN.normalOS);
                    float3 posWSRef = TransformObjectToWorld(posOS);
                    float3 desloc3D = float3(_VelocidadeX, 0.08, _VelocidadeZ) * (tempo * _VelocidadeMorf3D);
                    float ruidoVertice = FBM3D(posWSRef * _EscalaDeformacao3D + desloc3D);
                    posOS += normalOS * ((ruidoVertice - 0.5) * 2.0 * _IntensidadeDeformacao3D);

                    float3 posWS = TransformObjectToWorld(posOS);
                    OUT.normalWS = TransformObjectToWorldNormal(normalOS);
                #else
                    float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                    float onda = sin(posWS.x * 0.08 + tempo * (_VelocidadeX * 3.0)) * cos(posWS.z * 0.08 + tempo * 0.45);
                    posWS.y += onda * _AlturaOndas;
                    OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                #endif

                OUT.positionWS = posWS;
                OUT.positionHCS = TransformWorldToHClip(posWS);
                OUT.uv = IN.uv;
                OUT.fogFactor = ComputeFogFactor(OUT.positionHCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float tempo = _Time.y;
                float3 normalWS = normalize(IN.normalWS);
                Light luzPrincipal = GetMainLight();

                float ndl = dot(normalWS, luzPrincipal.direction) * 0.5 + 0.5;
                float luzSuave = smoothstep(1.0 - _SuavidadeLuz3D, 1.0, ndl);
                half3 ambiente = SampleSH(normalWS);
                half3 iluminacao = saturate(ambiente * 0.9 + luzPrincipal.color * (half)(0.35 + luzSuave * 0.65));

                #if defined(_MODO_NUVEM_3D)
                    float detalhe = FBM3D(IN.positionWS * (_EscalaDeformacao3D * 1.45) + float3(_VelocidadeX, 0.0, _VelocidadeZ) * (tempo * _VelocidadeMorf3D));
                    float misturaTopo = saturate(luzSuave * 0.72 + normalWS.y * 0.16 + detalhe * 0.22);

                    half3 corNuvem = lerp(_CorNuvemSombra.rgb, _CorNuvemTopo.rgb, (half)misturaTopo);
                    corNuvem *= iluminacao * _BaseColor.rgb;
                    corNuvem = MixFog(corNuvem, IN.fogFactor);

                    return half4(corNuvem, saturate(_OpacidadeMaxima));
                #else
                    float2 posBase = IN.positionWS.xz * _EscalaNuvens;
                    float2 deslocamento = float2(_VelocidadeX, _VelocidadeZ) * tempo;

                    float2 warp = float2(
                        FBM(posBase * 0.65 + deslocamento * 0.45 + float2(3.1, 7.4)),
                        FBM(posBase * 0.65 + deslocamento * 0.35 + float2(11.7, 2.3))
                    );

                    float camadaPrincipal = FBM(posBase + deslocamento + (warp - 0.5) * _ForcaDistorcao);
                    float camadaDetalhe = FBM(posBase * 1.9 + deslocamento * 1.35 + float2(19.3, 8.2));
                    float densidade = saturate(camadaPrincipal * 0.68 + camadaDetalhe * 0.32);

                    float mascara = smoothstep(_CorteNuvens, min(_CorteNuvens + _SuavidadeNuvens, 0.999), densidade);

                    half3 corNuvem = lerp(_CorNuvemSombra.rgb, _CorNuvemTopo.rgb, (half)smoothstep(0.22, 0.82, densidade));
                    corNuvem *= iluminacao * _BaseColor.rgb;
                    corNuvem = MixFog(corNuvem, IN.fogFactor);

                    float distCentro = length((IN.uv - 0.5) * 2.0);
                    float fadeBorda = 1.0 - smoothstep(_InicioFadeBorda, _FimFadeBorda, distCentro);

                    half alpha = lerp(_OpacidadeMinima, _OpacidadeMaxima, (half)mascara) * (half)fadeBorda;
                    clip(alpha - 0.01h);

                    return half4(corNuvem, saturate(alpha));
                #endif
            }
            ENDHLSL
        }
    }
}