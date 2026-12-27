using System;
using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Preparar un directo de MiTubo: de qué, la meta, quién modera y lo que falta para empezar.</summary>
    public sealed class MiTuboLiveSetupView
    {
        /// <summary>Las categorías abiertas (de qué puede ser el directo).</summary>
        public IReadOnlyList<MiTuboCategoryOptionView> Categories { get; internal set; } = Array.Empty<MiTuboCategoryOptionView>();

        /// <summary>La categoría elegida.</summary>
        public string CategoryId { get; internal set; } = string.Empty;

        /// <summary>El título del directo según de qué es.</summary>
        public string Title { get; internal set; } = string.Empty;

        /// <summary>Las metas; las que faltan salen cerradas y dicen qué falta.</summary>
        public IReadOnlyList<MiTuboChoiceView> Goals { get; internal set; } = Array.Empty<MiTuboChoiceView>();

        /// <summary>Quiénes te pueden ayudar a moderar.</summary>
        public IReadOnlyList<MiTuboCompanionView> Moderators { get; internal set; } = Array.Empty<MiTuboCompanionView>();

        /// <summary>El adulto que sale contigo si tienes menos de 16, o null.</summary>
        public MiTuboCompanionView? Adult { get; internal set; }

        /// <summary>La regla de edad, si le toca (vacía si no).</summary>
        public string AgeNote { get; internal set; } = string.Empty;

        /// <summary>"Avisar a tus 230 suscriptores".</summary>
        public string NotifyLabel { get; internal set; } = string.Empty;

        /// <summary>"Gasta 2 tiempos libres · te quedan 5".</summary>
        public string Cost { get; internal set; } = string.Empty;

        /// <summary>Por qué no puede empezar (vacío si puede).</summary>
        public string Blocked { get; internal set; } = string.Empty;

        /// <summary>Lo más que ha tenido mirando a la vez (vacío si es su primer directo).</summary>
        public string Best { get; internal set; } = string.Empty;

        /// <summary>Su cara.</summary>
        public HomeMemberView? Player { get; internal set; }
    }
}
