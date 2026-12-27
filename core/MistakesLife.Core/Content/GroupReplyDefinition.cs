using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Una respuesta del jugador en el grupo de su familia. Su id es la clave del texto. Lo que cambia (cariño,
    /// confianza, respeto, rencor) lo siente quien escribió el mensaje; ánimo y energía son del jugador.
    /// </summary>
    public sealed class GroupReplyDefinition : ChatFeelingsDefinition
    {
        public const string VoteYes = "si";
        public const string VoteNo = "no";

        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>En una encuesta: "si" o "no". Vacío si no es un voto.</summary>
        [JsonProperty("voto")]
        public string Vote { get; set; } = string.Empty;

        /// <summary>Lo que cambia el ánimo (felicidad) del jugador.</summary>
        [JsonProperty("animo")]
        public int Mood { get; set; }

        /// <summary>Lo que cambia la energía del jugador.</summary>
        [JsonProperty("energia")]
        public int Energy { get; set; }

        /// <summary>Si quien escribió contesta algo al tiro (texto <see cref="AnswerKey"/>).</summary>
        [JsonProperty("contesta")]
        public bool Answers { get; set; }

        [JsonIgnore]
        public string AnswerKey => Id + ".contesta";
    }
}
