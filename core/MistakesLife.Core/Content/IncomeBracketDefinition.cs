using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>Un tramo de <see cref="IncomeDistributionDefinition"/>: hasta cuánto llega y qué parte de los que trabajan gana eso.</summary>
    public sealed class IncomeBracketDefinition
    {
        /// <summary>Hasta dónde llega el tramo (sin incluirlo), en ingreso líquido al mes; null en el último.</summary>
        [JsonProperty("hasta")]
        public decimal? UpTo { get; set; }

        /// <summary>Qué porcentaje de los que trabajan está en este tramo (4,7 = 4,7 %).</summary>
        [JsonProperty("porcentaje", Required = Required.Always)]
        public double Percent { get; set; }
    }
}
