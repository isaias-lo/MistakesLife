namespace MistakesLife.Core.Saving
{
    /// <summary>Lo que tienes de un instrumento, guardado (desde la versión 73).</summary>
    internal sealed class StockHoldingData
    {
        public string InstrumentId { get; set; } = string.Empty;

        public int Units { get; set; }

        public decimal Cost { get; set; }
    }
}
