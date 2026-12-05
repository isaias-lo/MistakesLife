namespace MistakesLife.Core.Saving
{
    /// <summary>Una orden con precio límite, guardada (desde la versión 77).</summary>
    internal sealed class StockOrderData
    {
        public int Week { get; set; }

        public string Kind { get; set; } = string.Empty;

        public string InstrumentId { get; set; } = string.Empty;

        public int Units { get; set; }

        public decimal LimitPrice { get; set; }
    }
}
