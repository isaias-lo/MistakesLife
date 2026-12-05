namespace MistakesLife.Core.Presentation
{
    /// <summary>Una marca sobre el gráfico de línea: en qué cierre va y qué números de "Lo que pasó" lleva.</summary>
    public sealed class MercadoChartMarkView
    {
        public MercadoChartMarkView(int index, string label)
        {
            Index = index;
            Label = label;
        }

        /// <summary>El cierre del gráfico (posición en sus valores) donde va la marca.</summary>
        public int Index { get; }

        /// <summary>El número que se escribe sobre la marca ("1", o "1 2" si ese día pasaron dos cosas).</summary>
        public string Label { get; }
    }
}
