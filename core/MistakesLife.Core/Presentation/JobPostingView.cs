using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Un aviso del portal de empleo para la pantalla (D15-3d).</summary>
    public sealed class JobPostingView
    {
        public JobPostingView(string id, string company, string companyInitials, string title, string icon, string rubroId,
            string salary, string experience, bool meets, bool blocked, IReadOnlyList<string> reasons,
            IReadOnlyList<JobRequirementView> requirements, bool applied, bool yours)
        {
            Id = id;
            Company = company;
            CompanyInitials = companyInitials;
            Title = title;
            Icon = icon;
            RubroId = rubroId;
            Salary = salary;
            Experience = experience;
            Meets = meets;
            Blocked = blocked;
            Reasons = reasons;
            Requirements = requirements;
            Applied = applied;
            Yours = yours;
        }

        /// <summary>Id para postular (<see cref="LifePresenter.ApplyToPosting"/>).</summary>
        public string Id { get; }

        public string Company { get; }

        /// <summary>Las iniciales de la empresa para su logo ("NA" de Nodo Austral).</summary>
        public string CompanyInitials { get; }

        /// <summary>El cargo y el área ("Junior · Datos e IA") o "Puesto general".</summary>
        public string Title { get; }

        /// <summary>El ícono (emoji) del área o de la empresa, para reconocer la pega de un vistazo.</summary>
        public string Icon { get; }

        /// <summary>El rubro del aviso (<see cref="JobRubroView.Id"/>), para filtrar.</summary>
        public string RubroId { get; }

        /// <summary>Sueldo bruto mensual, en plata de hoy.</summary>
        public string Salary { get; }

        /// <summary>"Sin experiencia" o "2 años de experiencia".</summary>
        public string Experience { get; }

        /// <summary>Cumple todo lo que pide.</summary>
        public bool Meets { get; }

        /// <summary>Le falta algo que la empresa no pasa por alto (no lo van a llamar).</summary>
        public bool Blocked { get; }

        /// <summary>"Cumples lo que piden", o cada cosa que no cumple, dicha en palabras.</summary>
        public IReadOnlyList<string> Reasons { get; }

        /// <summary>Lo que pide el aviso, uno por uno, con lo que tienes tú.</summary>
        public IReadOnlyList<JobRequirementView> Requirements { get; }

        /// <summary>Ya postuló a este aviso.</summary>
        public bool Applied { get; }

        /// <summary>Es de tu carrera o de tu oficio (va arriba, en "Nuevo para ti").</summary>
        public bool Yours { get; }
    }
}
