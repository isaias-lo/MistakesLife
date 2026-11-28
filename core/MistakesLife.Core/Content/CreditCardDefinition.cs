using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Una tarjeta de crédito de "economia.bancos.tarjetas" (clásica, gold, platinum, black): qué
    /// renta y qué puntaje pide, y de cuánto es el cupo. Los montos van en dinero de los paquetes.
    /// </summary>
    public sealed class CreditCardDefinition
    {
        /// <summary>Id de la tarjeta (tarjeta.chile.gold). Su nombre va en la tabla de idioma.</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>El sueldo líquido mínimo que pide.</summary>
        [JsonProperty("renta_minima")]
        public decimal MinIncome { get; set; }

        /// <summary>El puntaje que pide.</summary>
        [JsonProperty("puntaje_minimo")]
        public int MinScore { get; set; }

        /// <summary>El cupo, en veces tu sueldo líquido (1,5 = un sueldo y medio).</summary>
        [JsonProperty("cupo_veces_sueldo", Required = Required.Always)]
        public double LimitTimesIncome { get; set; }
    }
}
