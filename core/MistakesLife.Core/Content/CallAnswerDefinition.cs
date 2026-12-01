using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Una respuesta posible de la mini entrevista por teléfono. Su id es la clave de lo que dice
    /// el jugador; <c>id.pista</c>, si existe en lang/, la de la pista corta de qué transmite
    /// (las preguntas generales no llevan pista: tienen una respuesta mejor que las otras). Los puntos suman a la
    /// probabilidad de quedar (10 = 10 % más, como en <see cref="Economy.JobSearchRules.SuccessChance"/>).
    /// </summary>
    public sealed class CallAnswerDefinition
    {
        /// <summary>Id estable: <c>llamada.respuesta.&lt;nombre&gt;</c>.</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>Cuánto suma (o resta) a la entrevista.</summary>
        [JsonProperty("puntos")]
        public double Points { get; set; }

        /// <summary>
        /// Un rasgo de personalidad que cambia cómo suena la respuesta ("responsabilidad",
        /// "apertura", "extraversion", "amabilidad" o "neuroticismo"): suma (rasgo - 50) / 10, de
        /// -5 a +5. Por ejemplo, quien es responsable de verdad leyó bien el aviso. Opcional.
        /// </summary>
        [JsonProperty("rasgo")]
        public string? Trait { get; set; }

        /// <summary>
        /// Cuánto puede variar según quien escucha (a algunas personas les gusta la franqueza y a
        /// otras no): suma un número al azar entre -azar y +azar. Opcional.
        /// </summary>
        [JsonProperty("azar")]
        public double Spread { get; set; }

        /// <summary>
        /// En una pregunta "error": las líneas del diario que son ese error. La respuesta solo se
        /// ofrece si al jugador de verdad le pasó (regla "nada se inventa"). Vacía: siempre se ofrece.
        /// </summary>
        /// <summary>
        /// D15-3f, solo en la pretensión de renta: cuánto pides sobre el sueldo del aviso, como
        /// fracción (0,1 = un 10 % más; -0,07 = un 7 % menos). Si te ofrecen la pega, es el sueldo con que partes.
        /// </summary>
        [JsonProperty("alza")]
        public double? Raise { get; set; }

        [JsonProperty("al_anotar")]
        public List<string> OnJournal { get; set; } = new List<string>();

        [JsonIgnore]
        public string HintKey => Id + ".pista";
    }
}
