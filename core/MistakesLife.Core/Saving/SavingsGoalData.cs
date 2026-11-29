namespace MistakesLife.Core.Saving
{
    /// <summary>Una meta de ahorro tal como se guarda (D6-3c).</summary>
    internal sealed class SavingsGoalData
    {
        public int Id { get; set; }

        public string KindId { get; set; } = "";

        public decimal Target { get; set; }

        public string ProductId { get; set; } = "";

        public decimal Balance { get; set; }

        public int TermDays { get; set; }

        /// <summary>La semana en que vence el depósito, o null si no hay uno corriendo.</summary>
        public int? MaturityWeek { get; set; }

        public double FixedRate { get; set; }

        public bool WithdrawAtMaturity { get; set; }

        public bool Met { get; set; }
    }
}
