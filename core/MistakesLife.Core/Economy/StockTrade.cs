using MistakesLife.Core.Time;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Un movimiento de tu cuenta en la corredora: una compra, una venta o un dividendo,
    /// con su precio, lo que cobró la corredora y lo que ganaste (solo al vender).
    /// </summary>
    public sealed class StockTrade
    {
        public StockTrade(GameDate date, StockTradeKind kind, string instrumentId, int units, decimal price, decimal fees, decimal gain)
        {
            Date = date;
            Kind = kind;
            InstrumentId = instrumentId;
            Units = units;
            Price = price;
            Fees = fees;
            Gain = gain;
        }

        public GameDate Date { get; }

        public StockTradeKind Kind { get; }

        public string InstrumentId { get; }

        public int Units { get; }

        /// <summary>El precio de cada unidad (en un dividendo, lo que pagó por acción).</summary>
        public decimal Price { get; }

        /// <summary>Comisión más IVA.</summary>
        public decimal Fees { get; }

        /// <summary>Al vender: lo que ganaste (negativo si perdiste), ya con las comisiones.</summary>
        public decimal Gain { get; }

        /// <summary>La plata que entró (positiva) o salió (negativa) de tu cuenta del banco.</summary>
        public decimal Amount => Kind == StockTradeKind.Buy ? -((Units * Price) + Fees) : (Units * Price) - Fees;
    }
}
