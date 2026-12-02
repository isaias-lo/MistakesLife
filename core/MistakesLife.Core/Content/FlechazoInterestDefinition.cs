using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Un gusto que se muestra en los perfiles de Flechazo (archivos de flechazo/ de un paquete),
    /// por ejemplo "gusto.trekking". Su id es la clave de su nombre. Un match pregunta por uno de
    /// sus gustos ("pregunta") y el jugador elige qué contestar ("respuestas", cada una con cuánto
    /// cariño le suma o le resta). Si tiene "actividad", el jugador también tiene ese gusto cuando
    /// la hace en su horario: los gustos en común suben la probabilidad de match. Ver
    /// <see cref="Devices.FlechazoRules"/>.
    /// </summary>
    public sealed class FlechazoInterestDefinition
    {
        /// <summary>Cuántas respuestas tiene cada pregunta.</summary>
        public const int Replies = 3;

        /// <summary>Id estable: <c>gusto.&lt;nombre&gt;</c>.</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>El ícono (un emoji, dibujado con Twemoji) que va junto al nombre.</summary>
        [JsonProperty("icono")]
        public string? Icon { get; set; }

        /// <summary>Si se indica, quien hace esta actividad en su horario tiene este gusto.</summary>
        [JsonProperty("actividad")]
        public string? Activity { get; set; }

        /// <summary>La clave de lo que te pregunta un match sobre este gusto.</summary>
        [JsonProperty("pregunta", Required = Required.Always)]
        public string Question { get; set; } = string.Empty;

        /// <summary>Lo que el jugador puede contestar (exactamente <see cref="Replies"/>).</summary>
        [JsonProperty("respuestas")]
        public List<FlechazoReplyDefinition> Answers { get; set; } = new List<FlechazoReplyDefinition>();

        [JsonIgnore]
        public string PackId { get; set; } = string.Empty;
    }
}
