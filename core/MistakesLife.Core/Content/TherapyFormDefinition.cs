using MistakesLife.Core.Scripting;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Una forma de ir a la psicóloga (D8-4a): por GES con copago al mes, con bono de Fonasa o particular,
    /// cada una con su precio, sus sesiones al mes y quién la puede usar.
    /// </summary>
    public sealed class TherapyFormDefinition
    {
        /// <summary>Id de la forma (<c>terapia.ges</c>); su texto va en lang y su detalle en <c>&lt;id&gt;.detalle</c>.</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>Condición para poder usarla (por ejemplo, no tener isapre). Vacía: todos.</summary>
        [JsonProperty("pide")]
        public string? When { get; set; }

        /// <summary>Lo que se paga al mes, con todas sus sesiones (el copago GES).</summary>
        [JsonProperty("precio_mes")]
        public decimal MonthPrice { get; set; }

        /// <summary>Lo que se paga por cada sesión (bono o particular).</summary>
        [JsonProperty("precio_sesion")]
        public decimal SessionPrice { get; set; }

        /// <summary>Cuántas sesiones hay al mes.</summary>
        [JsonProperty("sesiones_mes")]
        public int SessionsPerMonth { get; set; } = 2;

        /// <summary>Dónde son las sesiones (un lugar con nombre).</summary>
        [JsonProperty("lugar")]
        public string? Place { get; set; }

        [JsonIgnore]
        public Expression? CompiledWhen { get; set; }
    }
}
