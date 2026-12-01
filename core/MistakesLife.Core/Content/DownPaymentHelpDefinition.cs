using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// "comprar.ayuda_pie" (D7b-1c2): cuando no te alcanza el pie, a quién de tu familia le puedes
    /// pedir ayuda y cuánto puede darte. Lo que da depende de su vida (si trabaja o está jubilado)
    /// y de cuánto te quiere. Los montos son estimaciones (ver SOURCES.md del país).
    /// </summary>
    public sealed class DownPaymentHelpDefinition
    {
        /// <summary>A quién se le puede pedir (roles de Mensajito: "madre", "padre").</summary>
        [JsonProperty("a_quien")]
        public List<string> Roles { get; set; } = new List<string>();

        /// <summary>Si trabaja: cuántos sueldos líquidos suyos puede darte como mucho.</summary>
        [JsonProperty("sueldos_trabaja")]
        public double WorkingSalaries { get; set; }

        /// <summary>Si está jubilado: cuántos sueldos medianos del país puede darte como mucho (lo que juntó en su vida).</summary>
        [JsonProperty("sueldos_jubilado")]
        public double RetiredSalaries { get; set; }

        /// <summary>Desde cuánto cariño te ayuda (con menos, te dice que no).</summary>
        [JsonProperty("carino_minimo")]
        public int MinAffection { get; set; }

        /// <summary>Desde cuánto cariño te da todo lo que puede (entre el mínimo y esto, la mitad).</summary>
        [JsonProperty("carino_todo")]
        public int FullAffection { get; set; }

        /// <summary>En cuántas semanas contesta (lo piensa y lo conversa).</summary>
        [JsonProperty("semanas_respuesta")]
        public int AnswerWeeks { get; set; } = 1;

        /// <summary>La meta de ahorro que se abre para juntar el pie (id de economia.bancos.ahorro.metas).</summary>
        [JsonProperty("meta")]
        public string Goal { get; set; } = string.Empty;
    }
}
