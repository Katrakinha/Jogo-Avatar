Shader "Custom/LegoMecabricks"
{
    Properties
    {
        [MainColor] _BaseColor("Cor do Plastico (Fundo)", Color) = (1, 0.8, 0.6, 1)
        [MainTexture] _BaseMap("Estampa PNG (Adesivo)", 2D) = "black" {}

        [Header(Acabamento de Plastico ABS)]
        _Smoothness("Brilho do Plastico", Range(0, 1)) = 0.78
        _StickerSmoothness("Brilho da Estampa", Range(0, 1)) = 0.55
        _Metallic("Metalico (Acessorios e Armaduras)", Range(0, 1)) = 0.0
        _ClearCoatMask("Verniz de Plastico (Clear Coat)", Range(0, 1)) = 0.75
        _ClearCoatSmoothness("Polimento do Verniz", Range(0, 1)) = 0.92

        [Header(Reflexo de Borda Opcional)]
        [HDR] _RimColor("Cor do Brilho de Borda", Color) = (0.4, 0.85, 1.0, 1.0)
        _RimStrength("Forca do Brilho de Borda", Range(0, 1)) = 0.0
        _RimPower("Foco do Brilho de Borda", Range(1, 8)) = 4.0

        [Header(Mapeamento UV Mecabricks)]
        [IntRange] _UVChannel("Canal UV (Teste de 0 a 3)", Range(0, 3)) = 0
        [Toggle] _FlipY("Inverter Vertical (Y)", Float) = 0
        [Toggle] _FlipX("Inverter Horizontal (X)", Float) = 0
        [Toggle] _ClipUV("Cortar Bordas (Modo Clip)", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            float4 _BaseMap_ST;
            half _Smoothness;
            half _StickerSmoothness;
            half _Metallic;
            half _ClearCoatMask;
            half _ClearCoatSmoothness;
            half4 _RimColor;
            half _RimStrength;
            half _RimPower;
            float _UVChannel;
            float _FlipY;
            float _FlipX;
            float _ClipUV;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            #define _CLEARCOAT

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv0        : TEXCOORD0;
                float2 uv1        : TEXCOORD1;
                float2 uv2        : TEXCOORD2;
                float2 uv3        : TEXCOORD3;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS    : TEXCOORD0;
                float3 positionWS  : TEXCOORD1;
                float2 uv          : TEXCOORD2;
                half   fogFactor   : TEXCOORD3;
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                float4 shadowCoord : TEXCOORD4;
                #endif
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);

                OUT.positionHCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);

                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                OUT.shadowCoord = GetShadowCoord(posInputs);
                #endif

                float2 chosenUV = IN.uv0;
                if (_UVChannel > 0.5 && _UVChannel < 1.5) chosenUV = IN.uv1;
                else if (_UVChannel >= 1.5 && _UVChannel < 2.5) chosenUV = IN.uv2;
                else if (_UVChannel >= 2.5) chosenUV = IN.uv3;

                if (_FlipX > 0.5) chosenUV.x = 1.0 - chosenUV.x;
                if (_FlipY > 0.5) chosenUV.y = 1.0 - chosenUV.y;

                OUT.uv = TRANSFORM_TEX(chosenUV, _BaseMap);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 adesivo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);

                half dentroDoQuadrado = 1.0;
                if (_ClipUV > 0.5)
                {
                    dentroDoQuadrado = step(0.002, IN.uv.x) * step(IN.uv.x, 0.998) *
                                       step(0.002, IN.uv.y) * step(IN.uv.y, 0.998);
                }

                half mascara = smoothstep(0.05, 0.95, adesivo.a) * dentroDoQuadrado;
                half3 corAlvo = lerp(_BaseColor.rgb, adesivo.rgb, mascara);
                half smoothnessFinal = lerp(_Smoothness, _StickerSmoothness, mascara);

                half3 normalWS = NormalizeNormalPerPixel(IN.normalWS);
                half3 viewDirWS = GetWorldSpaceNormalizeViewDir(IN.positionWS);

                InputData inputData = (InputData)0;
                inputData.positionWS = IN.positionWS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = viewDirWS;
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                inputData.shadowCoord = IN.shadowCoord;
                #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                inputData.shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                #else
                inputData.shadowCoord = float4(0.0, 0.0, 0.0, 0.0);
                #endif
                inputData.fogCoord = IN.fogFactor;
                inputData.vertexLighting = VertexLighting(IN.positionWS, normalWS);
                inputData.bakedGI = SampleSH(normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(IN.positionHCS);
                inputData.shadowMask = half4(1.0, 1.0, 1.0, 1.0);

                half fresnelRim = pow(1.0 - saturate(dot(normalWS, viewDirWS)), _RimPower);
                half3 rimEmission = _RimColor.rgb * (fresnelRim * _RimStrength);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = corAlvo;
                surfaceData.metallic = _Metallic;
                surfaceData.specular = half3(0.0, 0.0, 0.0);
                surfaceData.smoothness = smoothnessFinal;
                surfaceData.normalTS = half3(0.0, 0.0, 1.0);
                surfaceData.occlusion = 1.0;
                surfaceData.emission = rimEmission;
                surfaceData.alpha = 1.0;
                surfaceData.clearCoatMask = _ClearCoatMask;
                surfaceData.clearCoatSmoothness = _ClearCoatSmoothness;

                half4 corFinal = UniversalFragmentPBR(inputData, surfaceData);
                corFinal.rgb = MixFog(corFinal.rgb, inputData.fogCoord);
                return corFinal;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings ShadowVert(Attributes IN)
            {
                Varyings OUT;
                float3 positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(IN.normalOS);

                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                float3 lightDirectionWS = _LightDirection;
                #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif

                OUT.positionCS = positionCS;
                return OUT;
            }

            half4 ShadowFrag(Varyings IN) : SV_Target
            {
                return 0;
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
            #pragma vertex DepthVert
            #pragma fragment DepthFrag

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings DepthVert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                return OUT;
            }

            half DepthFrag(Varyings IN) : SV_Target
            {
                return IN.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On

            HLSLPROGRAM
            #pragma vertex DepthNormalsVert
            #pragma fragment DepthNormalsFrag

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
            };

            Varyings DepthNormalsVert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            half4 DepthNormalsFrag(Varyings IN) : SV_Target
            {
                return half4(NormalizeNormalPerPixel(IN.normalWS), 0.0);
            }
            ENDHLSL
        }
    }
}