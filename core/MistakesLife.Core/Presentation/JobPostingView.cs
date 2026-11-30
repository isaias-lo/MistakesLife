using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Un aviso del portal de empleo para la pantalla (D15-3d).</summary>
    public sealed class JobPostingView
    {
        public JobPostingView(string id, string company, string title, string salary, string experience,
            bool meets, bool blocked, IReadOnlyList<string> reasons, bool applied)
        {
            Id = id;
            Company = company;
            Title = title;
            Salary = salary;
            Experience = experience;
            Meets = meets;
            Blocked = blocked;
            Reasons = reasons;
            Applied = applied;
        }

        /// <summary>Id para postular (<see cref="LifePresenter.ApplyToPosting"/>).</summary>
        public string Id { get; }

        public string Company { get; }

        /// <summary>El cargo y el área ("Junior · Datos e IA") o "Puesto general".</summary>
        public string Title { get; }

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

        /// <summary>Ya postuló a este aviso.</summary>
        public bool Applied { get; }
    }
}
