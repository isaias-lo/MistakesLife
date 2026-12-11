namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una ficha con timbre (D8-E2c): un cuidado o un paso que tenías (✓) o te faltaba (✕). Siempre
    /// con palabras, nunca solo el color.
    /// </summary>
    public sealed class CareChipView
    {
        public CareChipView(string text, bool done)
        {
            Text = text;
            Done = done;
        }

        /// <summary>"Bloqueo con huella", "Denuncia puesta".</summary>
        public string Text { get; }

        /// <summary>Si lo tenías o lo hiciste (✓); si no, ✕.</summary>
        public bool Done { get; }
    }
}
