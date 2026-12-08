#nullable enable

using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Los logos de las apps del celular (regla de Isaias del 07-12-2026: el nombre de una app solo va bajo
    /// su ícono en la pantalla del celular; dentro de la app, en sus avisos y correos se reconoce por el
    /// logo). Reglas comunes acordadas con el hilo de logos: cuadro redondeado del color de la app, símbolo
    /// centrado de trazo grueso que se lee a 28 puntos, se reconoce por la forma aunque se vea en gris y
    /// nada parecido a una marca real. Los símbolos se dibujaron en una caja de 100 y aquí van a la escala
    /// de los íconos (24): cada número es el del boceto por 0,24. Elegidos por Isaias el 07-12-2026:
    /// Mi Techo = C "techo y chimenea", Mudate = A "puerta y flecha"
    /// (https://claude.ai/artifact/RQTe6JJ6kMrraWWJ9zbiYL). Las apps que faltan se agregan aquí.
    /// </summary>
    public static class AppLogos
    {
        /// <summary>Trazo del símbolo: 9 de 100 en el boceto.</summary>
        private const float StrokeWidth = 2.16f;

        /// <summary>El símbolo de esa app ("mitecho", "mudate"), o null si todavía no tiene logo.</summary>
        public static VectorIcon? Draw(string appId)
        {
            switch (appId)
            {
                case "mitecho":
                    // Techo, chimenea y el suelo (boceto: M22 58 L50 32 L78 58 · M66 46 V28 · M30 74 H70).
                    return new VectorIcon()
                        .Stroke("M5.28 13.92L12 7.68L18.72 13.92", StrokeWidth)
                        .Stroke("M15.84 11.04V6.72", StrokeWidth)
                        .Stroke("M7.2 17.76H16.8", StrokeWidth);
                case "mudate":
                    // La puerta y la flecha que entra (boceto: rect 50,24 26x52 · M22 50 H42 M34 42 L42 50 L34 58).
                    return new VectorIcon()
                        .StrokeRect(12f, 5.76f, 6.24f, 12.48f, 0.48f, StrokeWidth)
                        .Stroke("M5.28 12H10.08", StrokeWidth)
                        .Stroke("M8.16 10.08L10.08 12L8.16 13.92", StrokeWidth);
                default:
                    return null;
            }
        }

        /// <summary>Si esa app ya tiene logo.</summary>
        public static bool Has(string appId) => Draw(appId) != null;
    }
}
