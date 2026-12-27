namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una puerta de tu banco (D15-3h3, idea 3A aprobada por Isaias el 03-12-2026): una parte del
    /// banco con su nombre y un solo dato de hoy, para saber qué hay detrás antes de entrar.
    /// </summary>
    public sealed class BankDoorView
    {
        /// <summary>Lo que entra y sale del mes.</summary>
        public const string Movements = "movimientos";

        /// <summary>La cartola, mes a mes.</summary>
        public const string Statement = "cartola";

        /// <summary>Tu puntaje.</summary>
        public const string Score = "puntaje";

        /// <summary>El crédito de consumo y las tarjetas.</summary>
        public const string Credit = "credito";

        /// <summary>Tu reclamo por fraude (Ley 21.673).</summary>
        public const string Claim = "reclamo";

        /// <summary>Las tarjetas de crédito, directo.</summary>
        public const string Cards = "tarjetas";

        /// <summary>Tus metas de ahorro.</summary>
        public const string Savings = "ahorro";

        /// <summary>El dividendo de tu casa: al día o atrasado, con el camino al remate (D7b-3d).</summary>
        public const string Dividend = "dividendo";

        public BankDoorView(string id, string title, string fact, bool bad)
        {
            Id = id;
            Title = title;
            Fact = fact;
            Bad = bad;
        }

        /// <summary>Una de las constantes de arriba.</summary>
        public string Id { get; }

        /// <summary>"Tu puntaje".</summary>
        public string Title { get; }

        /// <summary>El dato de hoy: "655 · Buen pagador".</summary>
        public string Fact { get; }

        /// <summary>Si el dato es malo (estás en el registro, tienes una cuota atrasada): va en rojo y con su palabra.</summary>
        public bool Bad { get; }
    }
}
