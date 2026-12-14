namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Un módulo de "Tu vida" (Salud, Dónde vives, Trámites...): su id, su nombre, la línea de cómo vas (idea 47),
    /// la parte del grupo donde va y, si todavía no lo tienes, lo que pide la vida real para abrirse (idea 49).
    /// </summary>
    public sealed class LifeModuleView
    {
        public LifeModuleView(string id, string title, string line, string section, string? locked, int badge)
        {
            Id = id;
            Title = title;
            Line = line;
            Section = section;
            Locked = locked;
            Badge = badge;
        }

        /// <summary>El id del módulo ("salud", "donde_vives"): Unity abre su pantalla con él.</summary>
        public string Id { get; }

        public string Title { get; }

        /// <summary>Cómo vas, en una línea ("Hora con la doctora en junio", "1 causa abierta").</summary>
        public string Line { get; }

        /// <summary>La parte del grupo ("Cuidarte", "Trámites").</summary>
        public string Section { get; }

        /// <summary>Null si ya lo tienes; si no, el requisito real ("Desde los 18").</summary>
        public string? Locked { get; }

        /// <summary>Cuántas cosas esperan aquí (el punto rojo con número, idea 46).</summary>
        public int Badge { get; }

        public bool IsOpen => Locked == null;
    }
}
