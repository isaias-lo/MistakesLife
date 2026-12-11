using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Un canal de MiTubo de alguien que no conoces (packs/*/mitubo/), con sus videos. Su id es la
    /// clave de su nombre. Son los canales grandes que salen en la portada junto a los de tu
    /// gente; sus cifras son las de un canal real de ese tamaño (ver <see cref="Devices.MiTuboRules"/>).
    /// </summary>
    public sealed class MiTuboChannelDefinition
    {
        /// <summary>Id estable: <c>mitubo.canal.&lt;nombre&gt;</c>.</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>La categoría del canal (una de las de mitubo/).</summary>
        [JsonProperty("categoria", Required = Required.Always)]
        public string Category { get; set; } = string.Empty;

        /// <summary>Cuántos suscriptores tiene.</summary>
        [JsonProperty("suscriptores")]
        public int Subscribers { get; set; }

        /// <summary>Sus videos.</summary>
        [JsonProperty("videos")]
        public List<MiTuboVideoDefinition> Videos { get; set; } = new List<MiTuboVideoDefinition>();

        [JsonIgnore]
        public string PackId { get; set; } = string.Empty;
    }
}
