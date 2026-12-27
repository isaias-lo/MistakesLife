namespace MistakesLife.Core.Presentation
{
    /// <summary>Lo que cambia una respuesta del grupo: "▲ tu mamá", "▼ tu energía" (la flecha va siempre con palabras).</summary>
    public sealed class GroupEffectView
    {
        public GroupEffectView(string text, bool up)
        {
            Text = text;
            Up = up;
        }

        public string Text { get; }

        public bool Up { get; }
    }
}
