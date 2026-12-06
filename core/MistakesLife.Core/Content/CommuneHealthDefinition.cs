using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// La salud en una comuna (archivos de salud/ del paquete de un país, D8-1b): cuántos años se
    /// vive ahí, con su año y su fuente. Lo que no tiene dato real queda vacío y la pantalla lo dice.
    /// </summary>
    public sealed class CommuneHealthDefinition
    {
        /// <summary>Id de la comuna (<c>comuna.chile.la_pintana</c>).</summary>
        [JsonProperty("comuna", Required = Required.Always)]
        public string CommuneId { get; set; } = string.Empty;

        /// <summary>Esperanza de vida al nacer de las mujeres de la comuna, en años, o null.</summary>
        [JsonProperty("esperanza_vida_mujeres")]
        public double? LifeExpectancyWomen { get; set; }

        /// <summary>Esperanza de vida al nacer de los hombres de la comuna, en años, o null.</summary>
        [JsonProperty("esperanza_vida_hombres")]
        public double? LifeExpectancyMen { get; set; }

        /// <summary>El último año de los datos.</summary>
        [JsonProperty("anio")]
        public int? Year { get; set; }

        /// <summary>Clave de texto de la fuente ("fuente.unholster").</summary>
        [JsonProperty("fuente")]
        public string? Source { get; set; }

        /// <summary>Si la comuna tiene farmacia popular (D8-E1c): sus vecinos compran ahí los remedios más baratos.</summary>
        [JsonProperty("farmacia_popular")]
        public bool PopularPharmacy { get; set; }

        [JsonIgnore]
        public string PackId { get; set; } = string.Empty;
    }
}
