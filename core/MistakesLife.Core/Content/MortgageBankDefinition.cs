using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Un banco que da créditos hipotecarios en el país (D7b-1c), en <c>economia.vivienda.comprar.bancos</c>:
    /// su tasa, el puntaje que pide, si pide contrato y en cuántas semanas contesta la preaprobación.
    /// Lo demás (el pie, la parte del sueldo, los meses en el trabajo) es igual en todos los bancos del país.
    /// </summary>
    public sealed class MortgageBankDefinition
    {
        /// <summary>El banco de <c>economia.bancos</c> ("banco.chile.pacifico").</summary>
        [JsonProperty("banco", Required = Required.Always)]
        public string BankId { get; set; } = string.Empty;

        /// <summary>La tasa al año del crédito en la unidad del país (0.04 = 4 % en UF).</summary>
        [JsonProperty("tasa_anual", Required = Required.Always)]
        public double AnnualRate { get; set; }

        /// <summary>
        /// La tasa si te pagan el sueldo en ese banco (con contrato y la cuenta ahí). Sin el dato,
        /// el banco cobra lo mismo a todos.
        /// </summary>
        [JsonProperty("tasa_con_sueldo")]
        public double? SalaryRate { get; set; }

        /// <summary>La tasa si la vivienda queda en una de <see cref="LocalCommunes"/> (la línea de un banco de la ciudad).</summary>
        [JsonProperty("tasa_en_comunas")]
        public double? LocalRate { get; set; }

        /// <summary>Las comunas (o barrios) donde vale <see cref="LocalRate"/>.</summary>
        [JsonProperty("comunas")]
        public List<string> LocalCommunes { get; set; } = new List<string>();

        /// <summary>El puntaje de crédito mínimo (el mismo que usan los créditos de consumo).</summary>
        [JsonProperty("puntaje_minimo")]
        public int MinScore { get; set; }

        /// <summary>Si pide contrato de trabajo (no presta a quien trabaja por su cuenta con boletas).</summary>
        [JsonProperty("pide_contrato")]
        public bool NeedsContract { get; set; }

        /// <summary>Cuántas semanas, como mucho, demora en contestar la preaprobación (desde 1).</summary>
        [JsonProperty("semanas_respuesta")]
        public int AnswerWeeks { get; set; } = 2;
    }
}
