namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Una postulación hecha en el portal de empleo (D15-3d): a qué aviso, cuándo y cómo
    /// termina. La respuesta se decide al postular (con el generador de la partida) y se
    /// sabe en <see cref="AnswerWeek"/>: antes, el jugador solo ve "enviada".
    /// </summary>
    public sealed class JobApplication
    {
        public JobApplication(string postingId, string companyNameId, string target, string? positionId, decimal salary,
            int appliedWeek, int answerWeek, JobApplicationOutcome outcome)
        {
            PostingId = postingId;
            CompanyNameId = companyNameId;
            Target = target;
            PositionId = positionId;
            Salary = salary;
            AppliedWeek = appliedWeek;
            AnswerWeek = answerWeek;
            Outcome = outcome;
        }

        public string PostingId { get; }

        public string CompanyNameId { get; }

        public string Target { get; }

        public string? PositionId { get; }

        public decimal Salary { get; }

        /// <summary>Semana (TotalWeeks) en que postuló.</summary>
        public int AppliedWeek { get; }

        /// <summary>Semana (TotalWeeks) en que se sabe la respuesta (o en que queda sin respuesta).</summary>
        public int AnswerWeek { get; set; }

        public JobApplicationOutcome Outcome { get; }

        /// <summary>Si la respuesta ya llegó (el llamado, el correo o el silencio largo).</summary>
        public bool Answered { get; set; }
    }
}
