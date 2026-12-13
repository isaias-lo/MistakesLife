using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>Un paso de la venta de tu casa (D7b-3c): promesa, crédito del comprador, escritura; reserva, boleto.</summary>
    public sealed class HomeSaleStepDefinition
    {
        /// <summary>Id corto del paso ("promesa", "credito", "escritura", "reserva", "boleto"): da sus textos ui.vender.paso.&lt;id&gt;.</summary>
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Meses que tarda el paso.</summary>
        [JsonProperty("meses")]
        public int Months { get; set; } = 1;

        /// <summary>Si desde este paso hay multa (promesa) o seña (boleto) firmada.</summary>
        [JsonProperty("multa")]
        public bool Penalty { get; set; }

        /// <summary>Si al terminar este paso la venta se puede caer (el banco no aprueba el crédito del comprador).</summary>
        [JsonProperty("se_cae")]
        public bool CanFall { get; set; }
    }
}
