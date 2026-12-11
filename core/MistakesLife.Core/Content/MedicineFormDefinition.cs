using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Una forma de comprar un remedio (D8-E1c): <c>forma.bioequivalente</c>, <c>forma.marca</c> o
    /// <c>forma.popular</c> (la farmacia popular de la comuna, solo si tu comuna tiene una), con el
    /// precio de la caja en pesos del paquete.
    /// </summary>
    public sealed class MedicineFormDefinition
    {
        /// <summary>La farmacia popular: solo se puede si la comuna donde vives tiene una.</summary>
        public const string Popular = "forma.popular";

        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>El precio de la caja, en pesos del paquete (se lleva a hoy con el índice de precios).</summary>
        [JsonProperty("precio", Required = Required.Always)]
        public decimal Price { get; set; }
    }
}
