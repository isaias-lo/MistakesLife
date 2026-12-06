using System.Collections.Generic;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Life
{
    /// <summary>
    /// Un estado del jugador con su causa (D15-5, idea 11 aprobada por Isaias): algo de su vida
    /// que hoy le mueve las barras, como tener una pega, un hijo chico, una actividad del horario
    /// o un gasto que eligió. Nada aparece sin causa: cada estado sale de una regla que de verdad
    /// mueve esa barra.
    /// </summary>
    public sealed class LifeStatus
    {
        public LifeStatus(string id, string kind, string? subject, int? personId, GameDate? since, IReadOnlyList<StatusEffect> effects)
        {
            Id = id;
            Kind = kind;
            Subject = subject;
            PersonId = personId;
            Since = since;
            Effects = effects;
        }

        /// <summary>Id estable del estado ("trabajo", "horario.actividad.futbol", "gasto.servicio.luz"...).</summary>
        public string Id { get; }

        /// <summary>De qué tipo es: uno de <see cref="StatusRules.Kinds"/>.</summary>
        public string Kind { get; }

        /// <summary>De qué contenido viene (la actividad, la opción del gasto), o null.</summary>
        public string? Subject { get; }

        /// <summary>La persona de la que viene (el duelo, el hijo menor), o null.</summary>
        public int? PersonId { get; }

        /// <summary>Desde cuándo lo tiene, o null si no se sabe todavía (empezó este mes).</summary>
        public GameDate? Since { get; }

        /// <summary>Lo que le hace a cada barra, de lo que más pesa a lo que menos.</summary>
        public IReadOnlyList<StatusEffect> Effects { get; }

        /// <summary>Cuánto pesa en total (para ordenar: primero lo que más se nota).</summary>
        public int Weight
        {
            get
            {
                int weight = 0;
                foreach (StatusEffect effect in Effects)
                {
                    weight += effect.Points < 0 ? -effect.Points : effect.Points;
                }

                return weight;
            }
        }
    }
}
