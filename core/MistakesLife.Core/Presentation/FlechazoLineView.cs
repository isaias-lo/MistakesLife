namespace MistakesLife.Core.Presentation
{
    /// <summary>Una línea de la conversación de un match: quién la escribió y qué dice.</summary>
    public sealed class FlechazoLineView
    {
        public FlechazoLineView(bool mine, string text)
        {
            Mine = mine;
            Text = text;
        }

        public bool Mine { get; }

        public string Text { get; }
    }
}
