using MistakesLife.Core.Scripting;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Una causa de un diagnóstico (enfermedades comunes, parte 1, aprobadas por Isaias el
    /// 06-12-2026): algo de la vida del jugador que sube el riesgo de enfermarse de eso, como cargar
    /// peso en la pega o andar sin energía. Su id es la clave de lo que dice la médica cuando la ve
    /// (<c>causa.pega_de_carga</c>) y <c>id.bien</c> la de cuando está bien.
    /// </summary>
    public sealed class DiagnosisCauseDefinition
    {
        /// <summary>Id estable: <c>causa.&lt;nombre&gt;</c>.</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>Cuándo la tiene (lenguaje de condiciones, sobre <c>jugador</c> y <c>mundo</c>).</summary>
        [JsonProperty("si", Required = Required.Always)]
        public string When { get; set; } = string.Empty;

        /// <summary>
        /// Por cuánto multiplica el riesgo cuando la tiene (2 = el doble). Sale de un estudio o
        /// queda marcado como estimación en SOURCES.md.
        /// </summary>
        [JsonProperty("por", Required = Required.Always)]
        public double Factor { get; set; } = 1;

        /// <summary>
        /// Si protege en vez de pesar (por menos de 1, D8-4b: lo que aprendiste en terapia). Una causa que
        /// protege no tiene texto <c>.bien</c>: la médica la nombra con ✓ solo cuando la tienes.
        /// </summary>
        [JsonIgnore]
        public bool Protects => Factor < 1;

        [JsonIgnore]
        public Expression? CompiledWhen { get; set; }
    }
}
