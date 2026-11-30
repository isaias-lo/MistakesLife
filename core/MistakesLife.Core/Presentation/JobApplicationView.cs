namespace MistakesLife.Core.Presentation
{
    /// <summary>Una de tus postulaciones del portal para la pantalla (D15-3d).</summary>
    public sealed class JobApplicationView
    {
        public JobApplicationView(string company, string title, string state, JobApplicationState kind, string when)
        {
            Company = company;
            Title = title;
            State = state;
            Kind = kind;
            When = when;
        }

        public string Company { get; }

        public string Title { get; }

        /// <summary>"Enviada", "Te llamaron", "Descartada" o "Sin respuesta", en palabras.</summary>
        public string State { get; }

        /// <summary>El estado, para elegir la marca de la fila (nunca solo el color).</summary>
        public JobApplicationState Kind { get; }

        /// <summary>Cuándo postuló ("esta semana", "hace 3 semanas").</summary>
        public string When { get; }
    }
}
