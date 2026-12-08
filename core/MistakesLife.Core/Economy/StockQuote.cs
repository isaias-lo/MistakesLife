using System.Collections.Generic;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// El precio de algo que se transa en la bolsa (una acción, un fondo o el dólar), cómo
    /// cerró cada día del último mes y cada viernes del último año, para dibujar sus
    /// gráficos. Las acciones de empresas también recuerdan qué empresa del mundo son y
    /// quién es su gerente general.
    /// </summary>
    public sealed class StockQuote
    {
        /// <summary>Cuántos cierres semanales se guardan: un año.</summary>
        public const int KeptWeeks = 52;

        /// <summary>
        /// Cuántos cierres diarios se guardan: un mes de bolsa (22 días, 52 semanas por 5 días
        /// entre 12 meses) más el cierre de antes, para saber cuánto cambió en el mes.
        /// </summary>
        public const int KeptDays = 23;

        private readonly List<decimal> _dayCloses = new List<decimal>();
        private readonly List<decimal> _weekCloses = new List<decimal>();

        public StockQuote(string instrumentId, decimal price)
        {
            InstrumentId = instrumentId;
            Price = price;
        }

        /// <summary>El instrumento (id de economia.bolsa.instrumentos).</summary>
        public string InstrumentId { get; }

        /// <summary>El último precio, en pesos del día.</summary>
        public decimal Price { get; internal set; }

        /// <summary>El cierre del viernes anterior (de donde parte la semana), o el precio si aún no hay.</summary>
        public decimal LastWeekClose => _weekCloses.Count >= 2 ? _weekCloses[_weekCloses.Count - 2] : Price;

        /// <summary>Los cierres de cada día de bolsa del último mes, del más antiguo al más nuevo (los últimos cinco son esta semana).</summary>
        public IReadOnlyList<decimal> DayCloses => _dayCloses;

        /// <summary>Los cierres de cada viernes del último año, del más antiguo al más nuevo.</summary>
        public IReadOnlyList<decimal> WeekCloses => _weekCloses;

        /// <summary>La empresa del mundo (solo acciones), o null.</summary>
        public int? CompanyId { get; internal set; }

        /// <summary>El gerente general, una persona del mundo (solo acciones), o null si todavía no hay.</summary>
        public int? GeneralManagerId { get; internal set; }

        /// <summary>
        /// Quien preside el directorio (Mercado parte 4b), una persona del mundo, o null si todavía
        /// nadie fue a su junta en persona. Preside la junta de accionistas.
        /// </summary>
        public int? ChairId { get; internal set; }

        /// <summary>
        /// La última búsqueda de gerente general en la que compitió el jugador (Mercado parte 4c), o
        /// null si nunca. Queda después de decidida, hasta la próxima.
        /// </summary>
        public ManagerSuccession? Succession { get; internal set; }

        /// <summary>El último dividendo por acción que pagó (0 si nunca).</summary>
        public decimal LastDividend { get; internal set; }

        /// <summary>Cuánto cambió el último día de bolsa (0.02 = subió 2 %).</summary>
        public double DayChange
        {
            get
            {
                int n = _dayCloses.Count;
                decimal before = n >= 2 ? _dayCloses[n - 2] : LastWeekClose;
                return n == 0 || before == 0 ? 0 : (double)(_dayCloses[n - 1] / before) - 1;
            }
        }

        /// <summary>Cuánto cambió en el año (desde el cierre semanal más antiguo guardado).</summary>
        public double YearChange => _weekCloses.Count < 2 || _weekCloses[0] == 0 ? 0 : (double)(Price / _weekCloses[0]) - 1;

        /// <summary>Cierra un día de bolsa (y olvida el día que ya pasó hace más de un mes).</summary>
        internal void Close(decimal price)
        {
            Price = price;
            _dayCloses.Add(price);
            if (_dayCloses.Count > KeptDays)
            {
                _dayCloses.RemoveAt(0);
            }
        }

        /// <summary>Cierra la semana: anota el cierre del viernes.</summary>
        internal void CloseWeek()
        {
            _weekCloses.Add(Price);
            if (_weekCloses.Count > KeptWeeks)
            {
                _weekCloses.RemoveAt(0);
            }
        }

        internal void Restore(IEnumerable<decimal> dayCloses, IEnumerable<decimal> weekCloses)
        {
            _dayCloses.Clear();
            _dayCloses.AddRange(dayCloses);
            _weekCloses.Clear();
            _weekCloses.AddRange(weekCloses);
        }
    }
}
