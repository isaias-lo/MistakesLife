namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La simulación de un crédito de consumo (D6-2b): la cuota, cuántos días de tu sueldo son,
    /// lo que pagarías en total y lo que contesta el banco. Si no te presta lo pedido, el motivo y
    /// lo más que sí te prestaría.
    /// </summary>
    public sealed class LoanQuoteView
    {
        public LoanQuoteView(string installmentLabel, string termLabel, string daysLabel, string totalLabel, string taxLabel, string previousLabel, bool approved, string reason, decimal offer, string offerLabel)
        {
            InstallmentLabel = installmentLabel;
            TermLabel = termLabel;
            DaysLabel = daysLabel;
            TotalLabel = totalLabel;
            TaxLabel = taxLabel;
            PreviousLabel = previousLabel;
            Approved = approved;
            Reason = reason;
            Offer = offer;
            OfferLabel = offerLabel;
        }

        /// <summary>La cuota de cada mes ("$98.512").</summary>
        public string InstallmentLabel { get; }

        /// <summary>"36 cuotas al mes".</summary>
        public string TermLabel { get; }

        /// <summary>"Son 4 días de tu sueldo cada mes" (vacío sin sueldo).</summary>
        public string DaysLabel { get; }

        /// <summary>Lo que pagarías en total ("$3.546.432").</summary>
        public string TotalLabel { get; }

        /// <summary>"Impuesto al crédito: $8.000" (vacío si no hay).</summary>
        public string TaxLabel { get; }

        /// <summary>"Se junta con lo que debes de tu crédito: $1.200.000" (vacío si no debes).</summary>
        public string PreviousLabel { get; }

        /// <summary>Si el banco te lo presta.</summary>
        public bool Approved { get; }

        /// <summary>Por qué no te lo presta (vacío si sí).</summary>
        public string Reason { get; }

        /// <summary>Lo más que sí te prestaría en esas cuotas, en dinero de hoy (0 si nada).</summary>
        public decimal Offer { get; }

        /// <summary>"Pedir $1.500.000" (vacío si no hay oferta).</summary>
        public string OfferLabel { get; }
    }
}
