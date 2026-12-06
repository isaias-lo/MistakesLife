using System.Collections.Generic;

namespace MistakesLife.Core.Saving
{
    /// <summary>La bolsa de un país guardada (desde la versión 73).</summary>
    internal sealed class StockMarketData
    {
        public string CountryId { get; set; } = string.Empty;

        public double Index { get; set; }

        public List<double> IndexDays { get; set; } = new List<double>();

        public List<double> IndexWeeks { get; set; } = new List<double>();

        public string? PhaseId { get; set; }

        public List<StockQuoteData> Quotes { get; set; } = new List<StockQuoteData>();

        /// <summary>Días de bolsa cerrados (desde la versión 81).</summary>
        public int DaysClosed { get; set; }

        /// <summary>Los hechos de las empresas del último año (desde la versión 81).</summary>
        public List<StockMarketEventData> Events { get; set; } = new List<StockMarketEventData>();

        /// <summary>Los hechos que se informan la semana siguiente (desde la versión 84).</summary>
        public List<StockUpcomingEventData> Upcoming { get; set; } = new List<StockUpcomingEventData>();

        /// <summary>Los datos que la gente le contó a alguien (desde la versión 84).</summary>
        public List<StockTipData> Tips { get; set; } = new List<StockTipData>();

        /// <summary>Las juntas de accionistas a las que citaron a alguien (desde la versión 90).</summary>
        public List<StockMeetingData> Meetings { get; set; } = new List<StockMeetingData>();
    }
}
