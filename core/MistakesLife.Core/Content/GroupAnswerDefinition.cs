using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Lo que contesta tu papá o tu mamá cuando le pides cambiar el fin de semana (idea 40): depende de lo que siente
    /// por ti (como en <see cref="ChatAnswerDefinition"/>) y de cuánto pasó desde el último cambio.
    /// </summary>
    public sealed class GroupAnswerDefinition : ChatAnswerDefinition
    {
        /// <summary>Semanas que tienen que haber pasado desde el último cambio que aceptó.</summary>
        [JsonProperty("semanas_desde_cambio")]
        public int WeeksSinceSwap { get; set; }

        /// <summary>Si acepta: el mensaje fijado cambia por un tiempo.</summary>
        [JsonProperty("acepta")]
        public bool Accepts { get; set; }

        [JsonProperty("animo")]
        public int Mood { get; set; }

        [JsonProperty("energia")]
        public int Energy { get; set; }
    }
}
