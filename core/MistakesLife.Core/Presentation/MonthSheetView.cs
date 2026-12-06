using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La hoja del calendario del mes que empieza (D15-5e, idea 12): el mes grande, tu edad y lo
    /// que trae este mes (cumpleaños, cuotas, contratos que terminan). Solo mes y año: sin días.
    /// </summary>
    public sealed class MonthSheetView
    {
        public MonthSheetView(string key, string month, string yearLine, string heading, IReadOnlyList<(string Kind, string Text, bool Bad)> items, string empty)
        {
            Key = key;
            Month = month;
            YearLine = yearLine;
            Heading = heading;
            Items = items;
            Empty = empty;
        }

        /// <summary>Qué mes es ("27-4"), para mostrar la hoja una sola vez por mes.</summary>
        public string Key { get; }

        /// <summary>El mes, grande ("Abril").</summary>
        public string Month { get; }

        /// <summary>"Año 27 · tienes 24 años".</summary>
        public string YearLine { get; }

        /// <summary>"Este mes".</summary>
        public string Heading { get; }

        /// <summary>Lo que trae el mes: qué es ("cumple", "cuota", "termina"), su frase y si es malo.</summary>
        public IReadOnlyList<(string Kind, string Text, bool Bad)> Items { get; }

        /// <summary>Lo que dice la hoja si el mes no trae nada anotado.</summary>
        public string Empty { get; }
    }
}
