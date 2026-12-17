using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Elegir a quién va una parte de tu testamento (idea 18, boceto B, con las ideas 23 y 26): una carta por persona o
    /// fundación, con su cara, lo que es verdad de su vida y cuánto recibiría hoy. Paso 1: la libre disposición; paso 2
    /// (solo Chile): la cuarta de mejoras.
    /// </summary>
    public sealed class WillChoiceView
    {
        /// <summary>1 (la parte libre) o 2 (las mejoras).</summary>
        public int Step { get; set; }

        /// <summary>"1 de 2" o vacío si hay un solo paso.</summary>
        public string StepLabel { get; set; } = string.Empty;

        /// <summary>"¿A quién le dejas tu cuarta libre?".</summary>
        public string Question { get; set; } = string.Empty;

        /// <summary>"Hoy serían $5.803.294. Puede ser cualquiera: tu familia, un amigo o una fundación."</summary>
        public string Lead { get; set; } = string.Empty;

        /// <summary>Las cartas, en el orden en que se muestran (la familia, la pareja, las amistades, las fundaciones).</summary>
        public List<WillCardView> Cards { get; } = new List<WillCardView>();

        /// <summary>La carta que el juego recomienda (quien más te quiere), o -1. El jugador elige lo que quiera.</summary>
        public int Recommended { get; set; } = -1;

        /// <summary>"Nadie: que se reparta por ley" (en el paso 2, saltarse las mejoras).</summary>
        public string SkipLabel { get; set; } = string.Empty;
    }
}
