// De qué está hecha cada cosa (D16b, texturas): pone la veta de la madera, la trama de la tela o el estuco del
// muro encima del color de cada material. Es la luz normal de Unity (Standard) con un dibujo fino agregado.
// El dibujo se proyecta desde el lado hacia donde mira cada cara, medido en metros: sirve para cualquier modelo,
// aunque no tenga coordenadas de textura, y cuesta dos lecturas de imagen. Lo pone Surfaces.cs.
Shader "MistakesLife/Superficie"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _MainTex ("Dibujo propio del modelo", 2D) = "white" {}
        _Glossiness ("Brillo", Range(0, 1)) = 0.3
        _Metallic ("Metal", Range(0, 1)) = 0
        _Detail ("Dibujo de la superficie (rojo y verde relieve, azul manchas)", 2D) = "gray" {}
        _Size ("Tamaño del dibujo en metros", Float) = 1
        _Stain ("Fuerza de las manchas", Range(0, 1)) = 0.2
        _Relief ("Fuerza del relieve", Range(0, 1)) = 0.5
        _Dirt ("Suciedad del pie del muro y chorreo de lluvia", Range(0, 1)) = 0
        _Floor ("Altura del suelo", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" }

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 3.0

        sampler2D _MainTex;
        sampler2D _Detail;
        fixed4 _Color;
        half _Glossiness;
        half _Metallic;
        float _Size;
        half _Stain;
        half _Relief;
        half _Dirt;
        float _Floor;

        struct Input
        {
            float2 uv_MainTex;
            float3 place;
            float3 side;
            float height;
        };

        // Dónde está el punto y hacia dónde mira, en metros y sin el giro del objeto: así el dibujo viaja con él.
        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float3 scale = float3(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m01_m11_m21), length(unity_ObjectToWorld._m02_m12_m22));
            o.place = v.vertex.xyz * scale;
            o.side = v.normal;
            o.height = mul(unity_ObjectToWorld, v.vertex).y - _Floor;
            // El relieve necesita saber hacia dónde corre el dibujo en cada cara.
            float3 a = abs(v.normal);
            float3 along = a.y > a.x && a.y > a.z ? float3(1, 0, 0) : a.x > a.z ? float3(0, 0, 1) : float3(1, 0, 0);
            float3 up = a.y > a.x && a.y > a.z ? float3(0, 0, 1) : float3(0, 1, 0);
            float3 tangent = normalize(along - (v.normal * dot(along, v.normal)));
            v.tangent = float4(tangent, dot(cross(v.normal, tangent), up) < 0 ? -1 : 1);
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float3 a = abs(IN.side);
            float2 at = a.y > a.x && a.y > a.z ? IN.place.xz : a.x > a.z ? IN.place.zy : IN.place.xy;
            fixed3 detail = tex2D(_Detail, at / _Size).rgb;
            fixed3 color = tex2D(_MainTex, IN.uv_MainTex).rgb * _Color.rgb;
            // El mismo dibujo mucho más grande, corrido y borroso: en un pasto o una calle larga no se nota que se repite.
            half wide = tex2Dbias(_Detail, float4((at.yx / (_Size * 6.3)) + 0.37, 0, 3)).b;
            half stain = ((detail.b - 0.5) + (wide - 0.5)) * 1.3;
            color *= 1 + (stain * _Stain);
            // Afuera, la lluvia y el polvo oscurecen el pie del muro y bajan en chorreos, más en unos lados que en otros.
            if (_Dirt > 0)
            {
                half drip = tex2Dbias(_Detail, float4(at.x / 2.7, at.y / 31, 0, 2)).b;
                half foot = saturate(1 - (IN.height / (0.35 + (wide * 0.9))));
                half dirt = (foot * foot * 0.9) + (saturate((drip - 0.5) * 3) * 0.35);
                color *= lerp(fixed3(1, 1, 1), fixed3(0.60, 0.55, 0.48), saturate(dirt * _Dirt * (1 - a.y)));
            }

            o.Albedo = saturate(color);
            o.Metallic = _Metallic;
            o.Smoothness = saturate(_Glossiness * (1 + (stain * 0.35)));
            half2 slope = ((detail.rg * 2) - 1) * _Relief;
            o.Normal = normalize(half3(slope, 1));
        }
        ENDCG
    }

    FallBack "Standard"
}
