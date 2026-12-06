namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una ficha de lo que puedes o no puedes hacer con tu secuela (D8-3b parte 3, ideas 9 y 17). La
    /// pantalla la dibuja con su marca (✓, ✗ con la palabra tachada, ↺), nunca solo con el color.
    /// </summary>
    public sealed class DisabilityChipView
    {
        public const string Can = "puedes";
        public const string Cannot = "no_puedes";

        /// <summary>Lo volviste a poder gracias a una ayuda que tienes.</summary>
        public const string Restored = "volviste";

        public DisabilityChipView(string label, string kind)
        {
            Label = label;
            Kind = kind;
        }

        /// <summary>"Trabajo sentado".</summary>
        public string Label { get; }

        /// <summary><see cref="Can"/>, <see cref="Cannot"/> o <see cref="Restored"/>.</summary>
        public string Kind { get; }
    }
}
