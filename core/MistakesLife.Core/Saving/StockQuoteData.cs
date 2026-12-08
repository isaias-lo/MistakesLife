using System.Collections.Generic;

namespace MistakesLife.Core.Saving
{
    /// <summary>El precio de un instrumento de la bolsa guardado (desde la versión 73).</summary>
    internal sealed class StockQuoteData
    {
        public string InstrumentId { get; set; } = string.Empty;

        public decimal Price { get; set; }

        public List<decimal> DayCloses { get; set; } = new List<decimal>();

        public List<decimal> WeekCloses { get; set; } = new List<decimal>();

        public int? CompanyId { get; set; }

        public int? GeneralManagerId { get; set; }

        public int? ChairId { get; set; }

        /// <summary>La última búsqueda de gerente general del jugador en esta empresa (desde la versión 101).</summary>
        public ManagerSuccessionData? Succession { get; set; }

        public decimal LastDividend { get; set; }
    }
}
