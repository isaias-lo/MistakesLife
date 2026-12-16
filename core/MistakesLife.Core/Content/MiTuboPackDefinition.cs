using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>Lo que trae un archivo de mitubo/ de un paquete: categorías, canales, videos de tu gente y comentarios.</summary>
    public sealed class MiTuboPackDefinition
    {
        [JsonProperty("categorias")]
        public List<MiTuboCategoryDefinition> Categories { get; set; } = new List<MiTuboCategoryDefinition>();

        [JsonProperty("canales")]
        public List<MiTuboChannelDefinition> Channels { get; set; } = new List<MiTuboChannelDefinition>();

        [JsonProperty("videos_gente")]
        public List<MiTuboPeopleVideoDefinition> PeopleVideos { get; set; } = new List<MiTuboPeopleVideoDefinition>();

        [JsonProperty("ideas")]
        public List<MiTuboIdeaDefinition> Ideas { get; set; } = new List<MiTuboIdeaDefinition>();

        [JsonProperty("comentarios")]
        public List<MiTuboCommentDefinition> Comments { get; set; } = new List<MiTuboCommentDefinition>();
    }
}
