using System.Collections.Generic;

namespace MistakesLife.Core.Saving
{
    /// <summary>La bolsa de un país guardada (desde la versión 72).</summary>
    internal sealed class StockMarketData
    {
        public string CountryId { get; set; } = string.Empty;

        public double Index { get; set; }

        public List<double> IndexDays { get; set; } = new List<double>();

        public List<double> IndexWeeks { get; set; } = new List<double>();

        public string? PhaseId { get; set; }

        public List<StockQuoteData> Quotes { get; set; } = new List<StockQuoteData>();
    }
}
