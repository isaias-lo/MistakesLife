namespace MistakesLife.Core.Saving
{
    /// <summary>Una postulación del portal de empleo guardada (desde la versión 63, D15-3d).</summary>
    internal sealed class JobApplicationData
    {
        public string PostingId { get; set; } = string.Empty;

        public string CompanyNameId { get; set; } = string.Empty;

        public string Target { get; set; } = string.Empty;

        public string? PositionId { get; set; }

        public decimal Salary { get; set; }

        public int AppliedWeek { get; set; }

        public int AnswerWeek { get; set; }

        public string Outcome { get; set; } = string.Empty;

        public bool Answered { get; set; }
    }
}
