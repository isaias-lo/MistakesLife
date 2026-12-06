namespace MistakesLife.Core.Saving
{
    /// <summary>Una deuda guardada.</summary>
    internal sealed class DebtData
    {
        public string TypeId { get; set; } = string.Empty;

        public decimal Balance { get; set; }

        public int RemainingInstallments { get; set; }

        /// <summary>Las cuotas del plan de pago (idea 23 de Dinero); 0 en guardados de antes de la versión 88.</summary>
        public int TotalInstallments { get; set; }

        public int MonthsLate { get; set; }

        public double PriceIndex { get; set; }

        /// <summary>La tasa propia de la deuda (un crédito hipotecario, D7b-2a-3), o null si es la del tipo.</summary>
        public double? AnnualRate { get; set; }
    }
}
