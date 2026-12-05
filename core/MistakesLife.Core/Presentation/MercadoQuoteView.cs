namespace MistakesLife.Core.Presentation
{
    /// <summary>Lo que costaría (o dejaría) una compra o una venta, antes de confirmarla.</summary>
    public sealed class MercadoQuoteView
    {
        public MercadoQuoteView(bool buying, int units, string unitsLabel, string priceLabel, string amountLabel, string feesLabel, string totalLabel, string gainLabel, bool gains, string taxLabel, bool possible, string problem,
            bool limit, int limitSteps, string limitLabel, string limitNote)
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
            Limit = limit;
            LimitSteps = limitSteps;
            LimitLabel = limitLabel;
            LimitNote = limitNote;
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

        /// <summary>Si es una orden con precio límite (si no, es a precio de mercado).</summary>
        public bool Limit { get; }

        /// <summary>Cuántos pasos de 1 % sobre (o bajo, si es negativo) el precio de hoy está el límite.</summary>
        public int LimitSteps { get; }

        /// <summary>"2 % bajo el precio de hoy", o vacío si es a precio de mercado.</summary>
        public string LimitLabel { get; }

        /// <summary>Cómo y hasta cuándo espera la orden, o vacío si es a precio de mercado.</summary>
        public string LimitNote { get; }
    }
}
