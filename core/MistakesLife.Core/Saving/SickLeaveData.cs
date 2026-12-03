namespace MistakesLife.Core.Saving
{
    /// <summary>Una licencia médica guardada (desde la versión 66 del formato).</summary>
    internal sealed class SickLeaveData
    {
        public int Week { get; set; }

        public int Days { get; set; }

        public string CauseId { get; set; } = string.Empty;

        public int Folio { get; set; }

        public bool PrivatePlan { get; set; }

        public decimal DailyPay { get; set; }

        /// <summary>El estado del trámite (nombre de <see cref="Health.SickLeaveStatus"/>).</summary>
        public string Status { get; set; } = string.Empty;

        public int? DecidedWeek { get; set; }

        public int? AppealWeek { get; set; }

        public bool AppealWithReport { get; set; }

        public int PaidDays { get; set; }

        public bool Ended { get; set; }

        /// <summary>Si es por accidente del trabajo o de trayecto, pagada por la mutual (desde la versión 71).</summary>
        public bool WorkRelated { get; set; }
    }
}
