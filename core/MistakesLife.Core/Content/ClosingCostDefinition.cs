using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Un gasto de la firma de la casa (D7b-2a-2, "comprar.tramites.gastos"): la tasación, el estudio
    /// de títulos, el impuesto de timbres, la notaría, el Conservador. Cada uno con su nombre y su
    /// regla de cobro, en vez de un porcentaje único: un monto fijo en la unidad del país, una parte del
    /// precio o una parte del crédito, con un tope en pesos si la ley lo pone.
    /// </summary>
    public sealed class ClosingCostDefinition
    {
        /// <summary>"tasacion", "titulos", "timbres", "notaria", "conservador": su texto es "ui.tramites.gasto.&lt;id&gt;".</summary>
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Un monto fijo en la unidad del país (UF 2,5).</summary>
        [JsonProperty("unidades")]
        public decimal Units { get; set; }

        /// <summary>Una parte del precio (0.002 = 0,2 %).</summary>
        [JsonProperty("parte_precio")]
        public double PriceShare { get; set; }

        /// <summary>Una parte del crédito (0.008 = 0,8 %).</summary>
        [JsonProperty("parte_credito")]
        public double LoanShare { get; set; }

        /// <summary>El máximo en pesos que se cobra, o 0 si no tiene tope.</summary>
        [JsonProperty("tope")]
        public decimal Cap { get; set; }

        /// <summary>Si solo se cobra cuando compras con crédito (la tasación la pide el banco).</summary>
        [JsonProperty("solo_credito")]
        public bool LoanOnly { get; set; }

        /// <summary>
        /// Hasta qué precio la compra no paga este gasto, en pesos de los paquetes (se reajusta con los precios):
        /// sobre ese monto, "parte_precio" se cobra solo por lo que lo pasa (D7b-2b: el impuesto de sellos de la
        /// Ciudad de Buenos Aires con la exención de vivienda única). 0 = sin exención.
        /// </summary>
        [JsonProperty("exento_hasta")]
        public decimal ExemptUpTo { get; set; }

        /// <summary>Las comunas (o barrios) donde se cobra este gasto; vacío = en todas.</summary>
        [JsonProperty("comunas")]
        public List<string> Communes { get; set; } = new List<string>();
    }
}
