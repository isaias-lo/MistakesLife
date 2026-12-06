namespace MistakesLife.Core.Presentation
{
    /// <summary>Un hecho de una empresa en la lista "Lo que pasó", con el número de su marca en el gráfico.</summary>
    public sealed class MercadoEventView
    {
        public MercadoEventView(string number, string date, string title, string news, MercadoChangeView change)
        {
            Number = number;
            Date = date;
            Title = title;
            News = news;
            Change = change;
        }

        /// <summary>El número de su marca en el gráfico ("1").</summary>
        public string Number { get; }

        public string Date { get; }

        /// <summary>"Huelga".</summary>
        public string Title { get; }

        /// <summary>"El sindicato de Celulosa Biobío votó la huelga...".</summary>
        public string News { get; }

        /// <summary>Cuánto cambió el precio ese día, con flecha y palabra.</summary>
        public MercadoChangeView Change { get; }
    }
}
