namespace MistakesLife.Core.Presentation
{
    /// <summary>Un botón de cuánto pedirle a tu familia para el pie (D7b-1c2): "Pedirle $4.800.000".</summary>
    public sealed class HomeHelpAskView
    {
        public HomeHelpAskView(double share, string label)
        {
            Share = share;
            Label = label;
        }

        /// <summary>La parte de lo que falta (1, 0.5, 0.25), para <see cref="LifePresenter.AskFamilyForDownPayment"/>.</summary>
        public double Share { get; }

        /// <summary>Lo que dice el botón.</summary>
        public string Label { get; }
    }
}
