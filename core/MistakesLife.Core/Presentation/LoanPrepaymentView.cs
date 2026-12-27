namespace MistakesLife.Core.Presentation
{
    /// <summary>Una forma de pagar tu crédito antes: cuánto adelantas, lo que te ahorras y lo que te cuesta hoy.</summary>
    public sealed class LoanPrepaymentView
    {
        public LoanPrepaymentView(decimal amount, string title, string savedLabel, bool saves, string costLabel, string installmentLabel)
        {
            Amount = amount;
            Title = title;
            SavedLabel = savedLabel;
            Saves = saves;
            CostLabel = costLabel;
            InstallmentLabel = installmentLabel;
        }

        /// <summary>Lo que se adelanta, para pedirlo.</summary>
        public decimal Amount { get; }

        /// <summary>"Adelantar $500.000" o "Pagarlo todo: $1.200.000".</summary>
        public string Title { get; }

        /// <summary>"Te ahorras $210.000 en intereses".</summary>
        public string SavedLabel { get; }

        /// <summary>Si de verdad se ahorra (con la comisión, a veces no conviene).</summary>
        public bool Saves { get; }

        /// <summary>"Te quedan $300.000. El banco cobra $11.000 por pagarle antes."</summary>
        public string CostLabel { get; }

        /// <summary>"Tu cuota baja de $98.000 a $70.000" o "No pagas más cuotas".</summary>
        public string InstallmentLabel { get; }
    }
}
