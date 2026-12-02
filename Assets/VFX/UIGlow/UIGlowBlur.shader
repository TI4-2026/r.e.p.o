// Shader auxiliar do UIGlow (nao aparece no menu de materiais).
// Pass 0: copia o alpha do sprite/textura para um RenderTexture maior (com margem transparente).
// Pass 1: blur gaussiano de 9 taps numa direcao (chamado 2x por iteracao: horizontal e vertical).
Shader "Hidden/UIGlow/Blur"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always
        Blend Off

        // ---------- Pass 0: silhueta com margem ----------
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _SrcRect; // xy = uv minimo na textura de origem, zw = tamanho em uv
            float4 _DstRect; // xy = uv minimo do elemento no RT, zw = tamanho em uv

            half4 frag(v2f_img i) : SV_Target
            {
                float2 t = (i.uv - _DstRect.xy) / _DstRect.zw;
                float inside = step(0.0, t.x) * step(t.x, 1.0) * step(0.0, t.y) * step(t.y, 1.0);
                float2 suv = _SrcRect.xy + saturate(t) * _SrcRect.zw;
                half a = tex2D(_MainTex, suv).a * inside;
                return half4(0, 0, 0, a);
            }
            ENDCG
        }

        // ---------- Pass 1: blur gaussiano 1D ----------
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Dir; // xy = passo em uv (ja dividido pelo tamanho do RT)

            half4 frag(v2f_img i) : SV_Target
            {
                half sum = 0;
                half wsum = 0;

                [unroll]
                for (int k = -4; k <= 4; k++)
                {
                    half x = k * 0.5h;
                    half w = exp(-0.5h * x * x); // sigma = 2 passos
                    sum += tex2D(_MainTex, i.uv + _Dir.xy * k).a * w;
                    wsum += w;
                }

                return half4(0, 0, 0, sum / wsum);
            }
            ENDCG
        }
    }
}
