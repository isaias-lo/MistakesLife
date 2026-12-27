namespace MistakesLife.Core.Presentation
{
    /// <summary>El mensaje fijado arriba del grupo (idea 38). Si se cambió un fin de semana, trae el horario viejo para mostrarlo tachado.</summary>
    public sealed class GroupPinView
    {
        public GroupPinView(int authorId, string title, string text, string? oldText)
        {
            AuthorId = authorId;
            Title = title;
            Text = text;
            OldText = oldText;
        }

        public int AuthorId { get; }

        /// <summary>"Fijado por Matías".</summary>
        public string Title { get; }

        public string Text { get; }

        public string? OldText { get; }
    }
}
