using MistakesLife.Core.Time;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Una orden con precio límite que dejaste en la corredora: comprar solo si el precio baja
    /// hasta tu precio, o vender solo si sube hasta él. Se cumple el primer día de bolsa en que
    /// el cierre llega a tu precio y, si no llega, vence sola (ver <see cref="StockMarketRules.FillOrders"/>).
    /// </summary>
    public sealed class StockOrder
    {
        public StockOrder(GameDate placed, StockTradeKind kind, string instrumentId, int units, decimal limitPrice)
        {
            Placed = placed;
            Kind = kind;
            InstrumentId = instrumentId;
            Units = units;
            LimitPrice = limitPrice;
        }

        /// <summary>Cuándo la dejaste.</summary>
        public GameDate Placed { get; }

        /// <summary>Compra o venta.</summary>
        public StockTradeKind Kind { get; }

        public string InstrumentId { get; }

        public int Units { get; }

        /// <summary>Al comprar, lo más que pagas por unidad; al vender, lo menos que aceptas.</summary>
        public decimal LimitPrice { get; }

        /// <summary>Si ese precio de cierre cumple la orden.</summary>
        public bool FillsAt(decimal price) => Kind == StockTradeKind.Buy ? price <= LimitPrice : price >= LimitPrice;
    }
}
