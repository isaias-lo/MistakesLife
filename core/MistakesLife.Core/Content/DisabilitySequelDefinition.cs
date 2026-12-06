using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Lo que una secuela deja hacer y lo que no (D8-3b parte 3, idea 9): fichas que salen de la
    /// descripción de la secuela ("te cuesta caminar y estar mucho rato de pie").
    /// </summary>
    public sealed class DisabilitySequelDefinition
    {
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>Claves de texto de lo que puedes hacer.</summary>
        [JsonProperty("puedes")]
        public List<string> Can { get; set; } = new List<string>();

        /// <summary>Claves de texto de lo que no puedes hacer.</summary>
        [JsonProperty("no_puedes")]
        public List<string> Cannot { get; set; } = new List<string>();

        /// <summary>Riesgo al año de caerte en la casa con esta secuela, sin ayudas.</summary>
        [JsonProperty("caidas_al_ano")]
        public double YearlyFallRisk { get; set; }
    }
}
