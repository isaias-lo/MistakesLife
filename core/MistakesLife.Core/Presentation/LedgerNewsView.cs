namespace MistakesLife.Core.Presentation
{
    /// <summary>"Tu mes en una línea" (idea 26): lo que más te pesó, y la barra que movió para abrir su porqué.</summary>
    public sealed class LedgerNewsView
    {
        public LedgerNewsView(string text, string barId, int? personId)
        {
            Text = text;
            BarId = barId;
            PersonId = personId;
        }

        public string Text { get; }

        public string BarId { get; }

        public int? PersonId { get; }
    }
}
