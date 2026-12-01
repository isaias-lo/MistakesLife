namespace MistakesLife.Core.Presentation
{
    /// <summary>Una respuesta posible a la pregunta de la llamada, con su pista corta (o null).</summary>
    public sealed class CallAnswerView
    {
        public CallAnswerView(string text, string? hint)
        {
            Text = text;
            Hint = hint;
        }

        public string Text { get; }

        public string? Hint { get; }
    }
}
