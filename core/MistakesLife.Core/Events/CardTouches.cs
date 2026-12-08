using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Content;

namespace MistakesLife.Core.Events
{
    /// <summary>
    /// Qué cosas de tu vida mueve una carta (D15-7, idea 32, de Reigns): los puntos al pie de la carta.
    /// Dice qué toca, nunca si sube o baja: eso lo descubres al decidir. Se lee de los efectos de sus
    /// opciones, así que una carta nueva en un paquete trae sus puntos sola.
    /// </summary>
    public static class CardTouches
    {
        /// <summary>Lo que puede tocar una carta, en el orden en que se muestran los puntos.</summary>
        public static readonly string[] Ids = { "dinero", "energia", "animo", "salud", "gente", "pega", "estudio" };

        /// <summary>Lo que tocan las opciones de un evento, sin repetir y en el orden de <see cref="Ids"/>.</summary>
        public static IReadOnlyList<string> Of(EventDefinition definition)
        {
            var found = new HashSet<string>();
            foreach (EventOptionDefinition option in definition.Options)
            {
                foreach (string effect in option.Effects)
                {
                    string? touch = TouchOf(effect.Trim());
                    if (touch != null)
                    {
                        found.Add(touch);
                    }
                }
            }

            return Ids.Where(found.Contains).ToList();
        }

        /// <summary>Qué toca un efecto ("jugador.felicidad += 5" toca el ánimo); null si no es nada de la lista.</summary>
        public static string? TouchOf(string effect)
        {
            if (effect.StartsWith("jugador.dinero") || effect.StartsWith("pagar") || effect.StartsWith("cobrar"))
            {
                return "dinero";
            }

            if (effect.StartsWith("jugador.energia"))
            {
                return "energia";
            }

            if (effect.StartsWith("jugador.felicidad") || effect.StartsWith("jugador.estres"))
            {
                return "animo";
            }

            if (effect.StartsWith("jugador.salud"))
            {
                return "salud";
            }

            // La persona del momento, tu familia directa, tu pareja o alguien nuevo que conoces.
            if (effect.StartsWith("persona.") || effect.StartsWith("jugador.madre.") || effect.StartsWith("jugador.padre.")
                || effect.StartsWith("jugador.pareja.") || effect.StartsWith("jugador.conocer("))
            {
                return "gente";
            }

            if (effect.StartsWith("jugador.desempeno"))
            {
                return "pega";
            }

            if (effect.StartsWith("jugador.inteligencia"))
            {
                return "estudio";
            }

            return null;
        }
    }
}
