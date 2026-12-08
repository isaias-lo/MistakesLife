namespace MistakesLife.Core.Saving
{
    /// <summary>Lo que hicieron con su celular robado (desde la versión 102 del formato).</summary>
    internal sealed class FraudCaseData
    {
        public int Week { get; set; }

        public decimal Transfer { get; set; }

        public decimal Loan { get; set; }

        public decimal LoanDebt { get; set; }

        public decimal Stocks { get; set; }

        public decimal Family { get; set; }

        public int? FamilyId { get; set; }

        public bool HadSomeCare { get; set; }

        public bool Claimed { get; set; }

        public decimal Refunded { get; set; }

        public bool GraveFault { get; set; }

        public string? Outcome { get; set; }
    }
}
