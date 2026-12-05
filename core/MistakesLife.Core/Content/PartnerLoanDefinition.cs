using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// "comprar.suma_pareja" (D7b-1d-4): pedir el crédito de la casa entre los dos, con tu pareja
    /// como codeudora o cotitular. Tu pareja tiene que aceptar firmar (contesta por Mensajito según
    /// cuánto te quiere y cuánto confía en ti) y el banco la revisa igual que a ti: deudas, contrato,
    /// antigüedad y sueldo. Los montos van en la unidad de <c>comprar</c> (UF en Chile); 0 = el banco
    /// no pide ese mínimo.
    /// </summary>
    public sealed class PartnerLoanDefinition
    {
        /// <summary>Semanas que tarda tu pareja en contestarte si firma contigo.</summary>
        [JsonProperty("semanas_respuesta")]
        public int AnswerWeeks { get; set; } = 1;

        /// <summary>Semanas que esperas para volver a preguntarle si te dijo que no.</summary>
        [JsonProperty("semanas_volver_a_preguntar")]
        public int RetryWeeks { get; set; } = 8;

        /// <summary>Cuánto te tiene que querer tu pareja para firmar una deuda de años contigo (0 a 100).</summary>
        [JsonProperty("carino_minimo")]
        public int MinAffection { get; set; }

        /// <summary>Cuánto tiene que confiar en ti (0 a 100).</summary>
        [JsonProperty("confianza_minima")]
        public int MinTrust { get; set; }

        /// <summary>Si están casados o con unión civil: lo mínimo que tiene que ganar tu pareja.</summary>
        [JsonProperty("renta_pareja_con_union")]
        public decimal PartnerMinWithUnion { get; set; }

        /// <summary>Sin unión ante la ley: lo mínimo que tienes que ganar tú.</summary>
        [JsonProperty("renta_titular_sin_union")]
        public decimal OwnMinWithoutUnion { get; set; }

        /// <summary>Sin unión ante la ley: lo mínimo que tienen que ganar entre los dos.</summary>
        [JsonProperty("renta_conjunta_sin_union")]
        public decimal JointMinWithoutUnion { get; set; }
    }
}
