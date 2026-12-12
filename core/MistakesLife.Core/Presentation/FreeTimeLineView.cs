namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una línea de "Tu tiempo libre" (12-12-2026): algo que se lleva tiempo (la pega: "−8") o
    /// algo que lo devuelve (la ayuda en la casa: "+3"), con su dibujo y una frase que explica.
    /// </summary>
    public sealed class FreeTimeLineView
    {
        public FreeTimeLineView(string icon, string label, string detail, int amount, string? serviceId)
        {
            Icon = icon;
            Label = label;
            Detail = detail;
            Amount = amount;
            ServiceId = serviceId;
        }

        /// <summary>El emoji de la causa ("💼").</summary>
        public string Icon { get; }

        /// <summary>"La pega".</summary>
        public string Label { get; }

        /// <summary>"La jornada completa se lleva la mayor parte de tus tardes." (puede ir vacía).</summary>
        public string Detail { get; }

        /// <summary>Cuánto mueve: negativo si se lleva, positivo si devuelve.</summary>
        public int Amount { get; }

        /// <summary>"−8" o "+3".</summary>
        public string AmountLabel => Amount > 0 ? "+" + Amount : "−" + (-Amount);

        /// <summary>Si viene de un servicio que pagas, su id (para cambiarlo en "Ganar tiempo").</summary>
        public string? ServiceId { get; }
    }
}
