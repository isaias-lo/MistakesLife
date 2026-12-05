namespace MistakesLife.Core.Saving
{
    /// <summary>Un dato de la bolsa que alguien le contó a alguien, guardado (desde la versión 83).</summary>
    internal sealed class StockTipData
    {
        public int Week { get; set; }

        public int ToId { get; set; }

        public int FromId { get; set; }

        public string InstrumentId { get; set; } = string.Empty;

        public bool Up { get; set; }

        public bool Inside { get; set; }

        public bool Real { get; set; }

        public decimal Gain { get; set; }

        public bool Checked { get; set; }

        public int? CaseOpenedWeek { get; set; }

        public bool Questioned { get; set; }

        public decimal Fine { get; set; }
    }
}
