using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// El gráfico de línea de un periodo (la semana, el mes o el año), como en las apps de
    /// bolsa: los cierres en orden, cuánto cambió de punta a punta (con flecha y palabra) y el
    /// más alto y el más bajo escritos, para que se lea también sin mirar la línea.
    /// </summary>
    public sealed class MercadoChartView
    {
        public MercadoChartView(string name, string changeTitle, IReadOnlyList<double> values, MercadoChangeView change, string rangeLabel,
            IReadOnlyList<MercadoChartMarkView> marks, IReadOnlyList<MercadoEventView> events)
        {
            Name = name;
            ChangeTitle = changeTitle;
            Values = values;
            Change = change;
            RangeLabel = rangeLabel;
            Marks = marks;
            Events = events;
        }

        /// <summary>"Semana", "Mes" o "Año" (el botón para elegirlo).</summary>
        public string Name { get; }

        /// <summary>"En la semana", "En el mes" o "En el año".</summary>
        public string ChangeTitle { get; }

        /// <summary>Los cierres del periodo, del más antiguo al más nuevo: el primero es de donde parte.</summary>
        public IReadOnlyList<double> Values { get; }

        /// <summary>Cuánto cambió del primer cierre al último.</summary>
        public MercadoChangeView Change { get; }

        /// <summary>"Máx. $181,20 · Mín. $176,00".</summary>
        public string RangeLabel { get; }

        /// <summary>Las marcas de los hechos de la empresa en este periodo (vacío en el índice).</summary>
        public IReadOnlyList<MercadoChartMarkView> Marks { get; }

        /// <summary>Lo que pasó en este periodo, del más antiguo al más nuevo, con el número de su marca.</summary>
        public IReadOnlyList<MercadoEventView> Events { get; }
    }
}
