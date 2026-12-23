namespace MistakesLife.Core.Saving
{
    /// <summary>La cobranza o el juicio por el dividendo de su casa, guardado (D7b-3d, desde la versión 115).</summary>
    internal sealed class HomeForeclosureData
    {
        public int? CollectorId { get; set; }

        public int? SuedWeek { get; set; }

        public int? ReceptorId { get; set; }

        public decimal Owed { get; set; }

        public int MonthsOwed { get; set; }

        public decimal Penalty { get; set; }

        public decimal Costs { get; set; }

        public int? AuctionWeek { get; set; }

        public decimal Minimum { get; set; }

        public bool NoticeSent { get; set; }

        public int Deserted { get; set; }

        public string? Step { get; set; }

        public int StepWeek { get; set; }

        public int? HandoverWeek { get; set; }

        /// <summary>A quiénes les pediste plata y te dijeron que no (desde la versión 120), o null.</summary>
        public System.Collections.Generic.List<int>? AskedIds { get; set; }
    }
}
