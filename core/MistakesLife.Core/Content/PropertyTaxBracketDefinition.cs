using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>Un tramo del impuesto a la casa: la tasa al año sobre lo afecto hasta un monto (el último tramo no tiene tope).</summary>
    public sealed class PropertyTaxBracketDefinition
    {
        /// <summary>Hasta qué monto afecto rige esta tasa, en pesos del año base del paquete (null en el último tramo).</summary>
        [JsonProperty("hasta")]
        public decimal? UpTo { get; set; }

        /// <summary>La tasa al año (0.00893 = 0,893 %).</summary>
        [JsonProperty("tasa", Required = Required.Always)]
        public double Rate { get; set; }
    }
}
