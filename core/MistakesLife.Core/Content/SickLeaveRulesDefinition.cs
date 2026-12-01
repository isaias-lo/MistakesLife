using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Cómo funcionan las licencias médicas en un país (D8-2a, "licencias" en un archivo salud/ del
    /// paquete del país). En Chile: el subsidio por incapacidad laboral (SIL) que paga Fonasa por la
    /// COMPIN o la isapre, los días que no se pagan en las licencias cortas, las tasas reales de
    /// rechazo y el reclamo a la COMPIN. Un país sin este objeto no da licencias todavía.
    /// </summary>
    public sealed class SickLeaveRulesDefinition
    {
        /// <summary>Días del principio que no se pagan en una licencia corta (Chile: 3).</summary>
        [JsonProperty("dias_sin_pago")]
        public int UnpaidDays { get; set; }

        /// <summary>Hasta cuántos días de licencia rige <see cref="UnpaidDays"/> (Chile: 10; desde 11 se paga todo).</summary>
        [JsonProperty("hasta_dias_sin_pago")]
        public int UnpaidUpToDays { get; set; }

        /// <summary>Meses de trabajo con cotizaciones que hacen falta para el subsidio (Chile: 3 en los últimos 6).</summary>
        [JsonProperty("meses_cotizados", Required = Required.Always)]
        public int MonthsContributed { get; set; }

        /// <summary>Probabilidad de que la previsión pública la rechace (Fonasa por la COMPIN).</summary>
        [JsonProperty("rechazo_publica", Required = Required.Always)]
        public double PublicRejection { get; set; }

        /// <summary>Probabilidad de que un plan privado la rechace (la isapre).</summary>
        [JsonProperty("rechazo_privada", Required = Required.Always)]
        public double PrivateRejection { get; set; }

        /// <summary>Semanas desde que empieza hasta que la autorizan o la rechazan.</summary>
        [JsonProperty("respuesta_semanas", Required = Required.Always)]
        public int ResponseWeeks { get; set; }

        /// <summary>Semanas que tienes para reclamar un rechazo (Chile: 15 días hábiles, 3 semanas).</summary>
        [JsonProperty("reclamo_plazo_semanas", Required = Required.Always)]
        public int AppealWindowWeeks { get; set; }

        /// <summary>Semanas desde que reclamas hasta la respuesta.</summary>
        [JsonProperty("reclamo_respuesta_semanas", Required = Required.Always)]
        public int AppealResponseWeeks { get; set; }

        /// <summary>Probabilidad de ganar el reclamo (que la autoricen después del rechazo).</summary>
        [JsonProperty("reclamo_gana", Required = Required.Always)]
        public double AppealWin { get; set; }

        /// <summary>Probabilidad de ganar el reclamo si va con un informe de tu médico.</summary>
        [JsonProperty("reclamo_gana_con_informe", Required = Required.Always)]
        public double AppealWinWithReport { get; set; }

        [JsonIgnore]
        public string PackId { get; set; } = string.Empty;

        /// <summary>El país del paquete.</summary>
        [JsonIgnore]
        public string? CountryId { get; set; }
    }
}
