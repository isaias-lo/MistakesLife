using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La simulación de un crédito de consumo (D6-2b): la cuota, qué parte de tu sueldo se lleva,
    /// lo que pagarías en total y lo que contesta el banco. Si no te presta lo pedido, el motivo y
    /// lo más que sí te prestaría.
    /// </summary>
    public sealed class LoanQuoteView
    {
        public LoanQuoteView(string installmentLabel, string termLabel, string shareLabel, string totalLabel, string taxLabel, string previousLabel, bool approved, string reason, decimal offer, string offerLabel)
        {
            InstallmentLabel = installmentLabel;
            TermLabel = termLabel;
            ShareLabel = shareLabel;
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

        /// <summary>"$12 de cada $100 de tu sueldo" (vacío sin sueldo).</summary>
        public string ShareLabel { get; }

        /// <summary>Esa parte, de 0 a 100: el largo de su barra.</summary>
        public int SharePercent { get; set; }

        /// <summary>"$2.000.000": lo que te llega.</summary>
        public string AmountLabel { get; set; } = string.Empty;

        /// <summary>"30 %": el interés al año.</summary>
        public string RateLabel { get; set; } = string.Empty;

        /// <summary>Lo que te llega como parte de lo que devuelves, de 0 a 1: el largo de su barra.</summary>
        public float PaidShare { get; set; }

        /// <summary>En cuántas cuotas.</summary>
        public int Months { get; set; }

        /// <summary>"En 12 cuotas te costaría $368.287" (vacío si ya eliges el plazo más corto).</summary>
        public string CheaperLabel { get; set; } = string.Empty;

        /// <summary>"En 2 meses más ya puedes, si sigues en tu pega" (vacío si lo que falta no es solo tiempo).</summary>
        public string WaitLabel { get; set; } = string.Empty;

        /// <summary>"El préstamo te cuesta $677.407".</summary>
        public string CostLabel { get; set; } = string.Empty;

        /// <summary>Mirar antes de firmar (idea 5): "Te quedarían $1.002.064 al mes" (vacío si no hay un mes cerrado que mirar).</summary>
        public string LeftLabel { get; set; } = string.Empty;

        /// <summary>"En enero te quedaron $1.113.623".</summary>
        public string LeftNowLabel { get; set; } = string.Empty;

        /// <summary>Si con la cuota todavía te alcanza el mes.</summary>
        public bool LeftGood { get; set; }

        /// <summary>Lo que mira el banco antes de prestarte, y si ya lo cumples.</summary>
        public IReadOnlyList<BankRequirementView> Checks { get; set; } = new List<BankRequirementView>();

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
