using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Campo "economia.ingresos_del_pais" de country.json (D15-3h4, idea 10 aprobada por Isaias el
    /// 03-12-2026): cuánto gana de verdad la gente que trabaja en el país, por tramos, según la
    /// encuesta oficial (en Chile la Encuesta Suplementaria de Ingresos del INE; en Argentina la
    /// EPH del INDEC). Con eso la liquidación dice dónde queda tu sueldo frente al país.
    /// </summary>
    public sealed class IncomeDistributionDefinition
    {
        /// <summary>Clave de texto de la fuente ("Encuesta Suplementaria de Ingresos 2025, INE").</summary>
        [JsonProperty("fuente", Required = Required.Always)]
        public string Source { get; set; } = string.Empty;

        /// <summary>
        /// Los tramos, del más bajo al más alto: cada uno va desde donde termina el anterior (el
        /// primero desde 0) hasta su <see cref="IncomeBracketDefinition.UpTo"/>, en ingreso líquido
        /// al mes y en dinero de los paquetes. El último no tiene tope.
        /// </summary>
        [JsonProperty("tramos", Required = Required.Always)]
        public List<IncomeBracketDefinition> Brackets { get; set; } = new List<IncomeBracketDefinition>();
    }
}
