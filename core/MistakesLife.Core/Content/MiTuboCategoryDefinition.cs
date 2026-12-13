using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Una categoría de videos de MiTubo (packs/*/mitubo/), por ejemplo "mitubo.cat.cocina". Su id
    /// es la clave de su nombre. La portada te muestra más de lo que calza con tu vida: lo que
    /// estudias o estudiaste y donde trabajas ("carreras": ids de carrera; calza si tu carrera, tu
    /// título o tu cargo empiezan con uno), lo que ya miraste y tu forma de ser ("rasgo").
    /// </summary>
    public sealed class MiTuboCategoryDefinition
    {
        /// <summary>Id estable: <c>mitubo.cat.&lt;nombre&gt;</c>.</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>El emoji con que se reconoce (la imagen va en Resources/Iconos, como los rubros del portal de empleo).</summary>
        [JsonProperty("icono")]
        public string Icon { get; set; } = string.Empty;

        /// <summary>Carreras que la acercan: quien estudia, se tituló o trabaja en ellas ve más de esta categoría.</summary>
        [JsonProperty("carreras")]
        public List<string> Careers { get; set; } = new List<string>();

        /// <summary>
        /// Rasgo de personalidad que la acerca, opcional: "apertura", "responsabilidad",
        /// "extraversion", "amabilidad" o "neuroticismo". Quien lo tiene alto ve un poco más.
        /// </summary>
        [JsonProperty("rasgo")]
        public string? Trait { get; set; }

        [JsonIgnore]
        public string PackId { get; set; } = string.Empty;
    }
}
