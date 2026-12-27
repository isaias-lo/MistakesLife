using System.Collections.Generic;
using MistakesLife.Core.Scripting;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Un motivo para pedir cambiar el fin de semana en el grupo de la familia (idea 40, packs/*/grupo_pedir/*.json,
    /// una lista). Se le pide a quien fijó el horario; contesta ahí mismo con la primera respuesta que calce con lo que
    /// siente y con cuánto pasó desde el último cambio. La última respuesta calza siempre.
    /// </summary>
    public sealed class GroupRequestDefinition
    {
        [JsonIgnore]
        public string PackId { get; set; } = string.Empty;

        /// <summary>Id estable: <c>grupo.pedir.&lt;motivo&gt;</c>. Es la clave de lo que escribe el jugador.</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>El motivo solo, para el botón ("Es el cumpleaños de Maite").</summary>
        [JsonIgnore]
        public string ShortKey => Id + ".corta";

        [JsonProperty("condiciones")]
        public string? Conditions { get; set; }

        [JsonIgnore]
        public Expression? CompiledConditions { get; set; }

        /// <summary>
        /// Si el motivo es el cumpleaños de un amigo de verdad: solo aparece si uno cumple años en las próximas semanas,
        /// y el texto lo nombra con "{amigo}".
        /// </summary>
        [JsonProperty("cumple_amigo")]
        public bool FriendBirthday { get; set; }

        [JsonProperty("respuestas", Required = Required.Always)]
        public List<GroupAnswerDefinition> Answers { get; set; } = new List<GroupAnswerDefinition>();
    }
}
