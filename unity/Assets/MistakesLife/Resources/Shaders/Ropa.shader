// La polera y el pantalón de la gente (D16b-4): los pliegues y las costuras de cada prenda (la imagen de relieve la
// hace tools/blender/ropa.py) y, de cerca, el tejido. La tela es mate y su pelusa aclara apenas los bordes.
// Usa las coordenadas de la prenda, no el lugar: así el dibujo se mueve con el cuerpo. Lo pone PersonBuilder.cs.
Shader "MistakesLife/Ropa"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _MainTex ("Prenda en gris claro", 2D) = "white" {}
        _Folds ("Pliegues (rojo y verde)", 2D) = "gray" {}
        _Weave ("Tejido (rojo y verde relieve, azul manchas)", 2D) = "gray" {}
        _Threads ("Veces que se repite el tejido en la prenda", Float) = 14
        _Glossiness ("Brillo", Range(0, 1)) = 0.12
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" }

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex;
        sampler2D _Folds;
        sampler2D _Weave;
        fixed4 _Color;
        half _Threads;
        half _Glossiness;

        struct Input
        {
            float2 uv_MainTex;
            float3 viewDir;
        };

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            half2 folds = (tex2D(_Folds, IN.uv_MainTex).rg * 2) - 1;
            fixed3 weave = tex2D(_Weave, IN.uv_MainTex * _Threads).rgb;
            half3 normal = normalize(half3(folds + (((weave.rg * 2) - 1) * 0.12), 1));
            half edge = 1 - saturate(dot(normalize(IN.viewDir), normal));
            fixed3 color = tex2D(_MainTex, IN.uv_MainTex).rgb * _Color.rgb;
            o.Albedo = saturate(color * (1 + ((weave.b - 0.5) * 0.16) + (edge * edge * edge * 0.22)));
            o.Normal = normal;
            o.Metallic = 0;
            o.Smoothness = _Glossiness;
        }
        ENDCG
    }

    FallBack "Standard"
}
