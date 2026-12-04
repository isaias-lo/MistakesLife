namespace MistakesLife.Core.Economy
{
    /// <summary>Lo que tienes de un instrumento: cuántas unidades y cuánto te costaron en total.</summary>
    public sealed class StockHolding
    {
        public StockHolding(string instrumentId)
        {
            InstrumentId = instrumentId;
        }

        public string InstrumentId { get; }

        /// <summary>Cuántas acciones, cuotas o dólares tienes.</summary>
        public int Units { get; internal set; }

        /// <summary>Lo que pagaste por ellas, con comisión e IVA (para saber cuánto ganas al vender).</summary>
        public decimal Cost { get; internal set; }

        /// <summary>Lo que te costó cada una, en promedio.</summary>
        public decimal AverageCost => Units == 0 ? 0 : Cost / Units;
    }
}
