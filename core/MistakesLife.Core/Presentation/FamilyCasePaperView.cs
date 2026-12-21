namespace MistakesLife.Core.Presentation
{
    /// <summary>Un papel de la carpeta del caso de familia (idea 6), con su timbre.</summary>
    public sealed class FamilyCasePaperView
    {
        public FamilyCasePaperView(string title, string text, string stamp, bool bad)
        {
            Title = title;
            Text = text;
            Stamp = stamp;
            Bad = bad;
        }

        /// <summary>"Cuidado personal", "Relación con tu papá", "Pensión de alimentos".</summary>
        public string Title { get; }

        public string Text { get; }

        /// <summary>El timbre con tu edad ("Aprobado · a los 9", "No llegó · a los 12").</summary>
        public string Stamp { get; }

        /// <summary>Si el timbre es malo (rojo, idea "la pensión no llegó").</summary>
        public bool Bad { get; }
    }
}
