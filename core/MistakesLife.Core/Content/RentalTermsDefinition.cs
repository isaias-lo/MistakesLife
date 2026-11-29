using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Campo "economia.vivienda.arrendar" de country.json (D7a): lo que piden para arrendar una
    /// vivienda de un aviso y lo que cuesta entrar, como en la vida real del país. En Chile, la
    /// corredora pide contrato y liquidaciones, ganar unas 3 veces el arriendo y no estar en DICOM;
    /// al firmar se paga la garantía, el primer mes por adelantado y la comisión. El dueño directo
    /// pide menos papeles. Fuentes en SOURCES.md de cada país.
    /// </summary>
    public sealed class RentalTermsDefinition
    {
        /// <summary>Cuántas veces el arriendo tiene que ganar (en líquido) quien arrienda por corredora.</summary>
        [JsonProperty("renta_veces")]
        public double IncomeTimes { get; set; } = 3;

        /// <summary>Cuántas veces el arriendo pide ganar un dueño que arrienda directo.</summary>
        [JsonProperty("renta_veces_dueno")]
        public double OwnerIncomeTimes { get; set; } = 2;

        /// <summary>Meses en su pega que pide la corredora (las liquidaciones que muestra).</summary>
        [JsonProperty("meses_trabajo")]
        public int MonthsInJob { get; set; } = 3;

        /// <summary>Meses de arriendo que se pagan por adelantado al firmar.</summary>
        [JsonProperty("meses_adelantado")]
        public int MonthsInAdvance { get; set; } = 1;

        /// <summary>Comisión de la corredora, como parte de un mes de arriendo (0,5 = medio mes).</summary>
        [JsonProperty("comision_corredora")]
        public double AgencyFee { get; set; }

        /// <summary>Impuesto que se suma a la comisión (en Chile, el IVA de 19 %).</summary>
        [JsonProperty("impuesto_comision")]
        public double AgencyFeeTax { get; set; }

        /// <summary>De cada cien avisos, cuántos son de corredora (el resto, del dueño directo).</summary>
        [JsonProperty("avisos_corredora")]
        public double AgencyShare { get; set; } = 0.6;

        /// <summary>Cuántos avisos de cada vivienda hay en una comuna cada mes.</summary>
        [JsonProperty("avisos_por_vivienda")]
        public int ListingsPerType { get; set; } = 3;

        /// <summary>Cuánto cambia el precio de un aviso alrededor del arriendo típico de la comuna (0,1 = 10 % arriba o abajo).</summary>
        [JsonProperty("variacion_precio")]
        public double PriceSpread { get; set; } = 0.1;

        /// <summary>Cariño mínimo para que alguien de tu familia acepte ser tu aval.</summary>
        [JsonProperty("carino_aval")]
        public int GuarantorAffection { get; set; } = 60;

        /// <summary>
        /// Con cuántas personas como máximo se puede compartir una vivienda (D7a-2). En una vivienda
        /// de aviso además hace falta una pieza para cada una (ver <see cref="Economy.RoommateRules.MaxRoommates"/>).
        /// </summary>
        [JsonProperty("roomies_max")]
        public int MaxRoommates { get; set; } = 3;

        /// <summary>Cariño mínimo para que alguien que conoces acepte vivir contigo (D7a-2).</summary>
        [JsonProperty("carino_roomie")]
        public int RoommateAffection { get; set; } = 50;

        /// <summary>
        /// Lo que gana al mes en líquido la mitad de los ocupados, en dinero de los paquetes (D7a-2).
        /// Es lo que se cuenta para un roomie que trabaja en algo que el juego todavía no tiene. En
        /// Chile, la Encuesta Suplementaria de Ingresos del INE.
        /// </summary>
        [JsonProperty("ingreso_ocupado_mediano")]
        public decimal WorkerMedianIncome { get; set; }

        /// <summary>Semanas desde que publicas "busco roomie" hasta que te escribe gente (D7a-2b).</summary>
        [JsonProperty("semanas_aviso_roomie")]
        public int AdReplyWeeks { get; set; } = 2;

        /// <summary>Cuántas personas te escriben por el aviso de "busco roomie" (D7a-2b).</summary>
        [JsonProperty("respuestas_aviso_roomie")]
        public int AdReplies { get; set; } = 3;

        /// <summary>
        /// Parte de los adultos con deudas morosas (en DICOM), de 0 a 1 (D7a-2b): así de seguido viene
        /// en DICOM alguien que te escribe por el aviso. En Chile, el informe de deuda morosa USS-Equifax.
        /// </summary>
        [JsonProperty("morosidad")]
        public double DelinquencyRate { get; set; }

        /// <summary>
        /// Ingreso promedio al mes de un hogar en cada decil (del I al X), en dinero de los paquetes.
        /// Con él se sabe cuánto gana el hogar de quien puede ser tu aval (su nivel del hogar dice su
        /// decil). En Chile, la Casen.
        /// </summary>
        [JsonProperty("ingreso_hogar_deciles")]
        public List<decimal> HouseholdIncomeByDecile { get; set; } = new List<decimal>();
    }
}
