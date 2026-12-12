using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>Un gasto de quien vende su casa (D7b-3c), como parte del precio: en CABA, su mitad de Sellos y los certificados.</summary>
    public sealed class HomeSaleCostDefinition
    {
        /// <summary>Id corto del gasto ("sellos", "certificados"): da su texto ui.vender.gasto.&lt;id&gt;.</summary>
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Parte del precio (0.0135 = 1,35 %).</summary>
        [JsonProperty("parte_precio")]
        public double PriceShare { get; set; }
    }
}
