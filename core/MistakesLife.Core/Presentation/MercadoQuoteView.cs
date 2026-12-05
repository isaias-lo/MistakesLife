namespace MistakesLife.Core.Presentation
{
    /// <summary>Lo que costaría (o dejaría) una compra o una venta, antes de confirmarla.</summary>
    public sealed class MercadoQuoteView
    {
        public MercadoQuoteView(bool buying, int units, string unitsLabel, string priceLabel, string amountLabel, string feesLabel, string totalLabel, string gainLabel, bool gains, string taxLabel, bool possible, string problem)
        {
            Buying = buying;
            Units = units;
            UnitsLabel = unitsLabel;
            PriceLabel = priceLabel;
            AmountLabel = amountLabel;
            FeesLabel = feesLabel;
            TotalLabel = totalLabel;
            GainLabel = gainLabel;
            Gains = gains;
            TaxLabel = taxLabel;
            Possible = possible;
            Problem = problem;
        }

        public bool Buying { get; }

        public int Units { get; }

        public string UnitsLabel { get; }

        public string PriceLabel { get; }

        /// <summary>Unidades por precio.</summary>
        public string AmountLabel { get; }

        /// <summary>La comisión de la corredora con IVA.</summary>
        public string FeesLabel { get; }

        /// <summary>Lo que sale de tu cuenta (compra) o lo que te llega (venta).</summary>
        public string TotalLabel { get; }

        /// <summary>Solo al vender: lo que ganas o pierdes.</summary>
        public string GainLabel { get; }

        /// <summary>Si lo que dice <see cref="GainLabel"/> es ganancia (si no, es pérdida).</summary>
        public bool Gains { get; }

        /// <summary>Solo al vender con ganancia: el impuesto que pagará en la declaración.</summary>
        public string TaxLabel { get; }

        /// <summary>Si se puede hacer.</summary>
        public bool Possible { get; }

        /// <summary>Por qué no se puede, o vacío.</summary>
        public string Problem { get; }
    }
}
