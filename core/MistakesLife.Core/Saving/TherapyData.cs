using System.Collections.Generic;

namespace MistakesLife.Core.Saving
{
    /// <summary>Una terapia con psicóloga guardada (desde la versión 120 del formato).</summary>
    internal sealed class TherapyData
    {
        public string FormId { get; set; } = string.Empty;

        public int TherapistId { get; set; }

        public string DiagnosisId { get; set; } = string.Empty;

        public int StartWeek { get; set; }

        public int Sessions { get; set; }

        public int Progress { get; set; }

        public int? EndWeek { get; set; }

        public string? EndReason { get; set; }

        /// <summary>Cada mes: [semana, sesiones, ánimo] (idea 72).</summary>
        public List<int[]>? Months { get; set; }
    }
}
