using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Un remedio en las farmacias de un país (D8-E1c, idea 29, "remedios" en un archivo salud/ del
    /// paquete del país): la caja que se compra y lo que cuesta en cada forma (bioequivalente, de marca,
    /// farmacia popular). Si el consultorio lo entrega gratis, <c>en_cesfam</c> lo dice.
    /// </summary>
    public sealed class MedicineDefinition
    {
        /// <summary>Id del remedio (<c>remedio.paracetamol</c>), el mismo del diagnóstico.</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>Si la farmacia del consultorio lo entrega gratis a quien se atiende ahí.</summary>
        [JsonProperty("en_cesfam")]
        public bool AtPublicClinic { get; set; }

        /// <summary>Las formas de comprarlo, de la más barata a la más cara o en el orden del paquete.</summary>
        [JsonProperty("formas")]
        public List<MedicineFormDefinition> Forms { get; set; } = new List<MedicineFormDefinition>();

        [JsonIgnore]
        public string PackId { get; set; } = string.Empty;

        [JsonIgnore]
        public string? CountryId { get; set; }
    }
}
