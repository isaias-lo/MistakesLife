namespace MistakesLife.Core.Presentation
{
    /// <summary>El aviso que queda puesto cuando dejaste pasar una enfermedad (B3): dice que sigues mal, nunca qué tienes.</summary>
    public sealed class SickView
    {
        public SickView(string text, bool serious, string symptom)
        {
            Text = text;
            Serious = serious;
            Symptom = symptom;
        }

        /// <summary>"Sigues sin sentirte bien. No has ido al médico".</summary>
        public string Text { get; }

        /// <summary>Lo que sientes, sin decir qué es: "Tos y fiebre que no se pasan."</summary>
        public string Symptom { get; }

        /// <summary>Si empeoró y ya no se puede esperar.</summary>
        public bool Serious { get; }
    }
}
