namespace MistakesLife.Core.Saving
{
    /// <summary>Los papeles de la casa que está comprando (D7b-2), como se guardan.</summary>
    internal sealed class HomePaperworkData
    {
        public int PromiseWeek { get; set; }

        public int? ApprovalExpiresWeek { get; set; }

        public bool PromiseSigned { get; set; }

        public int? SigningDeadlineWeek { get; set; }

        public decimal Deposit { get; set; }

        public bool RefundClause { get; set; }

        public string? AskedClause { get; set; }

        public int? AnswerWeek { get; set; }

        public bool ClauseRefused { get; set; }

        public int? AppraisalWeek { get; set; }

        public decimal? AppraisalUnit { get; set; }

        public bool DiscountAsked { get; set; }

        public bool DiscountRefused { get; set; }

        public int? TitlesWeek { get; set; }

        public string? TitleProblem { get; set; }

        public bool WaitingFix { get; set; }

        public bool TitlesDone { get; set; }

        public string? Pending { get; set; }

        public int? PendingSinceWeek { get; set; }

        public int? SigningWeek { get; set; }

        public int Postponed { get; set; }

        public bool DeadlineWarned { get; set; }

        public bool Signed { get; set; }

        public decimal LoanUnits { get; set; }

        public decimal CostsPaid { get; set; }

        public int? RegistryWeek { get; set; }

        public bool Registered { get; set; }

        public int Folio { get; set; }

        public int Number { get; set; }

        /// <summary>La semana en que entregan las llaves (D7b-2a-3), o null.</summary>
        public int? KeysWeek { get; set; }

        /// <summary>El certificado de dominio y si quien vende no es el dueño (D7b-2a-4).</summary>
        public bool DeedChecked { get; set; }

        public bool FakeSeller { get; set; }
    }
}
