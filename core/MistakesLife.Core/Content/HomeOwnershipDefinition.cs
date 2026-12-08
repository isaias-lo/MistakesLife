using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Un tramo de "economia.herencia.casa_propia" (herencia F2c): desde qué edad, qué parte de la gente
    /// de esa edad es dueña de la casa donde vive. Sirve para la gente que nadie juega: al morir, su casa
    /// entra a la herencia con esa probabilidad (Casen 2022 en Chile).
    /// </summary>
    public sealed class HomeOwnershipDefinition
    {
        /// <summary>Desde qué edad vale este tramo (hasta el siguiente).</summary>
        [JsonProperty("desde_edad")]
        public int FromAge { get; set; }

        /// <summary>Qué parte es dueña de su casa, de 0 a 1.</summary>
        [JsonProperty("probabilidad")]
        public double Probability { get; set; }
    }
}
