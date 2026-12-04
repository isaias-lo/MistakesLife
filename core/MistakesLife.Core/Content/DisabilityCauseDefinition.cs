using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Una causa de invalidez (D8-3a): al terminar una licencia por ese diagnóstico, a veces queda una
    /// secuela que no deja volver a trabajar como antes.
    /// </summary>
    public sealed class DisabilityCauseDefinition
    {
        /// <summary>El diagnóstico de salud/ de la licencia.</summary>
        [JsonProperty("diagnostico", Required = Required.Always)]
        public string DiagnosisId { get; set; } = string.Empty;

        /// <summary>La secuela que deja, con nombre ("secuela.movilidad_reducida"): es también la clave de su texto.</summary>
        [JsonProperty("secuela", Required = Required.Always)]
        public string SequelId { get; set; } = string.Empty;

        /// <summary>Probabilidad de que la licencia termine con esa secuela.</summary>
        [JsonProperty("probabilidad", Required = Required.Always)]
        public double Chance { get; set; }
    }
}
