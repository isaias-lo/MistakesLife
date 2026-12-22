namespace MistakesLife.Core.Presentation
{
    /// <summary>Una parte de un gráfico de barras de las estadísticas: "Para ti 48 %", "18-24 años 40 %".</summary>
    public sealed class MiTuboShareView
    {
        public MiTuboShareView(string label, int percent, bool highlight)
        {
            Label = label;
            Percent = percent;
            Highlight = highlight;
        }

        public string Label { get; }

        public int Percent { get; }

        /// <summary>Si es la más grande (se pinta en amarillo).</summary>
        public bool Highlight { get; }
    }
}
