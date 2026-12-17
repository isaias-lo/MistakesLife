using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La pantalla "Tu tiempo libre" (12-12-2026, pedido de Isaias): cuánto te queda este mes,
    /// de dónde sale (la base, lo que se lleva tu vida y lo que te devuelve lo que pagas), en
    /// qué se fue y cómo ganar más. Todo con su causa real, para que el jugador lo entienda sin
    /// adivinar.
    /// </summary>
    public sealed class FreeTimePlanView
    {
        public FreeTimePlanView(int left, int total, string monthLabel, int baseAmount, int min, int max,
            IReadOnlyList<FreeTimeLineView> takes, IReadOnlyList<FreeTimeLineView> gives,
            IReadOnlyList<FreeTimeSpentView> spent, IReadOnlyList<FreeTimeOfferView> offers)
        {
            Left = left;
            Total = total;
            MonthLabel = monthLabel;
            Base = baseAmount;
            Min = min;
            Max = max;
            Takes = takes;
            Gives = gives;
            Spent = spent;
            Offers = offers;
        }

        /// <summary>Los que te quedan este mes.</summary>
        public int Left { get; }

        /// <summary>Los que tuviste este mes.</summary>
        public int Total { get; }

        /// <summary>Los que ya usaste.</summary>
        public int Used => Total - Left;

        /// <summary>"diciembre".</summary>
        public string MonthLabel { get; }

        /// <summary>Lo que tendrías sin nada encima.</summary>
        public int Base { get; }

        /// <summary>Lo menos que puedes tener (siempre queda algo para ti).</summary>
        public int Min { get; }

        /// <summary>El tope: pagar más no da más que esto.</summary>
        public int Max { get; }

        /// <summary>Lo que se lleva tu vida, de lo que más se lleva a lo que menos.</summary>
        public IReadOnlyList<FreeTimeLineView> Takes { get; }

        /// <summary>Lo que te devuelve lo que pagas.</summary>
        public IReadOnlyList<FreeTimeLineView> Gives { get; }

        /// <summary>En qué se fue este mes, por grupo.</summary>
        public IReadOnlyList<FreeTimeSpentView> Spent { get; }

        /// <summary>Lo que puedes pagar cada mes para ganar tiempo (vacío si todavía no vives por tu cuenta).</summary>
        public IReadOnlyList<FreeTimeOfferView> Offers { get; }

        /// <summary>"Te quedan 3 de 5".</summary>
        public string Headline { get; set; } = string.Empty;

        /// <summary>Por qué tienes estos: "La pega y el viaje se llevan casi todo".</summary>
        public string Why { get; set; } = string.Empty;

        /// <summary>"Sin nada encima tendrías 16".</summary>
        public string BaseLabel { get; set; } = string.Empty;

        /// <summary>Si tocó el mínimo o el tope: "Llegaste al tope: pagar más no te da más tiempo". Vacío si no.</summary>
        public string LimitNote { get; set; } = string.Empty;

        /// <summary>Si todavía no usó ninguno: "Todavía no usas ninguno este mes".</summary>
        public string SpentEmpty { get; set; } = string.Empty;

        /// <summary>Por qué no hay formas de ganar tiempo todavía (vive con su familia), o vacío.</summary>
        public string OffersEmpty { get; set; } = string.Empty;

        /// <summary>Lo que es el tiempo libre, para la primera vez: "Cada salida, trámite o rato con tu gente usa uno".</summary>
        public string Explain { get; set; } = string.Empty;
    }
}
