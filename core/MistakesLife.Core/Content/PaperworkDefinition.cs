using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// "comprar.tramites" (D7b-2, bocetos aprobados por Isaias el 05-12-2026): lo que pasa entre que
    /// sabes cómo pagas la casa y la firma. La promesa en la notaría (dejas una garantía y te
    /// comprometes a una fecha; puedes pedir cláusulas que te protegen), la tasación del banco (puede
    /// salir más baja que el precio) y el estudio de títulos (puede encontrar un problema). Las
    /// probabilidades y la garantía son estimaciones marcadas en el SOURCES.md del país.
    /// </summary>
    public sealed class PaperworkDefinition
    {
        /// <summary>Entre cuántas semanas (mínimo y máximo) el corredor agenda la promesa después de que decides cómo pagas.</summary>
        [JsonProperty("semanas_promesa", ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<int> PromiseWeeks { get; set; } = new List<int> { 1, 2 };

        /// <summary>La garantía que se deja al firmar la promesa, como parte del precio (0.1 = 10 %).</summary>
        [JsonProperty("garantia")]
        public double Deposit { get; set; } = 0.1;

        /// <summary>Semanas que da la promesa para firmar la escritura (60 días ≈ 9 semanas).</summary>
        [JsonProperty("semanas_firmar")]
        public int SigningWeeks { get; set; } = 9;

        /// <summary>Semanas si pides un plazo más largo (90 días ≈ 13 semanas).</summary>
        [JsonProperty("semanas_firmar_largo")]
        public int LongSigningWeeks { get; set; } = 13;

        /// <summary>Qué tan seguido los dueños aceptan una cláusula que pides (0 a 1).</summary>
        [JsonProperty("acepta_clausula")]
        public double ClauseAcceptance { get; set; } = 0.6;

        /// <summary>Semanas que tardan los dueños en contestar lo que pides (por el corredor).</summary>
        [JsonProperty("semanas_respuesta")]
        public int AnswerWeeks { get; set; } = 1;

        /// <summary>Semanas que vale la preaprobación del banco (60 días ≈ 9 semanas).</summary>
        [JsonProperty("vigencia_preaprobacion")]
        public int ApprovalWeeks { get; set; } = 9;

        /// <summary>Entre cuántas semanas después de la promesa llega la tasación.</summary>
        [JsonProperty("semanas_tasacion", ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<int> AppraisalWeeks { get; set; } = new List<int> { 1, 2 };

        /// <summary>Qué tan seguido la tasación sale bajo el precio si pagaste lo que pedía el aviso.</summary>
        [JsonProperty("tasacion_baja")]
        public double LowAppraisal { get; set; }

        /// <summary>Lo mismo si el dueño te aceptó una oferta más baja (la casa ya está más cerca de lo que vale).</summary>
        [JsonProperty("tasacion_baja_negociada")]
        public double LowAppraisalNegotiated { get; set; }

        /// <summary>Cuánto bajo el precio sale una tasación baja: entre este mínimo y el máximo (0.02 = 2 %).</summary>
        [JsonProperty("baja_minima")]
        public double LowMin { get; set; } = 0.02;

        [JsonProperty("baja_maxima")]
        public double LowMax { get; set; } = 0.06;

        /// <summary>Qué tan seguido los dueños bajan el precio a lo que dio la tasación.</summary>
        [JsonProperty("acepta_rebaja")]
        public double DiscountAcceptance { get; set; } = 0.5;

        /// <summary>Entre cuántas semanas después de la tasación termina el estudio de títulos.</summary>
        [JsonProperty("semanas_titulos", ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<int> TitleWeeks { get; set; } = new List<int> { 2, 3 };

        /// <summary>Qué tan seguido el estudio de títulos de una casa usada encuentra un problema (los deptos no).</summary>
        [JsonProperty("problema_titulos")]
        public double TitleProblem { get; set; }

        /// <summary>Entre cuántas semanas los dueños arreglan el problema de los títulos si esperas.</summary>
        [JsonProperty("semanas_arreglo", ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<int> FixWeeks { get; set; } = new List<int> { 6, 10 };

        /// <summary>Con una ampliación sin recepción, el banco tasa la casa sin ella: esta parte del valor.</summary>
        [JsonProperty("valor_sin_ampliacion")]
        public double ValueWithoutExtension { get; set; } = 0.85;

        /// <summary>Entre cuántas semanas, con los papeles listos, la notaría da el día de la firma de la escritura (D7b-2a-2).</summary>
        [JsonProperty("semanas_firma", ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<int> SigningDayWeeks { get; set; } = new List<int> { 1, 2 };

        /// <summary>Cuántas semanas se corre la firma si no llegas con la plata (sin pasarse de la fecha de la promesa).</summary>
        [JsonProperty("semanas_correr_firma")]
        public int PostponeWeeks { get; set; } = 2;

        /// <summary>Entre cuántas semanas después de firmar llega el INSCRITO del Conservador.</summary>
        [JsonProperty("semanas_inscripcion", ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<int> RegistryWeeks { get; set; } = new List<int> { 2, 4 };

        /// <summary>Con cuántas semanas de anticipación el corredor avisa que la promesa está por vencer.</summary>
        [JsonProperty("aviso_semanas")]
        public int WarningWeeks { get; set; } = 1;

        /// <summary>Entre cuántas semanas después del INSCRITO el corredor entrega las llaves (D7b-2a-3).</summary>
        [JsonProperty("semanas_llaves", ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<int> KeysWeeks { get; set; } = new List<int> { 1, 2 };

        /// <summary>Con cuántos meses hay que avisarle al arrendador que te vas (D7b-2a-3); si te vas antes, pagas los que faltan.</summary>
        [JsonProperty("aviso_arriendo_meses")]
        public int LeaseNoticeMonths { get; set; } = 2;

        /// <summary>El tipo de deuda del crédito hipotecario (de "economia.deudas"), que se paga cada mes desde la firma. Null si el país no lo tiene.</summary>
        [JsonProperty("deuda_hipotecaria")]
        public string? MortgageDebt { get; set; }

        /// <summary>
        /// Lo que la casa esconde y te puede contar un vecino (D7b-2a-4, idea 10), con la probabilidad de
        /// cada cosa: "humedad", "ruido" y "deuda_gastos_comunes" (solo si la vivienda paga gastos comunes).
        /// Lo que falta para llegar a 1 es que no esconde nada.
        /// </summary>
        [JsonProperty("secretos_casa")]
        public Dictionary<string, double> Secrets { get; set; } = new Dictionary<string, double>();

        /// <summary>Cuánto cuesta arreglar la humedad al mudarse, en la unidad del país (UF).</summary>
        [JsonProperty("arreglo_humedad")]
        public decimal DampRepairUnits { get; set; }

        /// <summary>Cuánta felicidad se pierde al mudarse a una casa con ruido de los vecinos.</summary>
        [JsonProperty("ruido_felicidad")]
        public int NoiseHappiness { get; set; }

        /// <summary>Entre cuántos meses de gastos comunes deben los dueños cuando hay deuda (la deuda sigue a la vivienda).</summary>
        [JsonProperty("meses_deuda_gastos_comunes", ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<int> CommonFeesDebtMonths { get; set; } = new List<int> { 2, 8 };

        /// <summary>Cuánto cuesta el certificado de dominio vigente en el Conservador (D7b-2a-4, idea 9), en la unidad del país.</summary>
        [JsonProperty("certificado_dominio")]
        public decimal DeedCertificateUnits { get; set; }

        /// <summary>La probabilidad de que quien vende en la promesa no sea el dueño inscrito (una estafa con carnet falso).</summary>
        [JsonProperty("falso_dueno")]
        public double FakeSeller { get; set; }

        /// <summary>
        /// La reserva en un monto fijo de la unidad del país (D7b-2b: en Argentina se deja una reserva en
        /// dólares a la inmobiliaria). Si es 0, la garantía es la parte del precio de "garantia".
        /// </summary>
        [JsonProperty("garantia_unidades")]
        public decimal DepositUnits { get; set; }

        /// <summary>
        /// Los problemas que puede encontrar el estudio de títulos (o el escribano con los certificados):
        /// "ampliacion", "posesion_efectiva", "inhibicion". Vacío = los de Chile (ampliación y posesión efectiva).
        /// </summary>
        [JsonProperty("problemas_titulos_tipos")]
        public List<string> TitleProblemTypes { get; set; } = new List<string>();

        /// <summary>Si los problemas de los títulos solo aparecen en casas (en Chile) o en cualquier vivienda (la inhibición del vendedor en Argentina).</summary>
        [JsonProperty("problemas_solo_casas")]
        public bool TitleProblemsHousesOnly { get; set; } = true;

        /// <summary>
        /// La multa por dejar el alquiler antes de que termine el contrato, como parte de lo que falta pagar
        /// (D7b-2b: en Argentina el 10 % del saldo, art. 1221 del Código Civil y Comercial). Si es mayor que 0,
        /// reemplaza a los meses de aviso.
        /// </summary>
        [JsonProperty("multa_rescision")]
        public double LeaseBreakShare { get; set; }

        /// <summary>Los gastos de la firma, cada uno con su nombre (D7b-2a-2).</summary>
        [JsonProperty("gastos")]
        public List<ClosingCostDefinition> Costs { get; set; } = new List<ClosingCostDefinition>();
    }
}
