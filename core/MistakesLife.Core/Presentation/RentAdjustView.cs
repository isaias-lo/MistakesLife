namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// El reajuste del arriendo con contraoferta (D7b-3b-2, idea 13): de cuánto a cuánto sube, lo que te
    /// pide tu arrendatario y las dos respuestas.
    /// </summary>
    public sealed class RentAdjustView
    {
        public string Title { get; set; } = string.Empty;

        public string From { get; set; } = string.Empty;

        public string To { get; set; } = string.Empty;

        public string Note { get; set; } = string.Empty;

        /// <summary>"Dejarlo en $860.000".</summary>
        public string HalfwayLabel { get; set; } = string.Empty;

        /// <summary>"Cobrar el reajuste".</summary>
        public string FullLabel { get; set; } = string.Empty;
    }
}
