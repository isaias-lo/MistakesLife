namespace MistakesLife.Core.Presentation
{
    /// <summary>Un botón para elegir en "¿Cómo la pagas?": un pie ("20 %") o unos años ("25 años").</summary>
    public sealed class HomePayChoiceView
    {
        public HomePayChoiceView(double downShare, int years, string label, bool chosen)
        {
            DownShare = downShare;
            Years = years;
            Label = label;
            Chosen = chosen;
        }

        /// <summary>El pie de este botón (o el elegido, en los botones de años).</summary>
        public double DownShare { get; }

        /// <summary>Los años de este botón (o los elegidos, en los botones de pie).</summary>
        public int Years { get; }

        public string Label { get; }

        public bool Chosen { get; }
    }
}
