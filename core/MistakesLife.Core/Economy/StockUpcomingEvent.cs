using MistakesLife.Core.Time;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Un hecho de una empresa que ya se decidió pero que todavía no se informa: pasa la semana
    /// siguiente. Mientras tanto lo saben quienes trabajan ahí (y lo pueden contar: ver
    /// <see cref="StockTipRules"/>).
    /// </summary>
    public sealed class StockUpcomingEvent
    {
        public StockUpcomingEvent(GameDate date, int weekDay, string instrumentId, string eventId, double effect)
        {
            Date = date;
            WeekDay = weekDay;
            InstrumentId = instrumentId;
            EventId = eventId;
            Effect = effect;
        }

        /// <summary>La semana en que se va a informar.</summary>
        public GameDate Date { get; }

        /// <summary>El día de bolsa de esa semana (0 = lunes).</summary>
        public int WeekDay { get; }

        public string InstrumentId { get; }

        /// <summary>El id del hecho ("bolsa.hecho.resultados_buenos").</summary>
        public string EventId { get; }

        /// <summary>Cuánto va a mover el precio ese día (0.04 = sube 4 %).</summary>
        public double Effect { get; }
    }
}
