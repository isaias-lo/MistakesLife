namespace MistakesLife.Core.Presentation
{
    /// <summary>Una línea del chat de un directo, lista para dibujar.</summary>
    public sealed class MiTuboLiveLineView
    {
        /// <summary>Qué es: una de las constantes <c>Line…</c> de MiTuboLiveRules.</summary>
        public string Kind { get; internal set; } = string.Empty;

        /// <summary>Quién lo dice.</summary>
        public string Author { get; internal set; } = string.Empty;

        /// <summary>Qué es tuyo (vacío si no es de tu gente).</summary>
        public string Relation { get; internal set; } = string.Empty;

        /// <summary>Su cara, si es de tu gente.</summary>
        public HomeMemberView? Figure { get; internal set; }

        /// <summary>Lo que dice.</summary>
        public string Text { get; internal set; } = string.Empty;

        /// <summary>La plata del aporte o la gente que mandó otro canal ("+42"), o vacío.</summary>
        public string Amount { get; internal set; } = string.Empty;
    }
}
