namespace MistakesLife.Core.Saving
{
    /// <summary>Una búsqueda de trabajo guardada (desde la versión 9).</summary>
    internal sealed class JobSearchData
    {
        public string Target { get; set; } = string.Empty;

        [System.ComponentModel.DefaultValue("Employee")]
        public string Kind { get; set; } = "Employee";

        public string? MethodId { get; set; }

        public int? ContactId { get; set; }

        public string Stage { get; set; } = string.Empty;

        public int Weeks { get; set; }

        public int Applications { get; set; }

        public int Interviews { get; set; }

        public int Rejections { get; set; }

        public bool Negotiated { get; set; }

        public double Raise { get; set; }

        /// <summary>Desde la versión 34: la empresa que lo llamó a la entrevista de ahora.</summary>
        public string? CompanyNameId { get; set; }

        /// <summary>Desde la versión 34: la última empresa que lo llamó en esta búsqueda.</summary>
        public string? LastCompanyNameId { get; set; }

        /// <summary>Desde la versión 63: el cargo del aviso del portal por el que lo llamaron.</summary>
        public string? PositionId { get; set; }

        /// <summary>Desde la versión 63: el sueldo de ese aviso.</summary>
        public decimal? PostingSalary { get; set; }

        /// <summary>Desde la versión 67: la llamada de la empresa, si la entrevista es por teléfono.</summary>
        public JobCallData? Call { get; set; }

        /// <summary>Desde la versión 69 (D15-3f).</summary>
        public JobMeetingData? Meeting { get; set; }

        public bool OfferInPerson { get; set; }

        public bool OfferByMail { get; set; }

        public bool MailPending { get; set; }

        /// <summary>Desde la versión 63: sus postulaciones en el portal de empleo.</summary>
        public System.Collections.Generic.List<JobApplicationData> PortalApplications { get; set; } = new System.Collections.Generic.List<JobApplicationData>();
    }
}
