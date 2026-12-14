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
    /// (https://claude.ai/artifact/RQTe6JJ6kMrraWWJ9zbiYL) y el resto de las apps y los seis bancos
    /// (https://claude.ai/artifact/Ae1z5AVNfVcT5Ax3xi1W5i; los dibujos en viewBox 100 están en
    /// /bocetos/logos-apps/sym.py de los archivos del proyecto). Cada app tiene un solo logo fijo.
    /// </summary>
    public static class AppLogos
    {
        /// <summary>Trazo del símbolo: 9 de 100 en el boceto.</summary>
        private const float StrokeWidth = 2.16f;

        /// <summary>
        /// El símbolo de esa app ("mensajito", "vacante", "mitecho") o de ese banco (su id,
        /// "banco.chile.tapp"), o null si todavía no tiene logo.
        /// </summary>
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
                case "correo":
                    // Correo A "sobre con carta nueva".
                    return new VectorIcon()
                        .StrokeRect(4.8f, 7.2f, 14.4f, 10.08f, 1.2f, 1.68f)
                        .Stroke("M5.28 7.92L12 12.96L18.72 7.92", 1.68f)
                        .FillCircle(18.72f, 6.72f, 1.92f);
                case "llamadas":
                    // Llamadas A "auricular".
                    return new VectorIcon()
                        .Fill("M7.44 4.8c-1.44 0 -2.64 1.44 -2.4 2.88c0.72 5.28 5.52 10.08 10.8 11.04c1.44 0.24 3.12 -0.96 3.12 -2.4v-1.92l-3.6 -1.44l-1.92 1.92c-2.16 -1.2 -3.6 -2.64 -4.8 -4.8l1.92 -1.92l-1.44 -3.6z");
                case "mensajito":
                    // Mensajito B "dos globos".
                    return new VectorIcon()
                        .Stroke("M9.6 5.28H17.76a1.92 1.92 0 0 1 1.92 1.92V12a1.92 1.92 0 0 1 -1.92 1.92H16.8", 1.44f)
                        .Fill("M4.32 10.56a2.4 2.4 0 0 1 2.4 -2.4H13.92a2.4 2.4 0 0 1 2.4 2.4V15.36a2.4 2.4 0 0 1 -2.4 2.4H9.12L5.76 20.16V17.76a2.4 2.4 0 0 1 -1.44 -2.4Z");
                case "instante":
                    // Instante C "visor".
                    return new VectorIcon()
                        .Stroke("M5.28 8.64V6.24a0.96 0.96 0 0 1 0.96 -0.96H8.64M15.36 5.28H17.76a0.96 0.96 0 0 1 0.96 0.96V8.64M18.72 15.36V17.76a0.96 0.96 0 0 1 -0.96 0.96H15.36M8.64 18.72H6.24a0.96 0.96 0 0 1 -0.96 -0.96V15.36", 1.68f)
                        .FillCircle(12f, 12f, 2.4f);
                case "flechazo":
                    // Flechazo C "corazón flechado".
                    return new VectorIcon()
                        .Stroke("M12 18.72L6.72 13.44a3.12 3.12 0 0 1 5.28 -5.28a3.12 3.12 0 0 1 5.28 5.28Z", 1.68f)
                        .Stroke("M3.84 16.8L20.16 7.68", 1.2f)
                        .Stroke("M17.28 7.2L20.16 7.68L19.2 10.56", 1.2f);
                case "mitubo":
                    // MiTubo A "tele de tubo".
                    return new VectorIcon()
                        .StrokeRect(4.8f, 8.64f, 14.4f, 10.08f, 2.16f, 1.68f)
                        .Stroke("M12 8.64L9.12 4.8M12 8.64L14.88 4.8", 1.44f)
                        .Fill("M7.68 10.56H13.44A0.96 0.96 0 0 1 14.4 11.52V15.84A0.96 0.96 0 0 1 13.44 16.8H7.68A0.96 0.96 0 0 1 6.72 15.84V11.52A0.96 0.96 0 0 1 7.68 10.56Z")
                        .FillCircle(16.8f, 12f, 0.84f)
                        .FillCircle(16.8f, 14.88f, 0.84f);
                case "sonar":
                    // Sonar A "ecualizador".
                    return new VectorIcon()
                        .Stroke("M6.24 11.04L6.24 14.88", 1.92f)
                        .Stroke("M9.12 7.68L9.12 17.28", 1.92f)
                        .Stroke("M12 5.28L12 18.72", 1.92f)
                        .Stroke("M14.88 9.12L14.88 15.84", 1.92f)
                        .Stroke("M17.76 11.52L17.76 13.92", 1.92f);
                case "mercado":
                    // Mercado A "velas".
                    return new VectorIcon()
                        .Stroke("M7.2 5.76L7.2 17.76", 1.2f)
                        .Fill("M6 8.64H8.4A0.48 0.48 0 0 1 8.88 9.12V14.4A0.48 0.48 0 0 1 8.4 14.88H6A0.48 0.48 0 0 1 5.52 14.4V9.12A0.48 0.48 0 0 1 6 8.64Z")
                        .Stroke("M12 4.32L12 14.88", 1.2f)
                        .Fill("M10.8 5.76H13.2A0.48 0.48 0 0 1 13.68 6.24V11.52A0.48 0.48 0 0 1 13.2 12H10.8A0.48 0.48 0 0 1 10.32 11.52V6.24A0.48 0.48 0 0 1 10.8 5.76Z")
                        .Stroke("M16.8 9.12L16.8 19.68", 1.2f)
                        .StrokeRect(15.12f, 11.52f, 3.36f, 5.76f, 0.48f, 1.2f);
                case "vacante":
                    // Vacante B "maletín".
                    return new VectorIcon()
                        .StrokeRect(4.8f, 8.64f, 14.4f, 9.6f, 1.44f, 1.68f)
                        .Stroke("M9.6 8.64V6.96a0.96 0.96 0 0 1 0.96 -0.96H13.44a0.96 0.96 0 0 1 0.96 0.96V8.64", 1.44f)
                        .Stroke("M4.8 12.96L19.2 12.96", 1.2f)
                        .Fill("M11.28 11.76H12.72A0.48 0.48 0 0 1 13.2 12.24V13.68A0.48 0.48 0 0 1 12.72 14.16H11.28A0.48 0.48 0 0 1 10.8 13.68V12.24A0.48 0.48 0 0 1 11.28 11.76Z");
                case "laburo":
                    // Laburo B "tarjeta de fichar".
                    return new VectorIcon()
                        .StrokeRect(7.2f, 3.84f, 9.6f, 16.32f, 0.96f, 1.44f)
                        .Stroke("M9.12 7.68L14.88 7.68", 0.96f)
                        .Stroke("M9.12 10.56L14.88 10.56", 0.96f)
                        .Stroke("M9.12 13.44L14.88 13.44", 0.96f)
                        .Fill("M12.72 15.36H14.64A0.24 0.24 0 0 1 14.88 15.6V17.52A0.24 0.24 0 0 1 14.64 17.76H12.72A0.24 0.24 0 0 1 12.48 17.52V15.6A0.24 0.24 0 0 1 12.72 15.36Z");
                case "banco.chile.nacional":
                    // Banco Nacional A "columnas".
                    return new VectorIcon()
                        .Stroke("M5.28 10.08L12 7.2L18.72 10.08Z", 1.44f)
                        .Stroke("M7.68 12L7.68 17.28", 1.44f)
                        .Stroke("M10.56 12L10.56 17.28", 1.44f)
                        .Stroke("M13.44 12L13.44 17.28", 1.44f)
                        .Stroke("M16.32 12L16.32 17.28", 1.44f)
                        .Stroke("M5.28 19.2L18.72 19.2", 1.68f);
                case "banco.chile.pacifico":
                    // Banco Pacífico A "ola".
                    return new VectorIcon()
                        .Stroke("M3.84 12.48c2.4 -3.84 5.76 -3.84 8.16 0s5.76 3.84 8.16 0", 1.92f)
                        .Stroke("M5.76 16.8c1.92 -2.4 4.32 -2.4 6.24 0s4.32 2.4 6.24 0", 1.2f);
                case "banco.chile.tapp":
                    // Tapp A "toque".
                    return new VectorIcon()
                        .FillCircle(12f, 14.88f, 2.16f)
                        .Stroke("M7.68 13.44A4.32 4.32 0 0 1 16.32 13.44", 1.44f)
                        .Stroke("M5.28 12.48A6.72 6.72 0 0 1 18.72 12.48", 1.44f);
                case "banco.argentina.patria":
                    // Banco de la Patria A "columnas con sol".
                    return new VectorIcon()
                        .Stroke("M5.28 11.52L12 8.64L18.72 11.52Z", 1.44f)
                        .Stroke("M7.68 13.44L7.68 17.28", 1.44f)
                        .Stroke("M10.56 13.44L10.56 17.28", 1.44f)
                        .Stroke("M13.44 13.44L13.44 17.28", 1.44f)
                        .Stroke("M16.32 13.44L16.32 17.28", 1.44f)
                        .Stroke("M5.28 19.2L18.72 19.2", 1.68f)
                        .FillCircle(12f, 4.8f, 1.68f);
                case "banco.argentina.porteno":
                    // Banco Porteño A "obelisco".
                    return new VectorIcon()
                        .Fill("M10.56 19.68L11.04 7.2L12 3.84L12.96 7.2L13.44 19.68Z")
                        .Stroke("M5.76 19.68L18.24 19.68", 1.44f)
                        .Stroke("M7.68 17.28L9.6 17.28", 0.96f)
                        .Stroke("M14.4 17.28L16.32 17.28", 0.96f);
                case "banco.argentina.plata":
                    // Banco del Plata B "moneda".
                    return new VectorIcon()
                        .StrokeCircle(12f, 12f, 6.96f, 1.68f)
                        .FillCircle(17.04f, 12f, 0.36f)
                        .FillCircle(16.6f, 14.05f, 0.36f)
                        .FillCircle(15.37f, 15.75f, 0.36f)
                        .FillCircle(13.56f, 16.79f, 0.36f)
                        .FillCircle(11.47f, 17.01f, 0.36f)
                        .FillCircle(9.48f, 16.36f, 0.36f)
                        .FillCircle(7.92f, 14.96f, 0.36f)
                        .FillCircle(7.07f, 13.05f, 0.36f)
                        .FillCircle(7.07f, 10.95f, 0.36f)
                        .FillCircle(7.92f, 9.04f, 0.36f)
                        .FillCircle(9.48f, 7.64f, 0.36f)
                        .FillCircle(11.47f, 6.99f, 0.36f)
                        .FillCircle(13.56f, 7.21f, 0.36f)
                        .FillCircle(15.37f, 8.25f, 0.36f)
                        .FillCircle(16.6f, 9.95f, 0.36f)
                        .FillCircle(12f, 12f, 1.68f);
                case "vitrina":
                    // Vitrina B "vidrio con apps" (elegido por Isaias el 10-12-2026): el vidrio y cuatro apps
                    // (boceto: rect 18,18 64x64 rx13 trazo 7 · cuatro cuadros 17x17 rx4 en 30/53).
                    return new VectorIcon()
                        .StrokeRect(4.32f, 4.32f, 15.36f, 15.36f, 3.12f, 1.68f)
                        .FillRect(7.2f, 7.2f, 4.08f, 4.08f, 0.96f)
                        .FillRect(12.72f, 7.2f, 4.08f, 4.08f, 0.96f)
                        .FillRect(7.2f, 12.72f, 4.08f, 4.08f, 0.96f)
                        .FillRect(12.72f, 12.72f, 4.08f, 4.08f, 0.96f);
                default:
                    return null;
            }
        }

        /// <summary>
        /// El logo de una app del celular según su id ("app.vacante") y su marca en el país ("laburo",
        /// "mudate"; el banco pasa el id de tu banco, "banco.chile.tapp"). Null si esa app no tiene logo.
        /// </summary>
        public static string? ForApp(string appId, string? brand = null)
        {
            string id = appId switch
            {
                "app.vacante" => string.IsNullOrEmpty(brand) ? "vacante" : brand!,
                "app.mi_techo" => string.IsNullOrEmpty(brand) ? "mitecho" : brand!,
                "app.banco" => brand ?? string.Empty,
                _ => appId.StartsWith("app.", System.StringComparison.Ordinal) ? appId.Substring(4) : appId,
            };
            return Has(id) ? id : null;
        }

        /// <summary>
        /// El logo de quien manda un correo ("remitente.banco_nacional"), o null si no es una app ni un
        /// banco. "Tu banco" y su estafa usan el logo de <paramref name="yourBank"/>.
        /// </summary>
        public static string? ForSender(string senderId, string? yourBank)
        {
            string? id = senderId switch
            {
                "remitente.banco" => yourBank,
                "remitente.banco_falso" => yourBank,
                "remitente.banco_nacional" => "banco.chile.nacional",
                "remitente.banco_pacifico" => "banco.chile.pacifico",
                "remitente.banco_patria" => "banco.argentina.patria",
                "remitente.banco_porteno" => "banco.argentina.porteno",
                "remitente.banco_plata" => "banco.argentina.plata",
                "remitente.mi_techo" => "mitecho",
                "remitente.mudate" => "mudate",
                "remitente.instante" => "instante",
                "remitente.corredora" => "mercado",
                "remitente.correo" => "correo",
                _ => null,
            };
            return id != null && Has(id) ? id : null;
        }

        /// <summary>Si quien manda se hace pasar por otro (el correo de estafa): su logo va casi igual.</summary>
        public static bool IsFakeSender(string senderId) => senderId == "remitente.banco_falso";

        /// <summary>Si esa app ya tiene logo.</summary>
        public static bool Has(string appId) => Draw(appId) != null;
    }
}
