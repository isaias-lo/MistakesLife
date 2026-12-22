using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Un comentario que puede dejar alguien en un video de MiTubo (packs/*/mitubo/). Su id es la
    /// clave del texto. Sin "categoria" es de los que deja tu gente en cualquier video ("¡Qué
    /// orgullo!"); con categoría, de los que deja un desconocido en un video de esa categoría.
    /// "feo" marca los comentarios desagradables y "spam" la propaganda (los que el creador modera en
    /// los comentarios de sus videos).
    /// </summary>
    public sealed class MiTuboCommentDefinition
    {
        /// <summary>Id estable: <c>mitubo.comentario.&lt;nombre&gt;</c>.</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>La categoría del video donde lo escribe un desconocido, o null si es de tu gente.</summary>
        [JsonProperty("categoria")]
        public string? Category { get; set; }

        /// <summary>Si es desagradable.</summary>
        [JsonProperty("feo")]
        public bool IsRude { get; set; }

        /// <summary>Si es propaganda o una estafa ("gana plata desde tu casa"): va sin categoría, pero no lo escribe tu gente.</summary>
        [JsonProperty("spam")]
        public bool IsSpam { get; set; }

        [JsonIgnore]
        public string PackId { get; set; } = string.Empty;
    }
}
