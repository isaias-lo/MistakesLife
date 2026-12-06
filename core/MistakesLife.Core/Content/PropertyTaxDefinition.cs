using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Un impuesto que paga el dueño de una casa (D7b-3a), en "economia.vivienda.comprar.impuestos_casa":
    /// las contribuciones en Chile (sobre el avalúo fiscal del SII, con un monto exento y tramos), el ABL de
    /// la Ciudad de Buenos Aires o el Inmobiliario de la Provincia. Se paga en los meses del año que dice,
    /// vivas ahí o no. Las cifras son reales o están marcadas como estimación en SOURCES.md del país.
    /// </summary>
    public sealed class PropertyTaxDefinition
    {
        /// <summary>El id del impuesto, que es también la línea del gasto y de la cartola ("impuesto.chile.contribuciones").</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>Las comunas donde se cobra este impuesto; vacío = en todas las del país.</summary>
        [JsonProperty("comunas")]
        public List<string> Communes { get; set; } = new List<string>();

        /// <summary>Qué parte del valor de mercado es el avalúo o la valuación fiscal (0.45 = 45 %).</summary>
        [JsonProperty("parte_avaluo")]
        public double AppraisalShare { get; set; } = 1;

        /// <summary>La parte del avalúo que no paga, en pesos del año base del paquete (Chile: el monto exento de las viviendas).</summary>
        [JsonProperty("exento")]
        public decimal Exempt { get; set; }

        /// <summary>Las tasas al año sobre lo afecto (lo que pasa del monto exento), de menor a mayor.</summary>
        [JsonProperty("tramos")]
        public List<PropertyTaxBracketDefinition> Brackets { get; set; } = new List<PropertyTaxBracketDefinition>();

        /// <summary>En qué meses del año se paga (1 a 12): cada mes paga su parte del total del año.</summary>
        [JsonProperty("meses")]
        public List<int> Months { get; set; } = new List<int>();

        /// <summary>Desde qué edad no paga la casa donde vive (Chile, Ley 21.850: 65 años); null si no hay.</summary>
        [JsonProperty("exento_desde_edad")]
        public int? ExemptFromAge { get; set; }

        /// <summary>Si no paga quien está jubilado y vive en su única casa (ABL de la Ciudad de Buenos Aires).</summary>
        [JsonProperty("exento_jubilado")]
        public bool ExemptIfRetired { get; set; }
    }
}
