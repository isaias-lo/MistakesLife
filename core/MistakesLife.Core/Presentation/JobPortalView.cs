using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// El portal de empleo del celular para la pantalla (D15-3d): su nombre en el país
    /// (Vacante, Laburo), los avisos de la semana y tus postulaciones.
    /// </summary>
    public sealed class JobPortalView
    {
        public JobPortalView(string appId, string name, bool canApply, string? blockedNote, int left, string leftLabel,
            IReadOnlyList<JobPostingView> postings, IReadOnlyList<JobApplicationView> applications)
        {
            AppId = appId;
            Name = name;
            CanApply = canApply;
            BlockedNote = blockedNote;
            Left = left;
            LeftLabel = leftLabel;
            Postings = postings;
            Applications = applications;
        }

        public string AppId { get; }

        /// <summary>El nombre de la app en tu país.</summary>
        public string Name { get; }

        /// <summary>Si puede postular ahora (está buscando trabajo y le quedan postulaciones esta semana).</summary>
        public bool CanApply { get; }

        /// <summary>Por qué no puede postular (no está buscando, ya mandó todas), o null.</summary>
        public string? BlockedNote { get; }

        /// <summary>Postulaciones que le quedan esta semana.</summary>
        public int Left { get; }

        /// <summary>"Te quedan 7 postulaciones esta semana".</summary>
        public string LeftLabel { get; }

        /// <summary>Los avisos de esta semana, los que cumples primero.</summary>
        public IReadOnlyList<JobPostingView> Postings { get; }

        /// <summary>Tus postulaciones, la más nueva primero.</summary>
        public IReadOnlyList<JobApplicationView> Applications { get; }
    }
}
