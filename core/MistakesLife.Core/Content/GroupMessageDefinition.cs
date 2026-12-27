using System.Collections.Generic;
using MistakesLife.Core.Scripting;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Un mensaje del grupo "Familia" de Mensajito (idea 34, packs/*/grupo/*.json, una lista). Lo escribe alguien real
    /// de la familia del jugador que está en el grupo (<see cref="Devices.FamilyGroupRules.Members"/>): por algo que
    /// pasó ("al_anotar"), porque se acordó ("probabilidad") o como mensaje fijado ("fijar", idea 38: el horario de los
    /// fines de semana que manda tu papá o tu mamá si viven separados). Con "encuesta" votan todos (idea 36).
    /// </summary>
    public sealed class GroupMessageDefinition
    {
        /// <summary>Quiénes pueden escribir en el grupo.</summary>
        public static readonly string[] Senders = { "madre", "padre", "padrastro", "hermano", "abuelo", "pareja", "hijo" };

        [JsonIgnore]
        public string PackId { get; set; } = string.Empty;

        /// <summary>Id estable: <c>grupo.&lt;quien&gt;.&lt;nombre&gt;</c>. Es la clave del texto.</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("de", Required = Required.Always)]
        public string From { get; set; } = string.Empty;

        /// <summary>Líneas del diario del jugador que lo hacen llegar.</summary>
        [JsonProperty("al_anotar")]
        public List<string> OnJournal { get; set; } = new List<string>();

        /// <summary>La probabilidad (0 a 1) de que lo escriban en una semana en que nadie espera respuesta.</summary>
        [JsonProperty("probabilidad")]
        public double? Chance { get; set; }

        /// <summary>Cuántas veces, como mucho, llega en toda la vida. Null: las que toque, nunca antes de dos años.</summary>
        [JsonProperty("veces")]
        public int? MaxTimes { get; set; }

        [JsonProperty("condiciones")]
        public string? Conditions { get; set; }

        [JsonIgnore]
        public Expression? CompiledConditions { get; set; }

        /// <summary>Condición sobre quien escribe, con <c>persona</c>.</summary>
        [JsonProperty("condiciones_persona")]
        public string? PersonConditions { get; set; }

        [JsonIgnore]
        public Expression? CompiledPersonConditions { get; set; }

        /// <summary>Si queda arriba del grupo mientras se cumplan sus condiciones (idea 38).</summary>
        [JsonProperty("fijar")]
        public bool Pinned { get; set; }

        /// <summary>Si es una encuesta (idea 36): sus respuestas dicen "voto".</summary>
        [JsonProperty("encuesta")]
        public bool Poll { get; set; }

        /// <summary>Si después llega la foto con los que fueron (idea 36), con el texto <see cref="PhotoKey"/>.</summary>
        [JsonProperty("foto_despues")]
        public bool PhotoAfter { get; set; }

        /// <summary>Si es un mensaje reenviado muchas veces (se dibuja con su flecha).</summary>
        [JsonProperty("reenviado")]
        public bool Forwarded { get; set; }

        [JsonProperty("respuestas")]
        public List<GroupReplyDefinition> Replies { get; set; } = new List<GroupReplyDefinition>();

        /// <summary>Lo que siente quien escribió si el jugador lo leyó y no contestó (idea 37).</summary>
        [JsonProperty("si_no_respondes")]
        public ChatFeelingsDefinition? IfIgnored { get; set; }

        /// <summary>El texto del fijado mientras rige un cambio de fin de semana (idea 40).</summary>
        [JsonIgnore]
        public string ChangedKey => Id + ".cambiado";

        [JsonIgnore]
        public string PhotoKey => Id + ".foto";
    }
}
