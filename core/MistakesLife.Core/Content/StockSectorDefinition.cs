using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>Un rubro de la bolsa, por ejemplo "bolsa.rubro.bancos" (también es clave de texto).</summary>
    public sealed class StockSectorDefinition
    {
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>Su ícono (un emoji), para reconocerlo de un vistazo.</summary>
        [JsonProperty("icono")]
        public string? Icon { get; set; }
    }
}
