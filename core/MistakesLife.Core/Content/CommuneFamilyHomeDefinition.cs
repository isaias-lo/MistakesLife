using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// En qué vivienda vive una familia de la comuna según el nivel de su hogar (campo "casa_familia"
    /// de la comuna, D7a-5f): hasta ese nivel, esa vivienda. Así la casa donde naces y creces se ve
    /// por dentro con el interior de esa vivienda, y en la calle es tu casa.
    /// </summary>
    public sealed class CommuneFamilyHomeDefinition
    {
        /// <summary>Hasta qué nivel del hogar (0 a 100, incluido) se vive en esta vivienda.</summary>
        [JsonProperty("hasta_nivel", Required = Required.Always)]
        public int UpToLevel { get; set; }

        /// <summary>La vivienda (id de economia.vivienda.tipos del país: "vivienda.casa_villa").</summary>
        [JsonProperty("vivienda", Required = Required.Always)]
        public string Dwelling { get; set; } = string.Empty;
    }
}
