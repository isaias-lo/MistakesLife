using MistakesLife.Core.Scripting;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Un riesgo por hábitos de la ficha médica (archivos de salud/ de un paquete, D8-1): la
    /// alimentación, la actividad física. Se calcula con lo que el jugador ya decidió (qué compra
    /// en el súper, cómo se mueve), nunca se inventa. Su id es la clave de su nombre en lang/; las
    /// líneas que lo explican son <c>id.alto</c> e <c>id.bajo</c>.
    /// </summary>
    public sealed class HealthRiskDefinition
    {
        /// <summary>Id estable: <c>riesgo.&lt;nombre&gt;</c>.</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>Desde qué edad se mira (la ficha de un niño no habla de alcohol).</summary>
        [JsonProperty("edad_minima")]
        public int MinAge { get; set; }

        /// <summary>Cuándo el riesgo es alto (lenguaje de condiciones, sobre <c>jugador</c>).</summary>
        [JsonProperty("alto", Required = Required.Always)]
        public string High { get; set; } = string.Empty;

        [JsonIgnore]
        public Expression? CompiledHigh { get; set; }

        [JsonIgnore]
        public string PackId { get; set; } = string.Empty;
    }
}
