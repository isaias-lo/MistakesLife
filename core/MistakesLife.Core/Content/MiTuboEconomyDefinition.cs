using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Lo de MiTubo que depende del país (country.json, "economia.mitubo"): los montos con que se
    /// puede apoyar a un creador, en dinero de los paquetes (se ajustan con la inflación).
    /// </summary>
    public sealed class MiTuboEconomyDefinition
    {
        /// <summary>Los montos del botón Apoyar, de menor a mayor.</summary>
        [JsonProperty("aportes")]
        public List<decimal> Supports { get; set; } = new List<decimal>();

        /// <summary>Lo que cuesta un micrófono para grabar y transmitir (la meta de aportes del directo).</summary>
        [JsonProperty("microfono")]
        public decimal Microphone { get; set; }
    }
}
