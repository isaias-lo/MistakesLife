namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Tu ficha arriba del portal de empleo (D15-3d): con qué te presentas a los avisos.
    /// </summary>
    public sealed class JobPortalProfileView
    {
        public JobPortalProfileView(string icon, string title, string detail)
        {
            Icon = icon;
            Title = title;
            Detail = detail;
        }

        /// <summary>El ícono (emoji) de tu carrera o de tu oficio.</summary>
        public string Icon { get; }

        /// <summary>Tu título o tu cargo ("Analista programador"), o "Sin título".</summary>
        public string Title { get; }

        /// <summary>"8 meses de experiencia · Puente Alto".</summary>
        public string Detail { get; }
    }
}
