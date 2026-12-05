namespace MistakesLife.Core.Presentation
{
    /// <summary>Un mes en la línea de tu plata (D15-3h): cuánto tenías al cerrar ese mes.</summary>
    public sealed class MoneyPointView
    {
        public MoneyPointView(string month, string amountLabel, double height, bool low)
        {
            Month = month;
            AmountLabel = amountLabel;
            Height = height;
            Low = low;
        }

        /// <summary>El mes, corto: "sept".</summary>
        public string Month { get; }

        /// <summary>Lo que tenías al cerrar el mes: "$4.553.778" o "-$120.000".</summary>
        public string AmountLabel { get; }

        /// <summary>De 0 (el mes en que menos tuviste) a 1 (el mes en que más), para dibujar la línea.</summary>
        public double Height { get; }

        /// <summary>El mes en que más bajó tu plata: la línea lo marca y dice por qué.</summary>
        public bool Low { get; }
    }
}
