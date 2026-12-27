using System;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Los seis sellos de lugar de la carta de un momento (ronda 2 del hilo de pantallas sin vida,
    /// aprobada por Isaias el 13-12-2026). Cuando el momento pasa en persona, la carta lleva el sello
    /// de su lugar para que se sepa de qué se trata sin leer: la pega, la casa, el colegio o la U,
    /// la plata y los trámites, la salud, y la calle y la noche. El sello siempre va con su dibujo y
    /// su nombre (el color nunca solo). Los momentos que llegan por una app llevan el logo de la app.
    /// </summary>
    public static class MomentSeals
    {
        public const string Work = "pega";
        public const string Home = "casa";
        public const string School = "estudio";
        public const string Money = "plata";
        public const string Health = "salud";
        public const string Street = "calle";

        /// <summary>Los seis sellos, en orden, para revisar que todos tengan texto.</summary>
        public static readonly string[] All = { Work, Home, School, Money, Health, Street };

        /// <summary>
        /// Qué sello lleva cada lugar de los paquetes: el comienzo de su id (sin "lugar.") y el sello.
        /// El primero que calce gana; un lugar que no está aquí queda sin sello.
        /// </summary>
        private static readonly (string Start, string Seal)[] Places =
        {
            ("trabajo", Work), ("entrevista", Work), ("negocio", Work), ("sala_directorio", Work),
            ("registro_civil", Home), ("casa_amigo", Home), ("casa", Home), ("pieza", Home), ("visita_casa", Home),
            ("sala_u", School), ("sala", School), ("patio", School), ("colegio", School), ("campus", School),
            ("biblioteca", School), ("local_paes", School),
            ("dinero", Money), ("notaria", Money), ("junta_accionistas", Money), ("juzgado", Money),
            ("salud.", Health), ("comision_medica", Health),
            ("barrio.", Street), ("calle", Street), ("cancha", Street), ("casino", Street), ("plaza", Street),
            ("paradero", Street), ("micro", Street), ("carrete", Street), ("bar", Street), ("chile.fonda", Street), ("parque", Street), ("restaurante", Street),
        };

        /// <summary>El sello de un lugar ("lugar.trabajo" → "pega"), o null si no tiene.</summary>
        public static string? Of(string? place)
        {
            const string prefix = "lugar.";
            if (place == null || !place.StartsWith(prefix, StringComparison.Ordinal))
            {
                return null;
            }

            string rest = place.Substring(prefix.Length);
            foreach ((string start, string seal) in Places)
            {
                bool match = start.EndsWith(".", StringComparison.Ordinal) ? rest.StartsWith(start, StringComparison.Ordinal) : rest == start;
                if (match)
                {
                    return seal;
                }
            }

            return null;
        }

        /// <summary>El dibujo de cada sello.</summary>
        public static string Icon(string seal)
        {
            switch (seal)
            {
                case Work: return "\U0001F4BC";
                case Home: return "\U0001F3E0";
                case School: return "\U0001F4DA";
                case Money: return "\U0001F9FE";
                case Health: return "\U0001FA7A";
                case Street: return "\U0001F319";
                default: return string.Empty;
            }
        }
    }
}
