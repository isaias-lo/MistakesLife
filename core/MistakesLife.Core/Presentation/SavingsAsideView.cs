namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una opción de cuánto del sueldo apartar apenas llega (D6-3c): "Nada", "10 %".
    /// </summary>
    public sealed class SavingsAsideView
    {
        public SavingsAsideView(double rate, string label, bool selected)
        {
            Rate = rate;
            Label = label;
            Selected = selected;
        }

        /// <summary>La parte del sueldo (0,1 = 10 %), la que se pasa a LifePresenter.SetSavingsAside.</summary>
        public double Rate { get; }

        /// <summary>"Nada" o "10 %".</summary>
        public string Label { get; }

        /// <summary>Si es la que tienes elegida.</summary>
        public bool Selected { get; }
    }
}
