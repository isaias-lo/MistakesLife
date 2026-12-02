namespace MistakesLife.Core.Presentation
{
    /// <summary>Una respuesta posible a la pregunta de la llamada, con su pista corta (o null).</summary>
    public sealed class CallAnswerView
    {
        public CallAnswerView(string text, string? hint, string? amount = null)
        {
            Text = text;
            Hint = hint;
            Amount = amount;
        }

        public string Text { get; }

        public string? Hint { get; }

        /// <summary>D15-3f: en la pretensión de renta, cuánto es lo que pides ("$935.000"); null en las demás.</summary>
        public string? Amount { get; }
    }
}
