namespace MistakesLife.Core.Presentation
{
    /// <summary>Una ayuda técnica en "Tu pieza" (D8-3b parte 3): qué es, para qué sirve y en qué va.</summary>
    public sealed class DisabilityAidRowView
    {
        public DisabilityAidRowView(string id, string name, string detail, string stamp, bool have, bool canChoose)
        {
            Id = id;
            Name = name;
            Detail = detail;
            Stamp = stamp;
            Have = have;
            CanChoose = canChoose;
        }

        /// <summary>El id de la ayuda, para abrir su hoja (<see cref="LifePresenter.DisabilityAidSheet"/>).</summary>
        public string Id { get; }

        /// <summary>"Silla de ruedas".</summary>
        public string Name { get; }

        /// <summary>"Para salir de la pieza y del barrio".</summary>
        public string Detail { get; }

        /// <summary>El timbre con su estado en palabras ("Tienes", "Postulaste", "Rechazada"), o vacío si todavía no eliges.</summary>
        public string Stamp { get; }

        /// <summary>Si ya la tiene.</summary>
        public bool Have { get; }

        /// <summary>Si se puede abrir para elegir cómo conseguirla.</summary>
        public bool CanChoose { get; }
    }
}
