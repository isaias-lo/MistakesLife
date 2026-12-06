using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Cómo funciona la pensión de invalidez en un país (D8-3a, "invalidez" en un archivo salud/ del
    /// paquete del país). En Chile (DL 3.500): la pides en tu AFP, te evalúa la Comisión Médica
    /// Regional, que tiene 60 días para el dictamen; con 50 % o más de pérdida de capacidad de trabajo
    /// es invalidez parcial y con dos tercios o más, total; el primer dictamen es transitorio por tres
    /// años; si te la rechazan reclamas a la Comisión Médica Central dentro de 15 días hábiles. La
    /// pensión es un porcentaje de tu ingreso base si estabas cubierto por el seguro (cotizando); si
    /// no, lo que dé tu ahorro y, si es poco, la pensión básica solidaria de invalidez del Estado.
    /// Un país sin este objeto no tiene invalidez todavía.
    /// </summary>
    public sealed class DisabilityRulesDefinition
    {
        /// <summary>Desde esta edad ya no se pide: corresponde la pensión de vejez (Chile: 65).</summary>
        [JsonProperty("edad_maxima")]
        public int MaximumAge { get; set; } = 65;

        /// <summary>Pérdida de capacidad de trabajo desde la que hay invalidez parcial (Chile: 0,5).</summary>
        [JsonProperty("parcial_desde")]
        public double PartialFrom { get; set; }

        /// <summary>Pérdida desde la que la invalidez es total (Chile: dos tercios).</summary>
        [JsonProperty("total_desde")]
        public double TotalFrom { get; set; }

        /// <summary>Parte del ingreso base que paga la pensión con invalidez total, si estabas cubierto (Chile: 0,7).</summary>
        [JsonProperty("pension_total")]
        public double TotalShare { get; set; }

        /// <summary>Parte del ingreso base con invalidez parcial (Chile: 0,5).</summary>
        [JsonProperty("pension_parcial")]
        public double PartialShare { get; set; }

        /// <summary>Años de sueldos que promedia el ingreso base (Chile: 10, DL 3.500 art. 57).</summary>
        [JsonProperty("anios_ingreso_base")]
        public int IncomeBaseYears { get; set; } = 10;

        /// <summary>Sin cobertura, la parte de la pensión de tu propio ahorro que recibes con invalidez parcial (Chile: 0,7).</summary>
        [JsonProperty("sin_seguro_parcial")]
        public double UninsuredPartialShare { get; set; } = 1;

        /// <summary>La pensión básica solidaria de invalidez del Estado, al mes, en dinero del paquete; 0 si el país no tiene.</summary>
        [JsonProperty("pension_solidaria")]
        public decimal SolidarityPension { get; set; }

        /// <summary>Semanas desde que la pides hasta que te cita la comisión médica.</summary>
        [JsonProperty("cita_semanas")]
        public int HearingWeeks { get; set; }

        /// <summary>Semanas desde la comisión hasta el dictamen (Chile: 60 días, 8 semanas).</summary>
        [JsonProperty("dictamen_semanas")]
        public int RulingWeeks { get; set; }

        /// <summary>Semanas que tienes para reclamar un rechazo (Chile: 15 días hábiles, 3 semanas).</summary>
        [JsonProperty("reclamo_plazo_semanas")]
        public int AppealWindowWeeks { get; set; }

        /// <summary>Semanas que tarda la respuesta del reclamo.</summary>
        [JsonProperty("reclamo_respuesta_semanas")]
        public int AppealResponseWeeks { get; set; }

        /// <summary>Probabilidad de que la aprueben si cuentas la verdad.</summary>
        [JsonProperty("aprobacion")]
        public double Approval { get; set; }

        /// <summary>Probabilidad si te haces el fuerte delante de la comisión.</summary>
        [JsonProperty("aprobacion_fuerte")]
        public double ApprovalDownplayed { get; set; }

        /// <summary>Probabilidad si exageras lo que te pasa.</summary>
        [JsonProperty("aprobacion_exagera")]
        public double ApprovalExaggerated { get; set; }

        /// <summary>De las aprobadas, la parte que es invalidez total (el resto es parcial).</summary>
        [JsonProperty("parte_total")]
        public double TotalAmongApproved { get; set; }

        /// <summary>Probabilidad de ganar el reclamo tal como está.</summary>
        [JsonProperty("reclamo_gana")]
        public double AppealWin { get; set; }

        /// <summary>Probabilidad de ganar el reclamo con un examen nuevo.</summary>
        [JsonProperty("reclamo_gana_con_examen")]
        public double AppealWinWithExam { get; set; }

        /// <summary>Lo que cuesta el examen nuevo para reclamar, en dinero del paquete.</summary>
        [JsonProperty("precio_examen")]
        public decimal ExamPrice { get; set; }

        /// <summary>Días de cada licencia que tu médico te renueva mientras dura el trámite.</summary>
        [JsonProperty("licencia_dias")]
        public int RenewalDays { get; set; } = 30;

        /// <summary>Los diagnósticos que pueden dejar una secuela.</summary>
        [JsonProperty("causas")]
        public List<DisabilityCauseDefinition> Causes { get; set; } = new List<DisabilityCauseDefinition>();

        /// <summary>Lo que cada secuela deja hacer y lo que no (D8-3b parte 3).</summary>
        [JsonProperty("secuelas")]
        public List<DisabilitySequelDefinition> Sequels { get; set; } = new List<DisabilitySequelDefinition>();

        /// <summary>Las ayudas técnicas para vivir con una secuela (D8-3b parte 3).</summary>
        [JsonProperty("ayudas")]
        public List<DisabilityAidDefinition> Aids { get; set; } = new List<DisabilityAidDefinition>();

        /// <summary>La ayuda del Estado para comprarlas, o null si el país no la tiene.</summary>
        [JsonProperty("ayuda_estado")]
        public StateAidProgramDefinition? StateAid { get; set; }

        [JsonIgnore]
        public string PackId { get; set; } = string.Empty;

        /// <summary>El país del paquete.</summary>
        [JsonIgnore]
        public string? CountryId { get; set; }
    }
}
