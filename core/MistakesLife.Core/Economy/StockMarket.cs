using System.Collections.Generic;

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
