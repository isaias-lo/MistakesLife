namespace MistakesLife.Core.Saving
{
    /// <summary>La invalidez guardada de una persona (desde la versión 75 del formato).</summary>
    internal sealed class DisabilityData
    {
        public int ProposedWeek { get; set; }

        public string CauseId { get; set; } = string.Empty;

        public string SequelId { get; set; } = string.Empty;

        /// <summary>El estado del trámite (nombre de <see cref="Health.DisabilityStatus"/>).</summary>
        public string Status { get; set; } = string.Empty;

        /// <summary>El grado (nombre de <see cref="Health.DisabilityDegree"/>).</summary>
        public string Degree { get; set; } = string.Empty;

        public bool SecondOpinion { get; set; }

        public int? ProposalWeek { get; set; }

        public int? AppliedWeek { get; set; }

        public string? Statement { get; set; }

        public int? HearingWeek { get; set; }

        public int? DecidedWeek { get; set; }

        public int? AppealWeek { get; set; }

        public bool AppealWithExam { get; set; }

        public int Folio { get; set; }

        public int LossPercent { get; set; }

        public decimal Pension { get; set; }

        public string Payer { get; set; } = string.Empty;

        /// <summary>Quien preside la comisión (desde la versión 80).</summary>
        public int? BoardDoctorId { get; set; }

        public string Step { get; set; } = string.Empty;

        /// <summary>Las ayudas técnicas (desde la versión 87), o null si no tiene.</summary>
        public System.Collections.Generic.List<DisabilityAidData>? Aids { get; set; }

        public bool JobSettled { get; set; }
    }
}
