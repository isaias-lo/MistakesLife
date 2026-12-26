using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>Un archivo de salud/ de un paquete (D8-1): diagnósticos de la ficha médica, riesgos por hábitos, lugares, comunas y licencias.</summary>
    public sealed class HealthContentFile
    {
        [JsonProperty("diagnosticos")]
        public List<DiagnosisDefinition> Diagnoses { get; set; } = new List<DiagnosisDefinition>();

        [JsonProperty("lugares")]
        public List<HealthPlaceDefinition> Places { get; set; } = new List<HealthPlaceDefinition>();

        [JsonProperty("comunas")]
        public List<CommuneHealthDefinition> Communes { get; set; } = new List<CommuneHealthDefinition>();

        /// <summary>Cómo funcionan las licencias médicas en el país del paquete (D8-2a), o null.</summary>
        [JsonProperty("licencias")]
        public SickLeaveRulesDefinition? SickLeave { get; set; }

        /// <summary>Cómo funciona la pensión de invalidez en el país del paquete (D8-3a), o null.</summary>
        [JsonProperty("invalidez")]
        public DisabilityRulesDefinition? Disability { get; set; }

        /// <summary>Los remedios en las farmacias del país del paquete, con sus precios (D8-E1c).</summary>
        [JsonProperty("remedios")]
        public List<MedicineDefinition> Medicines { get; set; } = new List<MedicineDefinition>();

        /// <summary>La terapia con psicóloga del país (D8-4a), o null.</summary>
        [JsonProperty("terapia")]
        public TherapyRulesDefinition? Therapy { get; set; }

        /// <summary>Cómo se llega a un embarazo y cómo sigue (D8-5a, solo en el paquete base), o null.</summary>
        [JsonProperty("fertilidad")]
        public FertilityDefinition? Fertility { get; set; }

        /// <summary>Los tratamientos de fertilidad del país (D8-5b), o null.</summary>
        [JsonProperty("tratamiento_fertilidad")]
        public FertilityCareDefinition? FertilityCare { get; set; }

        [JsonProperty("riesgos")]
        public List<HealthRiskDefinition> Risks { get; set; } = new List<HealthRiskDefinition>();
    }
}
