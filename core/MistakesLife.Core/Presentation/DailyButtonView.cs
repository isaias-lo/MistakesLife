namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// El botón de la barra que se llama como tu vida (D16c, idea 15 aprobada por Isaias el 27-12-2026): "Colegio",
    /// "La U" o "Trabajo", según lo que haces hoy. Se arma con <see cref="LifePresenter.DailyButton"/>.
    /// </summary>
    public sealed class DailyButtonView
    {
        public const string School = "colegio";

        public const string University = "universidad";

        public const string Work = "trabajo";

        public DailyButtonView(string kind, string label, bool enabled, string? other)
        {
            Kind = kind;
            Label = label;
            Enabled = enabled;
            Other = other;
        }

        /// <summary><see cref="School"/>, <see cref="University"/> o <see cref="Work"/>: decide su dibujo y qué abre.</summary>
        public string Kind { get; }

        /// <summary>"Colegio", "La U" o "Trabajo".</summary>
        public string Label { get; }

        /// <summary>Si abre algo (antes de entrar al colegio, no).</summary>
        public bool Enabled { get; }

        /// <summary>Lo otro que también haces (estudias y trabajas a la vez), para pasar con un toque; null si es una sola cosa.</summary>
        public string? Other { get; }

        /// <summary>El grupo de la pantalla que abre: "estudios" o "trabajo".</summary>
        public string Group => GroupOf(Kind);

        /// <summary>El grupo de la pantalla de un tipo de botón.</summary>
        public static string GroupOf(string kind) => kind == Work ? "trabajo" : "estudios";
    }
}
