using MistakesLife.Core.Scripting;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Una cosa de tu vida que se lleva tiempo libre cada mes (la pega, el colegio, los hijos
    /// chicos, el viaje): cuándo cuenta y cuánto se lleva. Su id ("tiempo.pega") es también la
    /// clave de su nombre en lang/, y "id.detalle" la de su explicación corta.
    /// </summary>
    public sealed class FreeTimeCauseDefinition
    {
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>El dibujo chico que la acompaña en la pantalla (un emoji).</summary>
        [JsonProperty("icono")]
        public string Icon { get; set; } = string.Empty;

        /// <summary>Cuándo cuenta. Si falta, siempre.</summary>
        [JsonProperty("condiciones")]
        public string? Conditions { get; set; }

        /// <summary>Cuántos tiempos libres se lleva al mes: un número o una expresión del lenguaje.</summary>
        [JsonProperty("cuanto", Required = Required.Always)]
        public string Amount { get; set; } = string.Empty;

        [JsonIgnore]
        public Expression? CompiledConditions { get; set; }

        [JsonIgnore]
        public Expression? CompiledAmount { get; set; }
    }
}
