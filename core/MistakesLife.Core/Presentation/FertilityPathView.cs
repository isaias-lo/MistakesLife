namespace MistakesLife.Core.Presentation
{
    /// <summary>Un camino para tener un hijo cuando cuesta (D8-5c, boceto C): lo que cuesta y cuánto resulta cada intento.</summary>
    public sealed class FertilityPathView
    {
        public FertilityPathView(string id, string icon, string title, string detail, string price, string odds, string wait, bool canChoose, string why, bool recommended, bool free)
        {
            Id = id;
            Icon = icon;
            Title = title;
            Detail = detail;
            Price = price;
            Odds = odds;
            Wait = wait;
            CanChoose = canChoose;
            Why = why;
            Recommended = recommended;
            Free = free;
        }

        public string Id { get; }

        public string Icon { get; }

        public string Title { get; }

        public string Detail { get; }

        /// <summary>"Gratis" o "$1.750.000", por intento, a precios de hoy.</summary>
        public string Price { get; }

        /// <summary>"Resultan 3 de cada 10 intentos a esa edad".</summary>
        public string Odds { get; }

        /// <summary>"El primer intento es en 2 meses".</summary>
        public string Wait { get; }

        public bool CanChoose { get; }

        /// <summary>Por qué no se puede, si no se puede: "Solo con Fonasa" o "Te faltan $300.000".</summary>
        public string Why { get; }

        /// <summary>El que más resulta de los que pueden pagar (franja amarilla, sin palabras).</summary>
        public bool Recommended { get; }

        /// <summary>Si el intento no se paga.</summary>
        public bool Free { get; }
    }
}
