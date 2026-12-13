using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Campo "economia.herencia.testamento" de country.json (idea 18): cómo se hace un testamento en el país, cuánto
    /// cuesta y qué fundaciones puede elegir el jugador para su libre disposición (idea 23).
    /// </summary>
    public sealed class WillDefinition
    {
        /// <summary>Las formas de hacerlo (Chile: ante notario; Argentina: ante escribano o de puño y letra).</summary>
        [JsonProperty("formas")]
        public List<WillFormDefinition> Forms { get; set; } = new List<WillFormDefinition>();

        /// <summary>
        /// Las fundaciones que se pueden elegir (ids con texto en las tablas de idioma, como "fundacion.ninez"). Son
        /// tipos de causa, no marcas: así nadie del mundo real queda nombrado.
        /// </summary>
        [JsonProperty("fundaciones")]
        public List<string> Foundations { get; set; } = new List<string>();

        /// <summary>La forma con ese id, o null.</summary>
        public WillFormDefinition? Form(string id) => Forms.FirstOrDefault(f => f.Id == id);
    }
}
