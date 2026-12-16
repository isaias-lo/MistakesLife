using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// El portal de empleo del celular para la pantalla (D15-3d): su nombre en el país
    /// (Vacante, Laburo), los avisos de la semana y tus postulaciones.
    /// </summary>
    public sealed class JobPortalView
    {
        public JobPortalView(string appId, string name, string brand, string place, JobPortalProfileView profile,
            bool canApply, string? blockedNote, int left, string leftLabel,
            IReadOnlyList<JobRubroView> rubros, IReadOnlyList<JobPostingView> postings, IReadOnlyList<JobApplicationView> applications,
            int called, int rejected)
        {
            AppId = appId;
            Brand = brand;
            Place = place;
            Profile = profile;
            Rubros = rubros;
            Called = called;
            Rejected = rejected;
            Name = name;
            CanApply = canApply;
            BlockedNote = blockedNote;
            Left = left;
            LeftLabel = leftLabel;
            Postings = postings;
            Applications = applications;
        }

        public string AppId { get; }

        /// <summary>
        /// Si tienes la app en el celular. Sin ella, "Tu búsqueda" abre el portal en el navegador,
        /// como una página web sencilla (acordado con Isaias el 14-12-2026): la misma cuenta y los
        /// mismos avisos, pero sin el globo de lo nuevo (la web no avisa).
        /// </summary>
        public bool Installed { get; internal set; } = true;

        /// <summary>La dirección de la página web del portal ("vacante.cl", "laburo.com.ar").</summary>
        public string WebAddress { get; internal set; } = string.Empty;

        /// <summary>Si la página web muestra la franja "Mejor en la app" (sin la app y sin haberla cerrado).</summary>
        public bool ShowAppBanner { get; internal set; }

        /// <summary>Dónde lo ves: el nombre de la app, o su dirección web si no la tienes.</summary>
        public string Where => Installed ? Name : WebAddress;

        /// <summary>El nombre de la app en tu país.</summary>
        public string Name { get; }

        /// <summary>La marca de la app en tu país ("vacante", "laburo"): sus colores y su forma.</summary>
        public string Brand { get; }

        /// <summary>Dónde buscas ("Puente Alto", "Palermo").</summary>
        public string Place { get; }

        /// <summary>Tu ficha: con qué te presentas.</summary>
        public JobPortalProfileView Profile { get; }

        /// <summary>Los rubros con avisos esta semana, el tuyo primero.</summary>
        public IReadOnlyList<JobRubroView> Rubros { get; }

        /// <summary>De tus postulaciones, cuántas te llamaron.</summary>
        public int Called { get; }

        /// <summary>De tus postulaciones, cuántas te descartaron.</summary>
        public int Rejected { get; }

        /// <summary>Si puede postular ahora (está buscando trabajo y le quedan postulaciones esta semana).</summary>
        public bool CanApply { get; }

        /// <summary>Por qué no puede postular (no está buscando, ya mandó todas), o null.</summary>
        public string? BlockedNote { get; }

        /// <summary>Postulaciones que le quedan esta semana.</summary>
        public int Left { get; }

        /// <summary>"Te quedan 7 postulaciones esta semana".</summary>
        public string LeftLabel { get; }

        /// <summary>Los avisos de esta semana: los de tu carrera primero y, dentro de cada grupo, los que cumples.</summary>
        public IReadOnlyList<JobPostingView> Postings { get; }

        /// <summary>Tus postulaciones, la más nueva primero.</summary>
        public IReadOnlyList<JobApplicationView> Applications { get; }
    }
}
