namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Un monto que puedes guardar en una meta (D6-3c): "Guardar $100.000".
    /// </summary>
    public sealed class SavingsAmountView
    {
        public SavingsAmountView(decimal amount, string label)
        {
            Amount = amount;
            Label = label;
        }

        /// <summary>Cuánto, en dinero de hoy.</summary>
        public decimal Amount { get; }

        /// <summary>"Guardar $100.000" o "Guardar lo que falta ($340.000)".</summary>
        public string Label { get; }

        /// <summary>"Más cerca de «Por si pasa algo»".</summary>
        public string GainLabel { get; set; } = string.Empty;

        /// <summary>"$50.000 menos en tu cuenta hoy".</summary>
        public string LossLabel { get; set; } = string.Empty;
    }
}
