// Las hojas de árboles y arbustos (D16b, texturas): láminas con una ramita dibujada (Superficies/ramas.png), sin lo
// que no es hoja. Se ven por los dos lados, dejan pasar algo de sol y se mecen apenas con el viento. El modelo
// (tools/blender/arboles.py) trae hacia dónde mira cada lámina y, en su color, cuánta luz le llega dentro de la copa.
Shader "MistakesLife/Hojas"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _MainTex ("Ramita", 2D) = "white" {}
        _Wind ("Viento, en metros", Range(0, 0.1)) = 0.025
    }

    SubShader
    {
        Tags { "Queue" = "AlphaTest" "RenderType" = "TransparentCutout" }
        Cull Off
        AlphaToMask On

        CGPROGRAM
        #pragma surface surf Hojas addshadow fullforwardshadows vertex:vert
        #pragma target 3.0

        sampler2D _MainTex;
        float4 _MainTex_TexelSize;
        fixed4 _Color;
        float _Wind;

        struct Input
        {
            float2 uv_MainTex;
            fixed4 color : COLOR;
        };

        // El viento: cada parte de la copa se mueve un poco distinto. Con "Menos movimiento" queda en cero (Surfaces.cs).
        void vert(inout appdata_full v)
        {
            float3 place = mul(unity_ObjectToWorld, v.vertex).xyz;
            float t = _Time.y;
            float3 sway = float3(sin(t * 1.1 + place.x * 0.6 + place.y * 0.8), 0.35 * sin(t * 1.7 + place.z * 1.3), cos(t * 0.9 + place.z * 0.7 + place.y * 0.5));
            v.vertex = mul(unity_WorldToObject, float4(place + (sway * _Wind), 1));
        }

        half4 LightingHojas(SurfaceOutput s, half3 lightDir, half atten)
        {
            half wrapped = saturate((dot(s.Normal, lightDir) + 0.35) / 1.35);
            half4 c;
            c.rgb = s.Albedo * _LightColor0.rgb * wrapped * lerp(0.35, 1, atten);
            c.a = s.Alpha;
            return c;
        }

        void surf(Input IN, inout SurfaceOutput o)
        {
            fixed4 leaf = tex2D(_MainTex, IN.uv_MainTex);
            o.Albedo = leaf.rgb * _Color.rgb * IN.color.rgb;
            // De lejos la imagen se achica y las hojas se adelgazan: se les devuelve el cuerpo.
            float2 pixels = IN.uv_MainTex * _MainTex_TexelSize.zw;
            float size = max(dot(ddx(pixels), ddx(pixels)), dot(ddy(pixels), ddy(pixels)));
            float alpha = leaf.a * (1 + max(0, 0.5 * log2(max(size, 1e-6))) * 0.25);
            alpha = saturate((alpha - 0.45) / max(fwidth(alpha), 0.0001) + 0.5);
            clip(alpha - 0.1);
            o.Alpha = alpha;
        }
        ENDCG
    }

    FallBack "Transparent/Cutout/Diffuse"
}
