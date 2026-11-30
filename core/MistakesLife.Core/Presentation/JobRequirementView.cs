namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una cosa que pide un aviso, con lo que tienes tú (D15-3d): "Mayor de 18" / "Tienes 23".
    /// </summary>
    public sealed class JobRequirementView
    {
        public JobRequirementView(string label, string detail, bool meets)
        {
            Label = label;
            Detail = detail;
            Meets = meets;
        }

        /// <summary>Lo que pide ("Título en Ingeniería en software").</summary>
        public string Label { get; }

        /// <summary>Lo que tienes tú ("Tienes: Analista programador").</summary>
        public string Detail { get; }

        /// <summary>Si lo cumples (la pantalla lo dice con palabras, no solo con color).</summary>
        public bool Meets { get; }
    }
}
