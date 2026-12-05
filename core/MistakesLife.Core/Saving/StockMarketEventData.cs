namespace MistakesLife.Core.Saving
{
    /// <summary>Un hecho de una empresa de la bolsa, guardado (desde la versión 81).</summary>
    internal sealed class StockMarketEventData
    {
        public int Week { get; set; }

        public int Day { get; set; }

        public string InstrumentId { get; set; } = string.Empty;

        public string EventId { get; set; } = string.Empty;

        public double Change { get; set; }
    }
}
