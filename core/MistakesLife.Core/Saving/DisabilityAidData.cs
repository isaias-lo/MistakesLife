namespace MistakesLife.Core.Saving
{
    /// <summary>Una ayuda técnica guardada de la invalidez (desde la versión 87 del formato).</summary>
    internal sealed class DisabilityAidData
    {
        public string AidId { get; set; } = string.Empty;

        public string Way { get; set; } = string.Empty;

        public int RequestedWeek { get; set; }

        /// <summary>El estado (nombre de <see cref="Health.DisabilityAidStatus"/>).</summary>
        public string Status { get; set; } = string.Empty;

        public int? AppliedWeek { get; set; }

        public int? GotWeek { get; set; }

        public string RejectionReason { get; set; } = string.Empty;
    }
}
