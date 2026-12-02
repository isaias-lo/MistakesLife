using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Una pregunta de la mini entrevista por teléfono (D15-3e, archivos de llamadas/ de un
    /// paquete). Su id es la clave de lo que pregunta quien llama. Hay tres tipos: "motivo" (por
    /// qué esa empresa, la pregunta 1), "error" (un error que cometiste y qué aprendiste, la
    /// pregunta 2: sus respuestas con "al_anotar" son errores reales del diario del jugador) y
    /// "general" (la pregunta 3 de quien no tiene un ramo con preguntas). Ver
    /// <see cref="Economy.JobCallRules"/>.
    /// </summary>
    public sealed class CallQuestionDefinition
    {
        public const string Motive = "motivo";
        public const string Mistake = "error";
        public const string General = "general";

        /// <summary>D15-3f: una pregunta de la entrevista en persona (cómo trabajas, qué te mueve).</summary>
        public const string InPerson = "presencial";

        /// <summary>D15-3f: la pretensión de renta en la entrevista en persona: cada respuesta dice cuánto pides (<c>alza</c>).</summary>
        public const string Salary = "renta";

        /// <summary>Id estable: <c>llamada.pregunta.&lt;nombre&gt;</c>.</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>"motivo", "error" o "general".</summary>
        [JsonProperty("tipo", Required = Required.Always)]
        public string Kind { get; set; } = string.Empty;

        /// <summary>Lo que el jugador puede contestar.</summary>
        [JsonProperty("respuestas", Required = Required.Always)]
        public List<CallAnswerDefinition> Answers { get; set; } = new List<CallAnswerDefinition>();

        [JsonIgnore]
        public string PackId { get; set; } = string.Empty;
    }
}
