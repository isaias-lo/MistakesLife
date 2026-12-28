namespace MistakesLife.Core.Presentation
{
    /// <summary>Tu mes en una frase: lo que te queda (o te falta) después de lo que se va, con su barra.</summary>
    public sealed class MoneyMonthView
    {
        public MoneyMonthView(string title, string note, double goneShare, bool isShort)
        {
            Title = title;
            Note = note;
            GoneShare = goneShare;
            Short = isShort;
        }

        /// <summary>"Al mes te quedan $210.000".</summary>
        public string Title { get; }

        /// <summary>"Al mes te quedan", sin el monto; vacío si no te entra nada.</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>Lo que te queda o te falta, solo el monto.</summary>
        public string Amount { get; set; } = string.Empty;

        /// <summary>"Se van $640.000".</summary>
        public string GoneLabel { get; set; } = string.Empty;

        /// <summary>"de los $850.000 que te entran".</summary>
        public string IncomeLabel { get; set; } = string.Empty;

        /// <summary>"Se van $640.000 de los $850.000 que te entran".</summary>
        public string Note { get; }

        /// <summary>Cuánto de lo que te entra se va, de 0 a 1; -1 si no te entra nada (sin barra).</summary>
        public double GoneShare { get; }

        /// <summary>Si se va más de lo que te entra.</summary>
        public bool Short { get; }
    }
}
