namespace MistakesLife.Core.Presentation
{
    /// <summary>Una línea del camino a gerente general: lo que ya cumples (✓) o lo que falta (·), siempre con palabras.</summary>
    public sealed class MercadoCheckView
    {
        public MercadoCheckView(bool done, string label)
        {
            Done = done;
            Label = label;
        }

        /// <summary>Si ya lo cumples.</summary>
        public bool Done { get; }

        public string Label { get; }
    }
}
