namespace MistakesLife.Core.Saving
{
    /// <summary>Un movimiento de la corredora guardado (desde la versión 72).</summary>
    internal sealed class StockTradeData
    {
        public int Week { get; set; }

        public string Kind { get; set; } = string.Empty;

        public string InstrumentId { get; set; } = string.Empty;

        public int Units { get; set; }

        public decimal Price { get; set; }

        public decimal Fees { get; set; }

        public decimal Gain { get; set; }
    }
}
