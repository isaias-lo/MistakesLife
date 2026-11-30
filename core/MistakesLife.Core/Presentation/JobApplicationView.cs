namespace MistakesLife.Core.Presentation
{
    /// <summary>Una de tus postulaciones del portal para la pantalla (D15-3d).</summary>
    public sealed class JobApplicationView
    {
        public JobApplicationView(string company, string companyInitials, string title, string icon, string rubroId, string salary,
            string state, JobApplicationState kind, string when)
        {
            Company = company;
            CompanyInitials = companyInitials;
            Title = title;
            Icon = icon;
            RubroId = rubroId;
            Salary = salary;
            State = state;
            Kind = kind;
            When = when;
        }

        public string Company { get; }

        /// <summary>Las iniciales de la empresa para su logo.</summary>
        public string CompanyInitials { get; }

        public string Title { get; }

        /// <summary>El ícono (emoji) del área o de la empresa.</summary>
        public string Icon { get; }

        /// <summary>El rubro del aviso (<see cref="JobRubroView.Id"/>), para el color de su ícono.</summary>
        public string RubroId { get; }

        /// <summary>El sueldo del aviso, en plata de hoy.</summary>
        public string Salary { get; }

        /// <summary>"Enviada", "Te llamaron", "Descartada" o "Sin respuesta", en palabras.</summary>
        public string State { get; }

        /// <summary>El estado, para elegir la marca de la fila (nunca solo el color).</summary>
        public JobApplicationState Kind { get; }

        /// <summary>Cuándo postuló ("esta semana", "hace 3 semanas").</summary>
        public string When { get; }
    }
}
