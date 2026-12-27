namespace MistakesLife.Core.Presentation
{
    /// <summary>Lo que dice su pareja de un nombre (idea 85), y lo que pasa si lo inscriben así.</summary>
    public sealed class ChildNameVoteView
    {
        public ChildNameVoteView(bool likes, string quote, string consequence)
        {
            Likes = likes;
            Quote = quote;
            Consequence = consequence;
        }

        public bool Likes { get; }

        /// <summary>"“Amanda… me encanta.”" (vacío si elige solo).</summary>
        public string Quote { get; }

        /// <summary>"Les gusta a los dos" o "Le pones el tuyo igual: se va a acordar" (vacío si elige solo).</summary>
        public string Consequence { get; }
    }
}
