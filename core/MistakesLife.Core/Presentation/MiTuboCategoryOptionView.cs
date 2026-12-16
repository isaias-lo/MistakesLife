namespace MistakesLife.Core.Presentation
{
    /// <summary>Una categoría para grabar, con por qué te conviene y sus medidores.</summary>
    public sealed class MiTuboCategoryOptionView
    {
        public MiTuboCategoryOptionView(string id, string name, string icon, string why, int demand, int competition, bool open, string lockText)
        {
            Id = id;
            Name = name;
            Icon = icon;
            Why = why;
            Demand = demand;
            Competition = competition;
            Open = open;
            LockText = lockText;
        }

        /// <summary>Id de la categoría.</summary>
        public string Id { get; }

        /// <summary>Su nombre.</summary>
        public string Name { get; }

        /// <summary>Su emoji.</summary>
        public string Icon { get; }

        /// <summary>Por qué te sale (sabes, te sale natural, es lo que ves o empiezas de cero).</summary>
        public string Why { get; }

        /// <summary>Cuánto se busca, de 1 a 5.</summary>
        public int Demand { get; }

        /// <summary>Cuánta competencia hay, de 1 a 5.</summary>
        public int Competition { get; }

        /// <summary>Si ya se puede grabar.</summary>
        public bool Open { get; }

        /// <summary>Cómo se abre, si está cerrada.</summary>
        public string LockText { get; }
    }
}
