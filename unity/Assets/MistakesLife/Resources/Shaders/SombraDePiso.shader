// La sombra suave que queda en el piso justo donde se apoya un mueble o una persona (D16b-3): sin ella
// las cosas parecen flotar. Oscurece lo ya dibujado y se apaga hacia los bordes. No usa luces ni
// texturas: cuesta muy poco en un teléfono. Lo usa GroundShadow.cs, que lo carga desde Resources.
Shader "MistakesLife/SombraDePiso"
{
    Properties
    {
        _Strength ("Fuerza", Range(0, 1)) = 0.35
        _Soft ("Borde suave", Range(0.05, 1)) = 0.5
    }

    SubShader
    {
        // Después del piso y los muebles, y antes de lo transparente: los pies y las patas la tapan.
        Tags { "Queue"="AlphaTest+50" "IgnoreProjector"="True" "RenderType"="Transparent" }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Lighting Off
            Offset -1, -1

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"

            half _Strength;
            half _Soft;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                half2 uv : TEXCOORD0;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv * 2 - 1;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // Distancia al borde de un rectángulo de esquinas redondas: 0 al centro, 1 en el borde.
                half2 q = max(abs(i.uv) - (1 - _Soft), 0) / _Soft;
                half t = saturate(1 - length(q));
                return fixed4(0.05, 0.04, 0.05, _Strength * t * t * (3 - 2 * t));
            }
            ENDCG
        }
    }
}
