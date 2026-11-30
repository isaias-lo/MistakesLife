using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Un puesto de médico en un lugar de atención (D8-1b). La persona que lo ocupa nace la primera
    /// vez que el jugador entra al lugar. Si no dice precio, cobra lo de la atención del lugar.
    /// </summary>
    public sealed class HealthDoctorDefinition
    {
        /// <summary>Lo que cobra la consulta sin bono ni plan, en dinero de los paquetes, o null.</summary>
        [JsonProperty("precio")]
        public decimal? Price { get; set; }

        /// <summary>El copago con bono de la previsión pública (su nivel en la libre elección), o null.</summary>
        [JsonProperty("bono")]
        public decimal? PublicCopay { get; set; }
    }
}
