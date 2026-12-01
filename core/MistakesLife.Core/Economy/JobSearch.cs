namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// La búsqueda de trabajo de un personaje: qué busca, cómo lo busca y cómo le va.
    /// La empieza el jugador con los eventos (jugador.postular_en y
    /// jugador.buscar_trabajo); <see cref="JobSearchSystem"/> la hace avanzar cada
    /// semana y <see cref="JobSearchRules"/> resuelve entrevistas y ofertas.
    /// </summary>
    public sealed class JobSearch
    {
        /// <summary>Lo que busca quien no apunta a un área de su carrera.</summary>
        public const string AnyJob = "cualquier_trabajo";

        public JobSearch(string target)
        {
            Target = target;
        }

        /// <summary>Un área de su carrera ("carrera.software.area.qa") o <see cref="AnyJob"/>.</summary>
        public string Target { get; set; }

        /// <summary>Si busca en un área de su carrera.</summary>
        public bool TargetsArea => Target != AnyJob;

        /// <summary>Con qué contrato busca en su área (por ejemplo, a honorarios). Fuera de su carrera, siempre con contrato.</summary>
        public JobKind Kind { get; set; } = JobKind.Employee;

        /// <summary>La forma de buscar del país ("busqueda.forma.portales"), o null si todavía no elige.</summary>
        public string? MethodId { get; set; }

        /// <summary>El conocido que lo recomienda (con la forma que necesita contacto), o null.</summary>
        public int? ContactId { get; set; }

        public JobSearchStage Stage { get; set; } = JobSearchStage.Searching;

        /// <summary>Semanas que lleva buscando desde que eligió cómo.</summary>
        public int Weeks { get; set; }

        /// <summary>Postulaciones que ha mandado.</summary>
        public int Applications { get; set; }

        /// <summary>Entrevistas a las que lo han llamado.</summary>
        public int Interviews { get; set; }

        /// <summary>Entrevistas en que no quedó.</summary>
        public int Rejections { get; set; }

        /// <summary>
        /// La empresa que lo llamó a la entrevista de ahora (y que le hace la oferta): un id
        /// "empresa." con su nombre en lang/, o null si no hay entrevista o el país no tiene nombres.
        /// En los textos de la búsqueda, {empresa} dice su nombre.
        /// </summary>
        public string? CompanyNameId { get; set; }

        /// <summary>La última empresa que lo llamó en esta búsqueda, para que la próxima sea otra.</summary>
        public string? LastCompanyNameId { get; set; }

        /// <summary>Si ya pidió más sueldo por la oferta actual.</summary>
        public bool Negotiated { get; set; }

        /// <summary>Cuánto más paga la oferta después de negociar (0.08 = 8 % más), o 0.</summary>
        public double Raise { get; set; }

        /// <summary>D15-3d: el cargo del aviso al que postuló en el portal (null si lo llamaron por otra forma de buscar).</summary>
        public string? PositionId { get; set; }

        /// <summary>D15-3d: el sueldo del aviso del portal (la oferta parte de ahí), o null.</summary>
        public decimal? PostingSalary { get; set; }

        /// <summary>
        /// D15-3e: la llamada de la empresa por un aviso del portal, mientras la entrevista o la
        /// oferta son por teléfono (o la llamada quedó perdida); null si no. Ver <see cref="JobCallRules"/>.
        /// </summary>
        public JobCall? Call { get; set; }

        /// <summary>D15-3f: la cita a la entrevista en persona en la oficina (null si no hay).</summary>
        public JobMeeting? Meeting { get; set; }

        /// <summary>D15-3f: la oferta te la hacen en persona, al final de la entrevista (empresas chicas).</summary>
        public bool OfferInPerson { get; set; }

        /// <summary>D15-3f: la oferta llega como carta oferta por correo y se responde por correo (empresas grandes).</summary>
        public bool OfferByMail { get; set; }

        /// <summary>D15-3f: viene un correo en camino (la carta oferta o la respuesta a pedir más): llega la semana siguiente.</summary>
        public bool MailPending { get; set; }

        /// <summary>D15-3d: las postulaciones hechas en el portal de empleo, la más vieja primero.</summary>
        public System.Collections.Generic.List<JobApplication> PortalApplications { get; } = new System.Collections.Generic.List<JobApplication>();
    }
}
