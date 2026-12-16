using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Una carta de idea para grabar un video en tu canal de MiTubo (paquete Creador de contenido,
    /// boceto v3 aprobado por Isaias el 11-12-2026), en packs/*/mitubo/. Su id es la clave de su
    /// título corto; <c>&lt;id&gt;.detalle</c> dice de qué va y <c>&lt;id&gt;.titulo.0</c>,
    /// <c>.1</c> y <c>.2</c> son los tres títulos para publicarlo (honesto, con gancho y clickbait).
    /// </summary>
    public sealed class MiTuboIdeaDefinition
    {
        /// <summary>Id estable: <c>mitubo.idea.&lt;categoría&gt;.&lt;nombre&gt;</c>.</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>La categoría del video.</summary>
        [JsonProperty("categoria", Required = Required.Always)]
        public string Category { get; set; } = string.Empty;

        /// <summary>
        /// Con quién de tu gente se graba, opcional: "familia", "pareja" o "amigo". La idea solo
        /// sale si tienes a alguien así, y esa persona tiene que querer salir (le pides permiso).
        /// </summary>
        [JsonProperty("con")]
        public string? With { get; set; }

        /// <summary>Cuánta gente busca videos así, de 1 a 5 (más vistas).</summary>
        [JsonProperty("se_busca")]
        public int Demand { get; set; } = 3;

        /// <summary>Cuántos videos así hay ya, de 1 a 5 (más competencia, menos vistas).</summary>
        [JsonProperty("competencia")]
        public int Competition { get; set; } = 3;

        /// <summary>
        /// Un riesgo que avisa la carta, opcional: "privacidad" (se ve tu casa o tu vida) o
        /// "conocido" (alguien que conoces se puede reconocer). Lo cuentan las partes que siguen.
        /// </summary>
        [JsonProperty("riesgo")]
        public string? Risk { get; set; }

        [JsonIgnore]
        public string PackId { get; set; } = string.Empty;
    }
}
