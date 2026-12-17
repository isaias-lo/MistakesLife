using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Lo que pasa después de que te roban el celular (la noche, parte E2b, aprobada por Isaias el
    /// 06-12-2026): entran a tu banco, piden un crédito a tu nombre, venden tus acciones y le piden
    /// plata a tu gente; y lo que dice la ley del país para reclamar (en Chile, la Ley 20.009 con la
    /// reforma de la Ley 21.673). Campo <c>fraude</c> dentro de <c>noche</c> en country.json. Lo
    /// resuelve <see cref="Night.FraudRules"/>. Las cifras sin fuente están marcadas en SOURCES.md.
    /// </summary>
    public sealed class FraudDefinition
    {
        /// <summary>Probabilidad de que entren a tus apps si te falta el bloqueo o tus claves están en el celular.</summary>
        [JsonProperty("probabilidad_descuidado")]
        public double CarelessChance { get; set; }

        /// <summary>Probabilidad si tenías bloqueo y tus claves fuera del celular.</summary>
        [JsonProperty("probabilidad_cuidado")]
        public double CarefulChance { get; set; }

        /// <summary>Lo más que transfieren de tu cuenta (dinero de los paquetes).</summary>
        [JsonProperty("transferencia")]
        public decimal Transfer { get; set; }

        /// <summary>El crédito de consumo que piden a tu nombre (dinero de los paquetes); si el banco ofrece menos, ese.</summary>
        [JsonProperty("credito")]
        public decimal Loan { get; set; }

        /// <summary>En cuántas cuotas queda el crédito que pidieron.</summary>
        [JsonProperty("credito_meses")]
        public int LoanMonths { get; set; } = 36;

        /// <summary>Lo que le piden a tu mamá desde tu Mensajito (dinero de los paquetes).</summary>
        [JsonProperty("familia")]
        public decimal Family { get; set; }

        /// <summary>Hasta cuánto devuelve el banco apenas reclamas (en la unidad del país: 35 UF en Chile).</summary>
        [JsonProperty("umbral")]
        public decimal Threshold { get; set; }

        /// <summary>Valor de esa unidad en dinero de los paquetes (la UF).</summary>
        [JsonProperty("valor_unidad")]
        public decimal UnitValue { get; set; } = 1;

        /// <summary>Lo que cobra el abogado por defenderte si el banco te lleva al juzgado.</summary>
        [JsonProperty("abogado")]
        public decimal Lawyer { get; set; }

        /// <summary>El deducible que pagas si el seguro del celular te da otro.</summary>
        [JsonProperty("deducible_celular")]
        public decimal PhoneDeductible { get; set; }

        /// <summary>El servicio (de economia.servicios) que es el seguro del celular.</summary>
        [JsonProperty("seguro_celular")]
        public string? PhoneInsurance { get; set; }

        /// <summary>El servicio que es el seguro del banco (cubre lo que te quitan en un asalto, no los fraudes).</summary>
        [JsonProperty("seguro_banco")]
        public string? BankInsurance { get; set; }

        /// <summary>
        /// Después del robo (D8-E2d-3, idea 43): la probabilidad de recuperar tu celular cuando aparece a
        /// la venta y vas con Carabineros (estimación, en SOURCES.md).
        /// </summary>
        [JsonProperty("venta_recupera_carabineros")]
        public double SaleRecoveryPolice { get; set; }

        /// <summary>La probabilidad de recuperarlo si te juntas tú con el vendedor (estimación).</summary>
        [JsonProperty("venta_recupera_solo")]
        public double SaleRecoverySelf { get; set; }

        /// <summary>La probabilidad de que te asalte el vendedor si te juntas tú y no lo recuperas (estimación).</summary>
        [JsonProperty("venta_asalto_solo")]
        public double SaleRobberySelf { get; set; }

        /// <summary>La causa (courts/*.json) con que el banco te lleva al juzgado si alega culpa grave.</summary>
        [JsonProperty("causa", Required = Required.Always)]
        public string CourtCase { get; set; } = string.Empty;
    }
}
