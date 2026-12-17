namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Lo que alguien de tu gente comentó en tu foto de Instante (D8-E2d-2): su cara, su nombre y el
    /// texto que el paquete le da a su rol contigo ("comentarios" de la foto).
    /// </summary>
    public sealed class InstantCommentView
    {
        public InstantCommentView(int personId, string who, string text)
        {
            PersonId = personId;
            Who = who;
            Text = text;
        }

        /// <summary>Para su cara de carnet.</summary>
        public int PersonId { get; }

        /// <summary>"Amparo", "Tu mamá".</summary>
        public string Who { get; }

        public string Text { get; }
    }
}
