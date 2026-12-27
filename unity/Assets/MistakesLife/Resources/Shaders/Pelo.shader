// El pelo, la barba, las cejas y las pestañas de la gente (D16b-3): cintas con hebras dibujadas. Entre las hebras se
// ve lo que hay detrás, el borde sale suave (con el antialias del teléfono) y se ven por los dos lados.
// El color de cada persona se multiplica por el dibujo de las hebras.
Shader "MistakesLife/Pelo"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _MainTex ("Hebras", 2D) = "white" {}
        _Shine ("Brillo", Range(0, 1)) = 0.22
        _Fine ("Hebras finas (cejas y pestañas)", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "Queue" = "AlphaTest" "RenderType" = "TransparentCutout" }
        Cull Off
        AlphaToMask On

        CGPROGRAM
        #pragma surface surf Hebras addshadow fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex;
        float4 _MainTex_TexelSize;
        fixed4 _Color;
        half _Shine;
        half _Fine;

        struct Input
        {
            float2 uv_MainTex;
        };

        // Luz envolvente (el pelo deja pasar algo de luz) y un brillo ancho y suave.
        half4 LightingHebras(SurfaceOutput s, half3 lightDir, half3 viewDir, half atten)
        {
            half wrapped = saturate((dot(s.Normal, lightDir) + 0.35) / 1.35);
            half shine = pow(saturate(dot(s.Normal, normalize(lightDir + viewDir))), 18) * s.Specular;
            half4 c;
            c.rgb = (s.Albedo * wrapped + shine * (0.25 + s.Albedo)) * _LightColor0.rgb * atten;
            c.a = s.Alpha;
            return c;
        }

        void surf(Input IN, inout SurfaceOutput o)
        {
            fixed4 hebras = tex2D(_MainTex, IN.uv_MainTex);
            o.Albedo = hebras.rgb * _Color.rgb;
            // De lejos la imagen se achica y las hebras se pierden: se les devuelve el cuerpo.
            float2 pixels = IN.uv_MainTex * _MainTex_TexelSize.zw;
            float size = max(dot(ddx(pixels), ddx(pixels)), dot(ddy(pixels), ddy(pixels)));
            float alpha = hebras.a * (1 + max(0, 0.5 * log2(max(size, 1e-6))) * 0.25);
            alpha = saturate((alpha - 0.4) / max(fwidth(alpha), 0.0001) + 0.5);
            // Las cejas y pestañas al revés: de lejos se aclaran, para que no parezcan pintadas con lápiz.
            alpha = lerp(alpha, hebras.a, _Fine);
            clip(alpha - lerp(0.05, 0.2, _Fine));
            o.Alpha = alpha;
            o.Specular = _Shine * hebras.r;
        }
        ENDCG
    }

    FallBack "Transparent/Cutout/Diffuse"
}
