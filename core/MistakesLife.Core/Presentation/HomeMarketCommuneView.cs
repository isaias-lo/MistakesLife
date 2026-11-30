namespace MistakesLife.Core.Presentation
{
    /// <summary>Una comuna para filtrar los avisos de venta (D7b-1a).</summary>
    public sealed class HomeMarketCommuneView
    {
        public HomeMarketCommuneView(string id, string name, bool chosen)
        {
            Id = id;
            Name = name;
            Chosen = chosen;
        }

        /// <summary>"comuna.maipu".</summary>
        public string Id { get; }

        /// <summary>"Maipú".</summary>
        public string Name { get; }

        /// <summary>Si es la que se está mirando.</summary>
        public bool Chosen { get; }
    }
}
