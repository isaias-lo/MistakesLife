namespace MistakesLife.Core.Saving
{
    /// <summary>Un hecho de la bolsa que se informa la semana siguiente, guardado (desde la versión 84).</summary>
    internal sealed class StockUpcomingEventData
    {
        public int Week { get; set; }

        public int WeekDay { get; set; }

        public string InstrumentId { get; set; } = string.Empty;

        public string EventId { get; set; } = string.Empty;

        public double Effect { get; set; }
    }
}
