using System.Collections.Generic;

namespace MistakesLife.Core.Life
{
    /// <summary>
    /// De dónde sale tu tiempo libre este mes (12-12-2026): la base, lo que se lleva cada cosa
    /// de tu vida, lo que te devuelve lo que pagas, y el total entre el mínimo y el tope. Es lo
    /// que muestra la pantalla "Tu tiempo libre" para que el jugador entienda por qué tiene más
    /// o menos, sin adivinar.
    /// </summary>
    public sealed class FreeTimeBreakdown
    {
        public FreeTimeBreakdown(int baseAmount, int min, int max, IReadOnlyList<FreeTimeLine> takes, IReadOnlyList<FreeTimeLine> gives)
        {
            Base = baseAmount;
            Min = min;
            Max = max;
            Takes = takes;
            Gives = gives;
            int raw = baseAmount;
            foreach (FreeTimeLine line in takes)
            {
                raw += line.Amount;
            }

            foreach (FreeTimeLine line in gives)
            {
                raw += line.Amount;
            }

            Raw = raw;
            Total = raw < min ? min : raw > max ? max : raw;
        }

        /// <summary>Lo que no alcanza a tener nadie: sin horario todavía (antes del colegio).</summary>
        public static FreeTimeBreakdown None { get; } = new FreeTimeBreakdown(0, 0, 0, new FreeTimeLine[0], new FreeTimeLine[0]);

        /// <summary>Los tiempos libres de un mes sin nada encima.</summary>
        public int Base { get; }

        /// <summary>Lo menos que puede tener.</summary>
        public int Min { get; }

        /// <summary>Lo más que puede tener.</summary>
        public int Max { get; }

        /// <summary>Lo que se lleva tiempo, de lo que más se lleva a lo que menos (montos negativos).</summary>
        public IReadOnlyList<FreeTimeLine> Takes { get; }

        /// <summary>Lo que lo devuelve (servicios que pagas, montos positivos).</summary>
        public IReadOnlyList<FreeTimeLine> Gives { get; }

        /// <summary>La cuenta sin el mínimo ni el tope.</summary>
        public int Raw { get; }

        /// <summary>Los tiempos libres del mes.</summary>
        public int Total { get; }

        /// <summary>Si ya está en el tope: pagar algo más no le da más tiempo.</summary>
        public bool AtMax => Raw >= Max && Max > 0;
    }
}
