using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La pestaña "Crédito" del banco (D6-2b): qué montos y plazos se pueden pedir en tu banco, a
    /// qué interés, y el crédito que ya tienes, si tienes uno.
    /// </summary>
    public sealed class LoanView
    {
        public LoanView(IReadOnlyList<decimal> amounts, IReadOnlyList<string> amountLabels, IReadOnlyList<int> terms, string rateLabel, string currentLabel)
        {
            Amounts = amounts;
            AmountLabels = amountLabels;
            Terms = terms;
            RateLabel = rateLabel;
            CurrentLabel = currentLabel;
        }

        /// <summary>Los montos que se pueden pedir, en dinero de hoy (hasta lo que presta tu banco).</summary>
        public IReadOnlyList<decimal> Amounts { get; }

        /// <summary>Los mismos montos escritos ("$1.000.000").</summary>
        public IReadOnlyList<string> AmountLabels { get; }

        /// <summary>En cuántas cuotas se puede pagar.</summary>
        public IReadOnlyList<int> Terms { get; }

        /// <summary>"Interés: 30 % al año".</summary>
        public string RateLabel { get; }

        /// <summary>El crédito que ya tienes ("Debes $1.200.000 · te quedan 20 cuotas de $70.000"), o vacío.</summary>
        public string CurrentLabel { get; }
    }
}
