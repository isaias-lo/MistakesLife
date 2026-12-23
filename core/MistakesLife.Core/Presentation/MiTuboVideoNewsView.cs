namespace MistakesLife.Core.Presentation
{
    /// <summary>Un aviso de tu video (MiTubo parte 3): alguien lo compartió o comentó, una meta, tu jefatura lo vio, otro canal comentó.</summary>
    public sealed class MiTuboVideoNewsView
    {
        /// <summary>Qué pasó (MiTuboAfterRules.News…).</summary>
        public string Kind { get; set; } = string.Empty;

        /// <summary>La cara de quien lo hizo, si es de tu gente o tu jefatura.</summary>
        public HomeMemberView? Figure { get; set; }

        /// <summary>El ícono de la categoría del otro canal, si fue un canal.</summary>
        public string Icon { get; set; } = string.Empty;

        /// <summary>El texto del aviso.</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>Cuándo: "Esta semana", "Hace 2 semanas".</summary>
        public string When { get; set; } = string.Empty;

        /// <summary>Si es una meta (franja amarilla con timbre).</summary>
        public bool IsGoal { get; set; }

        /// <summary>Si es delicado (tu jefatura lo vio): se marca para que no pase de largo.</summary>
        public bool IsHot { get; set; }

        /// <summary>Si todavía no lo habías visto.</summary>
        public bool IsNew { get; set; }
    }
}
