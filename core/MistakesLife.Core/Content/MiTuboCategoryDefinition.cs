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

        /// <summary>
        /// Para grabar videos de esta categoría en tu canal (paquete Creador de contenido), una
        /// condición del lenguaje de condiciones que la abre, opcional: sin ella está abierta. Por
        /// ejemplo deporte con <c>jugador.en_horario('actividad.deporte') >= 2</c>. Mientras no se
        /// cumple sale con candado y el texto de <see cref="OpenTextKey"/> (lo que falta).
        /// </summary>
        [JsonProperty("abrir")]
        public string? OpenCondition { get; set; }

        /// <summary>La clave del texto de lo que falta para abrirla ("Ve al gimnasio dos veces por semana").</summary>
        [JsonProperty("abrir_texto")]
        public string? OpenTextKey { get; set; }

        [JsonIgnore]
        public Scripting.Expression? CompiledOpenCondition { get; set; }

        [JsonIgnore]
        public string PackId { get; set; } = string.Empty;
    }
}
