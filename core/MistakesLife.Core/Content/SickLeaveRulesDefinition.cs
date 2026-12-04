using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Cómo funcionan las licencias médicas en un país (D8-2a, "licencias" en un archivo salud/ del
    /// paquete del país). En Chile: el subsidio por incapacidad laboral (SIL) que paga Fonasa por la
    /// COMPIN o la isapre, los días que no se pagan en las licencias cortas, las tasas reales de
    /// rechazo y el reclamo a la COMPIN. En Argentina (D8-2d): la licencia la paga tu empleador como
    /// tu sueldo de siempre, sin revisión (Ley de Contrato de Trabajo, art. 208). Un país sin este
    /// objeto no da licencias todavía. Los datos del trámite (rechazo, reclamo, respuesta) solo hacen
    /// falta si no paga el empleador.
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
        [JsonProperty("meses_cotizados")]
        public int MonthsContributed { get; set; }

        /// <summary>Probabilidad de que la previsión pública la rechace (Fonasa por la COMPIN).</summary>
        [JsonProperty("rechazo_publica")]
        public double PublicRejection { get; set; }

        /// <summary>Probabilidad de que un plan privado la rechace (la isapre).</summary>
        [JsonProperty("rechazo_privada")]
        public double PrivateRejection { get; set; }

        /// <summary>Semanas desde que empieza hasta que la autorizan o la rechazan.</summary>
        [JsonProperty("respuesta_semanas")]
        public int ResponseWeeks { get; set; }

        /// <summary>Semanas que tienes para reclamar un rechazo (Chile: 15 días hábiles, 3 semanas).</summary>
        [JsonProperty("reclamo_plazo_semanas")]
        public int AppealWindowWeeks { get; set; }

        /// <summary>Semanas desde que reclamas hasta la respuesta.</summary>
        [JsonProperty("reclamo_respuesta_semanas")]
        public int AppealResponseWeeks { get; set; }

        /// <summary>Probabilidad de ganar el reclamo (que la autoricen después del rechazo).</summary>
        [JsonProperty("reclamo_gana")]
        public double AppealWin { get; set; }

        /// <summary>Probabilidad de ganar el reclamo si va con un informe de tu médico.</summary>
        [JsonProperty("reclamo_gana_con_informe")]
        public double AppealWinWithReport { get; set; }

        /// <summary>
        /// Si la licencia la paga el empleador como sueldo (Argentina, LCT art. 208): queda aceptada
        /// al tiro con el certificado médico, no hay subsidio aparte ni revisión, y el sueldo sigue
        /// llegando completo hasta <see cref="PaidMonths"/>.
        /// </summary>
        [JsonProperty("paga_empleador")]
        public bool EmployerPays { get; set; }

        /// <summary>Meses que el empleador sigue pagando el sueldo con menos antigüedad (Argentina: 3).</summary>
        [JsonProperty("meses_pagados")]
        public int PaidMonths { get; set; }

        /// <summary>Meses que paga con la antigüedad de <see cref="SeniorityYears"/> o más (Argentina: 6).</summary>
        [JsonProperty("meses_pagados_antiguedad")]
        public int PaidMonthsSenior { get; set; }

        /// <summary>Años de antigüedad desde los que rige <see cref="PaidMonthsSenior"/> (Argentina: 5).</summary>
        [JsonProperty("anios_antiguedad")]
        public int SeniorityYears { get; set; }

        /// <summary>Por cuánto se multiplican esos meses con cargas de familia: pareja o hijos menores (Argentina: 2).</summary>
        [JsonProperty("por_cargas_de_familia")]
        public int FamilyFactor { get; set; } = 1;

        /// <summary>Si a honorarios (monotributo, boleta) también hay licencia pagada. Chile sí (Ley 21.133); Argentina no.</summary>
        [JsonProperty("cubre_honorarios")]
        public bool CoversFreelance { get; set; } = true;

        [JsonIgnore]
        public string PackId { get; set; } = string.Empty;

        /// <summary>El país del paquete.</summary>
        [JsonIgnore]
        public string? CountryId { get; set; }
    }
}
