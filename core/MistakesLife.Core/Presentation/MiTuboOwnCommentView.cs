using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Un comentario en tu video, con lo que puedes hacer con él (MiTubo parte 3).</summary>
    public sealed class MiTuboOwnCommentView
    {
        /// <summary>Su posición en el video (para corazón, fijar, responder, borrar o bloquear).</summary>
        public int Index { get; set; }

        /// <summary>Quién lo escribe: MiTuboAfterRules.Kind….</summary>
        public string Kind { get; set; } = string.Empty;

        public string Author { get; set; } = string.Empty;

        /// <summary>La cara, si es de tu gente.</summary>
        public HomeMemberView? Figure { get; set; }

        /// <summary>"Tu prima", "Tu jefatura"; o "220 mil suscriptores" si es otro canal.</summary>
        public string Relation { get; set; } = string.Empty;

        /// <summary>El ícono del otro canal (su categoría), si es un canal.</summary>
        public string Icon { get; set; } = string.Empty;

        public string Text { get; set; } = string.Empty;

        public string When { get; set; } = string.Empty;

        public int Likes { get; set; }

        public bool Hearted { get; set; }

        public bool Pinned { get; set; }

        /// <summary>Lo que respondiste, o vacío.</summary>
        public string Reply { get; set; } = string.Empty;

        /// <summary>Si es feo o propaganda y todavía no lo moderaste.</summary>
        public bool ToReview { get; set; }

        /// <summary>Las opciones de la carta al tocar "Responder" (o "Revisar", si es feo o propaganda). Vacía si ya respondiste.</summary>
        public IReadOnlyList<MiTuboReplyOptionView> Options { get; set; } = new List<MiTuboReplyOptionView>();
    }
}
