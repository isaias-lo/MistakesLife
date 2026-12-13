using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Un video que puede subir alguien de tu gente que tiene canal (packs/*/mitubo/). Su id es la
    /// clave de su título. Sale de la categoría de su canal; cada persona no repite el mismo.
    /// </summary>
    public sealed class MiTuboPeopleVideoDefinition
    {
        /// <summary>Id estable: <c>mitubo.gente.&lt;categoría&gt;.&lt;nombre&gt;</c>.</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>La categoría.</summary>
        [JsonProperty("categoria", Required = Required.Always)]
        public string Category { get; set; } = string.Empty;

        /// <summary>Cuánto dura, en minutos.</summary>
        [JsonProperty("minutos")]
        public int Minutes { get; set; } = 8;

        [JsonIgnore]
        public string PackId { get; set; } = string.Empty;
    }
}
