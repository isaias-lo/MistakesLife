using System.Collections.Generic;

namespace MistakesLife.Core.Saving
{
    /// <summary>La cuenta en la corredora guardada (desde la versión 73).</summary>
    internal sealed class PortfolioData
    {
        public int OpenedWeek { get; set; }

        public List<StockHoldingData> Holdings { get; set; } = new List<StockHoldingData>();

        public List<StockTradeData> Trades { get; set; } = new List<StockTradeData>();

        /// <summary>Las órdenes con precio límite que esperan (desde la versión 77).</summary>
        public List<StockOrderData> Orders { get; set; } = new List<StockOrderData>();
    }
}
