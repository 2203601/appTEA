// Dibujo de interfaz o sprite con los colores del perfil: tiñe el fondo,
// cambia el color del dino y ajusta la intensidad. Las cuentas se hacen en los mismos valores que las imágenes (gamma).
Shader "appTEA/Apariencia"
{
    Properties
    {
        [PerRendererData] _MainTex ("Textura", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _Mezcla ("Mezcla del fondo", Float) = 0
        _Oscuro ("Oscuro", Vector) = (0,0,0,1)
        _Medio ("Medio", Vector) = (0.5,0.5,0.5,1)
        _Claro ("Claro", Vector) = (1,1,1,1)
        _TonoDino ("Tono del dino", Float) = -1
        _SatDino ("Saturacion del dino", Float) = 1
        _LuzDino ("Luz del dino", Float) = 1
        _Saturacion ("Saturacion", Float) = 1
        _Contraste ("Contraste", Float) = 1
        _Brillo ("Brillo", Float) = 1
        _Tinte ("Tinte lila", Float) = 0
        _Pintar ("Pintar de un color", Float) = 0
        _PintarColor ("Color", Vector) = (1, 1, 1, 1)
        _PintarReferencia ("Claridad de referencia", Float) = 0.6
        _Paisaje ("Pintar solo el marco", Float) = 0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }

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
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct entrada { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct salida { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 mundo : TEXCOORD1; };

            sampler2D _MainTex;
            float4 _MainTex_ST, _Color, _TextureSampleAdd, _ClipRect;
            float4 _Oscuro, _Medio, _Claro;
            float _Mezcla, _TonoDino, _SatDino, _LuzDino, _Saturacion, _Contraste, _Brillo, _Tinte, _Pintar, _PintarReferencia, _Paisaje;
            float4 _PintarColor;
            int _UIVertexColorAlwaysGammaSpace;

            salida vert(entrada v)
            {
                salida o;
                o.mundo = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                if (_UIVertexColorAlwaysGammaSpace && !IsGammaSpace()) v.color.rgb = UIGammaToLinear(v.color.rgb);
                o.color = v.color * _Color;
                return o;
            }

            float Canal(float p, float q, float t)
            {
                t = frac(t);
                if (t < 1.0 / 6.0) return p + (q - p) * 6.0 * t;
                if (t < 0.5) return q;
                if (t < 2.0 / 3.0) return p + (q - p) * (2.0 / 3.0 - t) * 6.0;
                return p;
            }

            // Cambia solo los azules del cuerpo y la melena; el contorno, los ojos y la panza quedan igual
            float3 ColorDino(float3 c)
            {
                float mayor = max(c.r, max(c.g, c.b));
                float menor = min(c.r, min(c.g, c.b));
                float d = mayor - menor;
                float l = (mayor + menor) * 0.5;
                if (d < 0.001 || l <= 0.17) return c;
                float h = mayor == c.r ? (c.g - c.b) / d : (mayor == c.g ? 2.0 + (c.b - c.r) / d : 4.0 + (c.r - c.g) / d);
                h = frac(h / 6.0);
                if (h < 0.48 || h > 0.70) return c;
                float s = d / max(0.001, 1.0 - abs(2.0 * l - 1.0));
                s = saturate(s * _SatDino);
                l = saturate(l * _LuzDino);
                float q = l < 0.5 ? l * (1.0 + s) : l + s - l * s;
                float p = 2.0 * l - q;
                return float3(Canal(p, q, _TonoDino + 1.0 / 3.0), Canal(p, q, _TonoDino), Canal(p, q, _TonoDino - 1.0 / 3.0));
            }

            fixed4 frag(salida i) : SV_Target
            {
                float4 color = (tex2D(_MainTex, i.uv) + _TextureSampleAdd) * i.color;
                float3 c = color.rgb;
                if (!IsGammaSpace()) c = LinearToGammaSpace(c);

                if (_Mezcla > 0)
                {
                    float gris = dot(c, float3(0.299, 0.587, 0.114));
                    float3 tono = gris < 0.5 ? lerp(_Oscuro.rgb, _Medio.rgb, gris * 2.0)
                                               : lerp(_Medio.rgb, _Claro.rgb, gris * 2.0 - 1.0);
                    c = lerp(c, tono, _Mezcla);
                }

                // Cambiar el color conservando las sombras y el borde: la claridad del dibujo modula el color nuevo.
                // Acá "c" ya está en gamma (ver arriba), así que las cuentas salen como se ven los colores.
                if (_Pintar > 0)
                {
                    float claridad = dot(c, float3(0.299, 0.587, 0.114));
                    float viveza = max(c.r, max(c.g, c.b)) - min(c.r, min(c.g, c.b));
                    // En un paisaje solo cambia el marco (gris y no muy claro); el cielo y lo demás quedan como están
                    if (_Paisaje <= 0 || (claridad <= 0.72 && viveza <= 0.02))
                    {
                        // Al aclarar se va hacia el blanco: si solo se multiplicara, los azules virarían a turquesa
                        float veces = claridad / _PintarReferencia;
                        c = veces <= 1 ? _PintarColor.rgb * veces
                                       : lerp(_PintarColor.rgb, float3(1, 1, 1), saturate((veces - 1) * 1.5));
                    }
                }

                if (_TonoDino >= 0) c = ColorDino(c);

                c = lerp(dot(c, float3(0.299, 0.587, 0.114)).xxx, c, _Saturacion);
                c = (c - 0.6) * _Contraste + 0.6;
                c = saturate(c * _Brillo);
                c = lerp(c, float3(0.945, 0.894, 0.992), _Tinte);

                if (!IsGammaSpace()) c = GammaToLinearSpace(c);
                color.rgb = c;

                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(i.mundo.xy, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif
                color.rgb *= color.a;
                return color;
            }
            ENDCG
        }
    }
}
