namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Un paso de una línea de la invalidez, ya traducido (D8-3b): un paso del trámite (idea 1 del
    /// tablero, "el trámite como un envío") o una etapa de quién te paga (idea 7). El estado va con
    /// palabra en la pantalla, nunca solo con el color.
    /// </summary>
    public sealed class DisabilityStepView
    {
        /// <summary>Ya pasó.</summary>
        public const string Done = "hecho";

        /// <summary>Es donde vas ahora.</summary>
        public const string Now = "ahora";

        /// <summary>Todavía no llega.</summary>
        public const string Next = "despues";

        public DisabilityStepView(string label, string detail, string state)
        {
            Label = label;
            Detail = detail;
            State = state;
        }

        /// <summary>"Comisión", "Tu AFP".</summary>
        public string Label { get; }

        /// <summary>Cuándo fue o cuándo viene, en meses: "junio", "a los 65".</summary>
        public string Detail { get; }

        /// <summary><see cref="Done"/>, <see cref="Now"/> o <see cref="Next"/>.</summary>
        public string State { get; }
    }
}
