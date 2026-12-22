using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// "Tu video" (MiTubo parte 3, después de subir): el contador grande, los avisos apilados, los
    /// comentarios con sus filtros y las estadísticas. Si nadie lo vio, lo que puedes hacer.
    /// </summary>
    public sealed class MiTuboVideoPageView
    {
        /// <summary>La posición del video en tu canal.</summary>
        public int Index { get; set; }

        public MiTuboOwnCardView Card { get; set; } = null!;

        /// <summary>"Recién subido", "Juntando vistas · semana 2 de 4", "Ya no junta vistas", "Sale en marzo".</summary>
        public string Status { get; set; } = string.Empty;

        /// <summary>Las vistas en grande.</summary>
        public string ViewsBig { get; set; } = string.Empty;

        public int Likes { get; set; }

        public int Comments { get; set; }

        /// <summary>"+12" suscriptores que trajo.</summary>
        public string Subscribers { get; set; } = string.Empty;

        public IReadOnlyList<MiTuboVideoNewsView> News { get; set; } = new List<MiTuboVideoNewsView>();

        public IReadOnlyList<MiTuboOwnCommentView> CommentList { get; set; } = new List<MiTuboOwnCommentView>();

        /// <summary>Cuántos son de tu gente y cuántos están por revisar (para los filtros).</summary>
        public int PeopleCount { get; set; }

        public int ReviewCount { get; set; }

        /// <summary>"Los comentarios están cerrados" o vacío.</summary>
        public string Closed { get; set; } = string.Empty;

        /// <summary>Si casi nadie lo vio (y ya salió): se muestra qué hacer.</summary>
        public bool Nobody { get; set; }

        /// <summary>A quiénes se lo puedes mandar por Mensajito.</summary>
        public IReadOnlyList<MiTuboContactView> ShareTo { get; set; } = new List<MiTuboContactView>();

        /// <summary>Si todavía le puedes cambiar la miniatura.</summary>
        public bool CanChangeThumbnail { get; set; }

        public MiTuboStatsView Stats { get; set; } = new MiTuboStatsView();
    }
}
