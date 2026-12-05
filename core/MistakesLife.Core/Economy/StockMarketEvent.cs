using MistakesLife.Core.Time;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Un hecho de una empresa de la bolsa (resultados, huelga, dividendo, cambio de gerente):
    /// cuándo lo informó, qué día de bolsa y cuánto cambió su precio ese día. Queda como marca
    /// en sus gráficos durante un año.
    /// </summary>
    public sealed class StockMarketEvent
    {
        public StockMarketEvent(GameDate date, int day, string instrumentId, string eventId, double change)
        {
            Date = date;
            Day = day;
            InstrumentId = instrumentId;
            EventId = eventId;
            Change = change;
        }

        /// <summary>La semana en que lo informó.</summary>
        public GameDate Date { get; }

        /// <summary>El número del día de bolsa (cuenta de <see cref="StockMarket.DaysClosed"/>) en que lo informó.</summary>
        public int Day { get; }

        public string InstrumentId { get; }

        /// <summary>El id del hecho ("bolsa.hecho.huelga"), que es también la clave de su título.</summary>
        public string EventId { get; }

        /// <summary>Cuánto cambió el precio ese día (0.04 = subió 4 %).</summary>
        public double Change { get; }
    }
}
