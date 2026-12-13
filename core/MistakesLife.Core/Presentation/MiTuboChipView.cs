namespace MistakesLife.Core.Presentation
{
    /// <summary>Una categoría de MiTubo, para los botones de arriba de la portada y lo que más ves.</summary>
    public sealed class MiTuboChipView
    {
        public MiTuboChipView(string id, string name, string icon, int percent)
        {
            Id = id;
            Name = name;
            Icon = icon;
            Percent = percent;
        }

        /// <summary>Id de la categoría (mitubo.cat.…), o vacío para "Todo" y "tu" para "Tu gente".</summary>
        public string Id { get; }

        public string Name { get; }

        /// <summary>Su emoji.</summary>
        public string Icon { get; }

        /// <summary>De cada 100 videos que viste, cuántos son de esta categoría (0 en los botones).</summary>
        public int Percent { get; }
    }
}
