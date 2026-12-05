using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Tu cuenta en la corredora: lo que tienes en la bolsa y tus movimientos de los
    /// últimos dos años (compras, ventas y dividendos), y las órdenes con precio límite que esperan.
    /// </summary>
    public sealed class Portfolio
    {
        private readonly SortedDictionary<string, StockHolding> _holdings = new SortedDictionary<string, StockHolding>(System.StringComparer.Ordinal);
        private readonly List<StockTrade> _trades = new List<StockTrade>();
        private readonly List<StockOrder> _orders = new List<StockOrder>();

        public Portfolio(GameDate opened)
        {
            Opened = opened;
        }

        /// <summary>Cuándo compraste por primera vez.</summary>
        public GameDate Opened { get; }

        /// <summary>Lo que tienes, por instrumento (solo lo que tiene unidades).</summary>
        public IEnumerable<StockHolding> Holdings => _holdings.Values.Where(h => h.Units > 0);

        /// <summary>Tus movimientos, del más antiguo al más nuevo.</summary>
        public IReadOnlyList<StockTrade> Trades => _trades;

        /// <summary>Las órdenes con precio límite que esperan, de la más antigua a la más nueva.</summary>
        public IReadOnlyList<StockOrder> Orders => _orders;

        /// <summary>Cuántas unidades de ese instrumento ya están comprometidas en órdenes de venta.</summary>
        public int UnitsInSellOrders(string instrumentId) =>
            _orders.Where(o => o.Kind == StockTradeKind.Sell && o.InstrumentId == instrumentId).Sum(o => o.Units);

        public StockHolding? Holding(string instrumentId) =>
            _holdings.TryGetValue(instrumentId, out StockHolding? holding) && holding.Units > 0 ? holding : null;

        internal StockHolding Edit(string instrumentId)
        {
            if (!_holdings.TryGetValue(instrumentId, out StockHolding? holding))
            {
                holding = new StockHolding(instrumentId);
                _holdings.Add(instrumentId, holding);
            }

            return holding;
        }

        internal void Add(StockTrade trade)
        {
            _trades.Add(trade);
            int old = 0;
            while (old < _trades.Count && trade.Date.WeeksSince(_trades[old].Date) > BankAccount.KeptWeeks)
            {
                old++;
            }

            if (old > 0)
            {
                _trades.RemoveRange(0, old);
            }
        }

        internal void AddOrder(StockOrder order) => _orders.Add(order);

        internal bool RemoveOrder(StockOrder order) => _orders.Remove(order);

        internal void Clean()
        {
            foreach (string empty in _holdings.Where(h => h.Value.Units <= 0).Select(h => h.Key).ToList())
            {
                _holdings.Remove(empty);
            }
        }
    }
}
