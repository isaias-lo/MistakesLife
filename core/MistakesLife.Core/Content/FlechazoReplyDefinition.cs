using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>Una respuesta del jugador a la pregunta de un match en Flechazo.</summary>
    public sealed class FlechazoReplyDefinition
    {
        /// <summary>La clave del texto.</summary>
        [JsonProperty("texto", Required = Required.Always)]
        public string Text { get; set; } = string.Empty;

        /// <summary>Cuánto cariño le suma (o le resta) a quien pregunta.</summary>
        [JsonProperty("carino")]
        public int Affection { get; set; }
    }
}
