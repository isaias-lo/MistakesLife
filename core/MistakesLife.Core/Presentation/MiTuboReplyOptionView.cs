namespace MistakesLife.Core.Presentation
{
    /// <summary>Una opción de la carta de moderar un comentario: responder de una forma, borrar o bloquear, con lo bueno y lo malo.</summary>
    public sealed class MiTuboReplyOptionView
    {
        /// <summary>Qué hace: un tono de MiTuboAfterRules.Tones, "borrar" o "bloquear".</summary>
        public string Id { get; set; } = string.Empty;

        public string Icon { get; set; } = string.Empty;

        public string Label { get; set; } = string.Empty;

        /// <summary>Lo bueno que trae.</summary>
        public string Good { get; set; } = string.Empty;

        /// <summary>Lo malo que trae.</summary>
        public string Bad { get; set; } = string.Empty;

        /// <summary>Si es la que más conviene (solo se marca con una franja de color).</summary>
        public bool Recommended { get; set; }
    }
}
