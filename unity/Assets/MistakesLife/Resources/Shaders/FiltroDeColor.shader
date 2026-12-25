// Filtros para daltonismo de toda la pantalla (Configuración, Ver mejor, idea 35). Lo usa ScreenFilter.cs
// en una capa encima de todo: toma lo ya dibujado (GrabPass) y corrige sus colores.
//
// _Mode 1 rojo-verde y 2 azul-amarillo: método "daltonize" (Fidaner, Lin y Ozguven). Se simula cómo lo ve
// una persona con ese daltonismo (espacio LMS de Viénot, Brettel y Mollon, 1999), se mide lo que pierde
// (el error) y ese error se suma a los canales que sí distingue.
// _Mode 3 sin color: todo en grises (luminancia Rec. 601).
Shader "MistakesLife/FiltroDeColor"
{
    Properties
    {
        [PerRendererData] _MainTex ("Textura", 2D) = "white" {}
        _Mode ("Filtro", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Overlay"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always

        GrabPass { }

        Pass
        {
            Blend Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 grab : TEXCOORD0;
            };

            sampler2D _GrabTexture;
            float _Mode;

            static const float3x3 RgbToLms = float3x3(
                17.8824, 43.5161, 4.11935,
                3.45565, 27.1554, 3.86714,
                0.0299566, 0.184309, 1.46709);

            static const float3x3 LmsToRgb = float3x3(
                0.0809444479, -0.130504409, 0.116721066,
                -0.0102485335, 0.0540193266, -0.113614708,
                -0.000365296938, -0.00412161469, 0.693511405);

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.grab = ComputeGrabScreenPos(o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 color = tex2Dproj(_GrabTexture, i.grab).rgb;
                if (_Mode > 2.5)
                {
                    float gray = dot(color, float3(0.299, 0.587, 0.114));
                    return fixed4(gray, gray, gray, 1);
                }

                float3 lms = mul(RgbToLms, color);
                float3 seen;
                float3 shift;
                if (_Mode < 1.5)
                {
                    // Rojo-verde (deuteranopía): el cono M se arma con L y S.
                    seen = float3(lms.x, 0.494207 * lms.x + 1.24827 * lms.z, lms.z);
                    float3 lost = color - mul(LmsToRgb, seen);
                    shift = float3(0, 0.7 * lost.r + lost.g, 0.7 * lost.r + lost.b);
                }
                else
                {
                    // Azul-amarillo (tritanopía): el cono S se arma con L y M.
                    seen = float3(lms.x, lms.y, -0.395913 * lms.x + 0.801109 * lms.y);
                    float3 lost = color - mul(LmsToRgb, seen);
                    shift = float3(0.7 * lost.b, 0.7 * lost.b, 0);
                }

                return fixed4(saturate(color + shift), 1);
            }
            ENDCG
        }
    }
}
