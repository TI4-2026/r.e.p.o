// Desenha o halo do UIGlow: soma luz (blend aditivo) usando duas texturas borradas
// (_MainTex = glow curto, _BloomTex = bloom largo). Funciona em Built-in e URP.
Shader "UI/GlowAdditive"
{
    Properties
    {
        [PerRendererData] _MainTex ("Glow (curto)", 2D) = "black" {}
        _BloomTex ("Bloom (largo)", 2D) = "black" {}
        [HDR] _GlowColor ("Cor", Color) = (0.25, 0.95, 1, 1)
        _Intensity ("Intensidade do glow", Float) = 1.5
        _BloomIntensity ("Intensidade do bloom", Float) = 0.5
        _Falloff ("Falloff", Float) = 1
        _WhiteHot ("Branco no centro", Float) = 0.35

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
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
        Blend One One, Zero One
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            sampler2D _BloomTex;
            float4 _ClipRect;
            half4 _GlowColor;
            half _Intensity;
            half _BloomIntensity;
            half _Falloff;
            half _WhiteHot;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.worldPosition = v.vertex;
                OUT.vertex = UnityObjectToClipPos(OUT.worldPosition);
                OUT.texcoord = v.texcoord;
                OUT.color = v.color;
                return OUT;
            }

            half4 frag(v2f IN) : SV_Target
            {
                half tight = saturate(tex2D(_MainTex, IN.texcoord).a);
                half wide = saturate(tex2D(_BloomTex, IN.texcoord).a);

                tight = pow(tight, _Falloff);
                wide = pow(wide, _Falloff);

                // IN.color.a vem do CanvasGroup / alpha do alvo (fade do menu)
                half fade = IN.color.a;

                #ifdef UNITY_UI_CLIP_RECT
                fade *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                // Energia total de luz (como o Bloom Intensity do Volume).
                half x = tight * _Intensity + wide * _BloomIntensity;

                // Curva de exposição: intensidades altas ficam luminosas em vez de chapar em 1.
                half t = 1.0h - exp(-x);

                // Super-exposição: onde a energia passa de 1, o centro "estoura" para branco.
                half hot = saturate((x - 1.0h) * _WhiteHot);

                half3 rgb = lerp(_GlowColor.rgb * t, half3(t, t, t), hot);
                rgb *= IN.color.rgb * fade;
                return half4(rgb, 0);
            }
            ENDCG
        }
    }
}
