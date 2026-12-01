using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// "comprar.ayuda_pie" (D7b-1c2): cuando no te alcanza el pie, a quién de tu familia le puedes
    /// pedir ayuda, cuánto le puedes pedir (lo eliges tú) y hasta cuánto puede darte según su vida
    /// (si trabaja o está jubilado) y cuánto te quiere. Ese tope NO tiene fuente: es una estimación
    /// (ver SOURCES.md del país), decidida así por Isaias el 01-12-2026.
    /// </summary>
    public sealed class DownPaymentHelpDefinition
    {
        /// <summary>A quién se le puede pedir (roles de Mensajito: "madre", "padre").</summary>
        [JsonProperty("a_quien")]
        public List<string> Roles { get; set; } = new List<string>();

        /// <summary>Cuánto de lo que te falta puedes pedir: lo eliges tú (1 = todo, 0.5 = la mitad, 0.25 = un cuarto).</summary>
        [JsonProperty("partes")]
        public List<double> Shares { get; set; } = new List<double>();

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
