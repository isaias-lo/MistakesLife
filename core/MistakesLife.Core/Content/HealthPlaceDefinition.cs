using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Un lugar donde atenderse (archivos de salud/ del paquete de un país, D8-1b): el Cesfam, una
    /// consulta particular. Cada lugar tiene su atención con su precio (<c>economia.salud.atenciones</c>
    /// del país) y sus médicos, que son personas del mundo. Su id es la clave de su nombre en lang/,
    /// <c>id.descripcion</c> la de su línea, y también es el "lugar" de los momentos que pasan ahí.
    /// </summary>
    public sealed class HealthPlaceDefinition
    {
        /// <summary>Id estable: <c>lugar.salud.&lt;país&gt;.&lt;nombre&gt;</c>.</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>La atención que se paga ahí (id de <c>economia.salud.atenciones</c> del país).</summary>
        [JsonProperty("atencion", Required = Required.Always)]
        public string Service { get; set; } = string.Empty;

        /// <summary>El modelo 3D del lugar (Unity lo dibuja): "cesfam", "consulta".</summary>
        [JsonProperty("forma", Required = Required.Always)]
        public string Shape { get; set; } = string.Empty;

        /// <summary>Cuántas semanas pasan entre pedir la hora y la consulta (0: la misma semana).</summary>
        [JsonProperty("espera_semanas")]
        public int WaitWeeks { get; set; }

        /// <summary>Los médicos del lugar: uno por puesto, con lo que cobra (si cobra distinto que la atención).</summary>
        [JsonProperty("medicos", Required = Required.Always)]
        public List<HealthDoctorDefinition> Doctors { get; set; } = new List<HealthDoctorDefinition>();

        [JsonIgnore]
        public string PackId { get; set; } = string.Empty;

        /// <summary>El país del paquete del lugar.</summary>
        [JsonIgnore]
        public string? CountryId { get; set; }
    }
}
