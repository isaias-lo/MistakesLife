namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Un aviso del portal de empleo (D15-3d). No se guarda: los avisos de cada semana
    /// salen siempre iguales del generador de la partida (<see cref="JobPortalRules.Postings"/>).
    /// </summary>
    public sealed class JobPosting
    {
        public JobPosting(string id, string companyNameId, string target, string? positionId, int experienceMonths, decimal salary)
        {
            Id = id;
            CompanyNameId = companyNameId;
            Target = target;
            PositionId = positionId;
            ExperienceMonths = experienceMonths;
            Salary = salary;
        }

        /// <summary>Id del aviso: "aviso.{semana}.{n}". Postular dos veces al mismo no se puede.</summary>
        public string Id { get; }

        /// <summary>La empresa ("empresa." con su nombre en lang/).</summary>
        public string CompanyNameId { get; }

        /// <summary>El área de una carrera u oficio, o <see cref="JobSearch.AnyJob"/> para un trabajo sin carrera.</summary>
        public string Target { get; }

        /// <summary>El cargo del aviso en esa área, o null en un trabajo sin carrera.</summary>
        public string? PositionId { get; }

        /// <summary>Meses de experiencia que pide el aviso (la suma de los meses mínimos de la escalera hasta ese cargo).</summary>
        public int ExperienceMonths { get; }

        /// <summary>Sueldo bruto mensual del aviso, en dinero de los paquetes (sin el índice de precios).</summary>
        public decimal Salary { get; }
    }
}
