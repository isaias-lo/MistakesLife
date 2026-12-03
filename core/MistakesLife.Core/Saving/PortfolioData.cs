using System.Collections.Generic;

namespace MistakesLife.Core.Saving
{
    /// <summary>La cuenta en la corredora guardada (desde la versión 72).</summary>
    internal sealed class PortfolioData
    {
        public int OpenedWeek { get; set; }

        public List<StockHoldingData> Holdings { get; set; } = new List<StockHoldingData>();

        public List<StockTradeData> Trades { get; set; } = new List<StockTradeData>();
    }
}
