namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Cómo está una persona contigo (D15-5g, idea 14): la palabra ("Contenta", "Molesto"), el
    /// motivo sacado de lo que pasó entre ustedes, con su mes, y el gesto de su foto carnet. La cara
    /// nunca va sola: siempre la acompañan la palabra y el motivo.
    /// </summary>
    public sealed class PersonMoodView
    {
        public PersonMoodView(string kind, string word, string reason, string expression)
        {
            Kind = kind;
            Word = word;
            Reason = reason;
            Expression = expression;
        }

        /// <summary>contento, tranquilo, distante o molesto (ver las constantes de <see cref="LifePresenter"/>).</summary>
        public string Kind { get; }

        /// <summary>La palabra, con el género de la persona: "Contenta", "Molesto".</summary>
        public string Word { get; }

        /// <summary>Por qué: lo último que vivieron juntos y en qué mes, o desde cuándo no se ven.</summary>
        public string Reason { get; }

        /// <summary>El gesto de la foto carnet: "sonrisa", "enojo", "pena" o vacío (cara tranquila).</summary>
        public string Expression { get; }

        /// <summary>
        /// Cómo va la relación desde el mes pasado (idea 28): 1 mejora, -1 empeora, 0 igual. Solo vale si
        /// <see cref="TrendWord"/> no está vacío (el primer mes todavía no hay con qué comparar).
        /// </summary>
        public int Trend { get; set; }

        /// <summary>"mejora", "igual" o "empeora": la flecha nunca va sola.</summary>
        public string TrendWord { get; set; } = string.Empty;
    }
}
