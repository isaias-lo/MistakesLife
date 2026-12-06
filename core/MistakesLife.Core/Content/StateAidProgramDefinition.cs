using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// La ayuda del Estado para comprar ayudas técnicas (D8-3b parte 3). En Chile, el programa de
    /// ayudas técnicas de Senadis: se postula una vez al año (convocatoria 2026: 5 de marzo a 7 de
    /// abril), con inscripción en el Registro Nacional de la Discapacidad, estar en el 70 % más
    /// vulnerable del Registro Social de Hogares e indicación médica.
    /// </summary>
    public sealed class StateAidProgramDefinition
    {
        /// <summary>Id y clave de texto ("programa.chile.senadis").</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>Los meses en que se puede postular (1 a 12).</summary>
        [JsonProperty("meses_postulacion", Required = Required.Always)]
        public List<int> ApplicationMonths { get; set; } = new List<int>();

        /// <summary>El mes en que llega la respuesta.</summary>
        [JsonProperty("mes_respuesta", Required = Required.Always)]
        public int AnswerMonth { get; set; }

        /// <summary>
        /// El tramo de ingresos que pide: hasta qué parte de los que trabajan en el país puede ganar
        /// menos que tú (0,7 = el 70 % más vulnerable). Se calcula con tu ingreso, como estimación del
        /// Registro Social de Hogares.
        /// </summary>
        [JsonProperty("tramo_ingresos", Required = Required.Always)]
        public double IncomeShare { get; set; }

        /// <summary>Si cumpliendo los requisitos la aprueban (hay cupos).</summary>
        [JsonProperty("aprobacion", Required = Required.Always)]
        public double Approval { get; set; }
    }
}
