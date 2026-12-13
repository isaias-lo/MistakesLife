namespace MistakesLife.Core.Presentation
{
    /// <summary>Una línea de un papel de la venta de tu casa (D7b-3c): qué es, cuánto, y si es algo que se descuenta.</summary>
    public sealed class SellLineView
    {
        public SellLineView(string title, string amount, bool bad, string note = "")
        {
            Title = title;
            Amount = amount;
            Bad = bad;
            Note = note;
        }

        public string Title { get; }

        public string Amount { get; }

        /// <summary>Si se descuenta (lo que pagas): se pinta como gasto, nunca solo con color.</summary>
        public bool Bad { get; }

        /// <summary>Una nota chica debajo (por ejemplo, la unidad del país), o vacío.</summary>
        public string Note { get; }
    }
}
