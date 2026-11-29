using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>Un archivo de salud/ de un paquete (D8-1): diagnósticos de la ficha médica y riesgos por hábitos.</summary>
    public sealed class HealthContentFile
    {
        [JsonProperty("diagnosticos")]
        public List<DiagnosisDefinition> Diagnoses { get; set; } = new List<DiagnosisDefinition>();

        [JsonProperty("riesgos")]
        public List<HealthRiskDefinition> Risks { get; set; } = new List<HealthRiskDefinition>();
    }
}
