using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// La bolsa de un país durante la partida: el índice, los precios de todo lo que se
    /// transa y en qué fase del ciclo estaba la semana pasada (para notar cuándo empieza
    /// una recesión o una crisis). Se mueve sola cada semana, aunque nadie la mire
    /// (<see cref="StockMarketSystem"/>).
    /// </summary>
    public sealed class StockMarket
    {
        /// <summary>Días de bolsa en una semana (de lunes a viernes).</summary>
        public const int DaysPerWeek = 5;

        private readonly SortedDictionary<string, StockQuote> _quotes = new SortedDictionary<string, StockQuote>(System.StringComparer.Ordinal);
        private readonly List<double> _indexDays = new List<double>();
        private readonly List<double> _indexWeeks = new List<double>();
        private readonly List<StockMarketEvent> _events = new List<StockMarketEvent>();
        private readonly List<StockUpcomingEvent> _upcoming = new List<StockUpcomingEvent>();
        private readonly List<StockTip> _tips = new List<StockTip>();
        private readonly List<StockMeeting> _meetings = new List<StockMeeting>();

        public StockMarket(string countryId, double index)
        {
            CountryId = countryId;
            Index = index;
        }

        /// <summary>Por ejemplo "pais.chile".</summary>
        public string CountryId { get; }

        /// <summary>El índice de la bolsa, en puntos.</summary>
        public double Index { get; internal set; }

        /// <summary>Los cierres del índice en cada día de bolsa del último mes (los últimos cinco son esta semana).</summary>
        public IReadOnlyList<double> IndexDays => _indexDays;

        /// <summary>Los cierres del índice cada viernes del último año, del más antiguo al más nuevo.</summary>
        public IReadOnlyList<double> IndexWeeks => _indexWeeks;

        /// <summary>Cuántos días de bolsa han cerrado desde que abrió (para ubicar los hechos en los gráficos).</summary>
        public int DaysClosed { get; private set; }

        /// <summary>Los hechos de las empresas del último año, del más antiguo al más nuevo.</summary>
        public IReadOnlyList<StockMarketEvent> Events => _events;

        /// <summary>Los hechos que ya se decidieron y se informan la semana siguiente (lo saben quienes trabajan ahí).</summary>
        public IReadOnlyList<StockUpcomingEvent> Upcoming => _upcoming;

        /// <summary>Los datos que la gente le contó a alguien, de los más antiguos a los más nuevos (los que siguen abiertos con la CMF no se olvidan).</summary>
        public IReadOnlyList<StockTip> Tips => _tips;

        /// <summary>Las juntas de accionistas a las que citaron a alguien en el último año.</summary>
        public IReadOnlyList<StockMeeting> Meetings => _meetings;

        /// <summary>La fase del ciclo económico de la semana pasada, o null si aún no se movió.</summary>
        public string? PhaseId { get; internal set; }

        /// <summary>Los precios, por id del instrumento.</summary>
        public IReadOnlyDictionary<string, StockQuote> Quotes => _quotes;

        public StockQuote? Quote(string instrumentId) =>
            _quotes.TryGetValue(instrumentId, out StockQuote? quote) ? quote : null;

        internal void Add(StockQuote quote) => _quotes.Add(quote.InstrumentId, quote);

        internal void CloseIndex(double index)
        {
            Index = index;
            DaysClosed++;
            _indexDays.Add(index);
            if (_indexDays.Count > StockQuote.KeptDays)
            {
                _indexDays.RemoveAt(0);
            }
        }

        internal void CloseWeek()
        {
            ForgetOldEvents();
            _indexWeeks.Add(Index);
            if (_indexWeeks.Count > StockQuote.KeptWeeks)
            {
                _indexWeeks.RemoveAt(0);
            }

            foreach (StockQuote quote in _quotes.Values)
            {
                quote.CloseWeek();
            }
        }

        /// <summary>Anota un hecho (y olvida los de hace más de un año).</summary>
        internal void AddEvent(StockMarketEvent marketEvent)
        {
            _events.Add(marketEvent);
            ForgetOldEvents();
        }

        /// <summary>Saca los hechos que se informan esta semana y deja los que vienen después.</summary>
        internal List<StockUpcomingEvent> TakeUpcoming(GameDate week)
        {
            List<StockUpcomingEvent> now = _upcoming.Where(u => u.Date.TotalWeeks <= week.TotalWeeks).ToList();
            _upcoming.RemoveAll(u => u.Date.TotalWeeks <= week.TotalWeeks);
            return now;
        }

        internal void AddUpcoming(StockUpcomingEvent upcoming) => _upcoming.Add(upcoming);

        internal void AddTip(StockTip tip) => _tips.Add(tip);

        /// <summary>Olvida los datos de hace más de un año que ya no tienen nada pendiente con la CMF.</summary>
        internal void ForgetOldTips(GameDate week) =>
            _tips.RemoveAll(t => week.WeeksSince(t.Date) > StockQuote.KeptWeeks && (t.CaseOpened == null || t.Fine != 0));

        internal void RestoreTips(IEnumerable<StockUpcomingEvent> upcoming, IEnumerable<StockTip> tips)
        {
            _upcoming.Clear();
            _upcoming.AddRange(upcoming);
            _tips.Clear();
            _tips.AddRange(tips);
        }

        internal void AddMeeting(StockMeeting meeting) => _meetings.Add(meeting);

        /// <summary>Olvida las juntas de hace más de un año.</summary>
        internal void ForgetOldMeetings(GameDate week) => _meetings.RemoveAll(m => week.WeeksSince(m.Date) > StockQuote.KeptWeeks);

        internal void RestoreMeetings(IEnumerable<StockMeeting> meetings)
        {
            _meetings.Clear();
            _meetings.AddRange(meetings);
        }

        private void ForgetOldEvents() => _events.RemoveAll(e => DaysClosed - e.Day > StockQuote.KeptWeeks * DaysPerWeek);

        internal void RestoreEvents(int daysClosed, IEnumerable<StockMarketEvent> events)
        {
            DaysClosed = daysClosed;
            _events.Clear();
            _events.AddRange(events);
        }

        internal void Restore(IEnumerable<double> days, IEnumerable<double> weeks)
        {
            _indexDays.Clear();
            _indexDays.AddRange(days);
            _indexWeeks.Clear();
            _indexWeeks.AddRange(weeks);
        }
    }
}
