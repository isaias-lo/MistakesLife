using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Cómo funciona la terapia con psicóloga en un país (D8-4a, "terapia" en un archivo salud/ del paquete
    /// del país): de qué diagnósticos deriva tu médica, las formas de atenderse (GES, bono, particular) y
    /// cuánto avanza cada sesión. 100 de avance es el alta.
    /// </summary>
    public sealed class TherapyRulesDefinition
    {
        /// <summary>Los diagnósticos con que tu médica te deriva a psicóloga (<c>diagnostico.depresion</c>).</summary>
        [JsonProperty("diagnosticos")]
        public List<string> Diagnoses { get; set; } = new List<string>();

        /// <summary>Las formas de atenderse, en el orden en que se ofrecen.</summary>
        [JsonProperty("formas")]
        public List<TherapyFormDefinition> Forms { get; set; } = new List<TherapyFormDefinition>();

        /// <summary>Cuánto avanza cada sesión (de 0 a 100, el alta).</summary>
        [JsonProperty("avance_por_sesion")]
        public int ProgressPerSession { get; set; } = 6;

        /// <summary>Cuánto frena cada sesión cada causa del diagnóstico que sigue en tu vida (la deuda, la cesantía).</summary>
        [JsonProperty("freno_por_causa")]
        public int BrakePerCause { get; set; } = 2;

        /// <summary>Cuánto más avanza cada sesión si le contaste a alguien de tu gente (marca <c>terapia.conto</c>).</summary>
        [JsonProperty("apoyo")]
        public int Support { get; set; } = 1;

        /// <summary>Entre qué edades nace tu psicóloga [desde, hasta].</summary>
        [JsonProperty("edad_psicologa", ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<int> TherapistAges { get; set; } = new List<int> { 27, 55 };

        [JsonIgnore]
        public string PackId { get; set; } = string.Empty;

        [JsonIgnore]
        public string? CountryId { get; set; }
    }
}
