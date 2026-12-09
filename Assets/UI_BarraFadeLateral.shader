Shader "Custom/UI_BarraFadeLateral"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite Texture", 2D) = "white" {}
        _Color("Tint", Color) = (1, 1, 1, 1)
        _LarguraFadeLateral("Largura Fade Lateral", Range(0.01, 0.49)) = 0.22
        _LarguraFadeVertical("Largura Fade Vertical", Range(0.0, 0.4)) = 0.08
        _SuavidadeFade("Suavidade do Fade", Range(0.5, 3.0)) = 1.2

        [HideInInspector] _StencilComp("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float _LarguraFadeLateral;
            float _LarguraFadeVertical;
            float _SuavidadeFade;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.texcoord = IN.texcoord;
                OUT.color = IN.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                fixed4 cor = tex2D(_MainTex, IN.texcoord) * IN.color;

                float larguraLat = max(0.001, _LarguraFadeLateral);
                float fadeEsq = smoothstep(0.0, larguraLat, IN.texcoord.x);
                float fadeDir = smoothstep(0.0, larguraLat, 1.0 - IN.texcoord.x);
                float mascaraLateral = pow(fadeEsq * fadeDir, _SuavidadeFade);

                float mascaraVertical = 1.0;
                if (_LarguraFadeVertical > 0.001)
                {
                    float fadeBaixo = smoothstep(0.0, _LarguraFadeVertical, IN.texcoord.y);
                    float fadeCima = smoothstep(0.0, _LarguraFadeVertical, 1.0 - IN.texcoord.y);
                    mascaraVertical = fadeBaixo * fadeCima;
                }

                cor.a *= mascaraLateral * mascaraVertical;
                return cor;
            }
            ENDCG
        }
    }
}