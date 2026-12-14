namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// Lo que el jugador elige en el estudio de MiTubo antes de publicar, en cinco toques:
    /// categoría, idea, cómo lo hace (largo y con quién), miniatura y título con sus interruptores.
    /// La pantalla lo va llenando; <see cref="MiTuboStudioRules.Publish"/> lo revisa todo.
    /// </summary>
    public sealed class MiTuboDraft
    {
        /// <summary>La categoría.</summary>
        public string CategoryId { get; set; } = string.Empty;

        /// <summary>La carta de idea.</summary>
        public string IdeaId { get; set; } = string.Empty;

        /// <summary>El largo (<see cref="MiTuboStudioRules.Forms"/>).</summary>
        public string Form { get; set; } = MiTuboStudioRules.FormLong;

        /// <summary>Con quién de tu gente lo grabas, o null si solo.</summary>
        public int? WithId { get; set; }

        /// <summary>La miniatura: 0 plano medio, 1 de cerca sonriendo, 2 cara exagerada.</summary>
        public int Thumbnail { get; set; }

        /// <summary>Letras grandes sobre la miniatura.</summary>
        public bool BigText { get; set; } = true;

        /// <summary>El título: 0 honesto, 1 con gancho, 2 clickbait.</summary>
        public int Title { get; set; }

        /// <summary>Anuncios prendidos (solo desde los 18).</summary>
        public bool Ads { get; set; }

        /// <summary>Comentarios abiertos.</summary>
        public bool CommentsOpen { get; set; } = true;

        /// <summary>Esperar a fin de mes para que salga (idea 36).</summary>
        public bool WaitMonthEnd { get; set; }
    }
}
