namespace MistakesLife.Core.Presentation
{
    /// <summary>Un dato de la ficha de una persona: su nombre ("Vive") y lo que se sabe ("Puente Alto").</summary>
    public sealed class FactView
    {
        public FactView(string label, string value)
        {
            Label = label;
            Value = value;
        }

        /// <summary>Qué dato es: "En qué anda", "Vive".</summary>
        public string Label { get; }

        /// <summary>Lo que se sabe, o "todavía no lo sabes".</summary>
        public string Value { get; }
    }
}
