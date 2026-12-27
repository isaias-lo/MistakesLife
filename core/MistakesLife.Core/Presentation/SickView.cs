namespace MistakesLife.Core.Presentation
{
    /// <summary>El aviso que queda puesto cuando dejaste pasar una enfermedad (B3): dice que sigues mal, nunca qué tienes.</summary>
    public sealed class SickView
    {
        public SickView(string text, bool serious)
        {
            Text = text;
            Serious = serious;
        }

        /// <summary>"Sigues sin sentirte bien. No has ido al médico".</summary>
        public string Text { get; }

        /// <summary>Si empeoró y ya no se puede esperar.</summary>
        public bool Serious { get; }
    }
}
