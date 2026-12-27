using MistakesLife.Core.Scripting;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Un camino de tratamiento cuando cuesta tener un hijo (D8-5b): el programa público, el bono a precio fijo o
    /// la clínica particular, cada uno con su precio por intento, su espera y su técnica.
    /// </summary>
    public sealed class FertilityPathDefinition
    {
        /// <summary>Id del camino (<c>tratamiento.chile.publico</c>); su texto va en lang y su detalle en <c>&lt;id&gt;.detalle</c>.</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>Condición para poder usarlo (por ejemplo, estar en Fonasa). Vacía: todos.</summary>
        [JsonProperty("pide")]
        public string? When { get; set; }

        /// <summary>Lo que se paga por cada intento (en dinero del año base de los paquetes).</summary>
        [JsonProperty("precio")]
        public decimal Price { get; set; }

        /// <summary>Meses de espera hasta cada intento (la lista del hospital o el mes que toma la clínica).</summary>
        [JsonProperty("espera_meses")]
        public int WaitMonths { get; set; } = 1;

        /// <summary>La técnica: <c>inseminacion</c> o <c>in_vitro</c>.</summary>
        [JsonProperty("tecnica", Required = Required.Always)]
        public string Technique { get; set; } = string.Empty;

        /// <summary>Dónde se hace (un lugar con nombre).</summary>
        [JsonProperty("lugar")]
        public string? Place { get; set; }

        /// <summary>Si es con semen de donante (para dos mamás). Los demás caminos son para una pareja de hombre y mujer.</summary>
        [JsonProperty("donante")]
        public bool Donor { get; set; }

        [JsonIgnore]
        public Expression? CompiledWhen { get; set; }
    }
}
