using System.Collections.Generic;

namespace MistakesLife.Core.Saving
{
    /// <summary>Una línea de la ficha médica, guardada (desde la versión 61 del formato).</summary>
    internal sealed class MedicalEntryData
    {
        public string DiagnosisId { get; set; } = string.Empty;

        public int Week { get; set; }

        public string State { get; set; } = string.Empty;

        public int? DoctorId { get; set; }

        public string? PlaceId { get; set; }

        /// <summary>Las causas que vio el médico (desde la versión 94); null si no había.</summary>
        public List<string>? Causes { get; set; }

        /// <summary>Dónde sacó el remedio (desde la versión 95); null si no lo compró.</summary>
        public string? MedicineForm { get; set; }

        /// <summary>Lo que pagó por el remedio (desde la versión 95).</summary>
        public decimal MedicinePaid { get; set; }
    }
}
