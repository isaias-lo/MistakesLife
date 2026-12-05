namespace MistakesLife.Core.Presentation
{
    /// <summary>Un movimiento de tu cuenta en la corredora: una compra, una venta o un dividendo.</summary>
    public sealed class MercadoTradeView
    {
        public MercadoTradeView(string date, string title, string detail, string amount, bool income)
        {
            Date = date;
            Title = title;
            Detail = detail;
            Amount = amount;
            Income = income;
        }

        public string Date { get; }

        /// <summary>"Compraste Banco Nacional".</summary>
        public string Title { get; }

        /// <summary>"1.000 acciones a $115 · comisión $684".</summary>
        public string Detail { get; }

        /// <summary>La plata que entró o salió de tu cuenta, con su signo.</summary>
        public string Amount { get; }

        /// <summary>Si entró plata (venta o dividendo).</summary>
        public bool Income { get; }
    }
}
