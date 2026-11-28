using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Campo "economia.bancos.puntaje" de country.json (D6-2a): cómo los bancos del país le ponen
    /// nota a cómo pagas, de 1 a 999. Cada mes el puntaje se acerca a un objetivo que sale de tu
    /// vida real: cuántos meses seguidos pagas a tiempo, cuántos años llevas con cuenta, cuánto de
    /// tu sueldo se va en cuotas, si tienes cuotas atrasadas y si estás en el registro de morosos.
    /// Sube de a poco y baja rápido. Ver Economy/CreditScoreRules.cs.
    /// </summary>
    public sealed class CreditScoreDefinition
    {
        /// <summary>Con cuánto parte quien recién abre su cuenta (sin historia: en el medio).</summary>
        [JsonProperty("inicial")]
        public int Initial { get; set; } = 500;

        /// <summary>Puntos por cada mes seguido pagando todo a tiempo.</summary>
        [JsonProperty("por_mes_al_dia")]
        public int PerMonthOnTime { get; set; }

        /// <summary>Hasta cuántos meses seguidos cuentan.</summary>
        [JsonProperty("meses_al_dia_maximo")]
        public int MaxMonthsOnTime { get; set; }

        /// <summary>Puntos por cada año con cuenta.</summary>
        [JsonProperty("por_ano_con_cuenta")]
        public int PerYearWithAccount { get; set; }

        /// <summary>Hasta cuántos años con cuenta cuentan.</summary>
        [JsonProperty("anos_con_cuenta_maximo")]
        public int MaxYearsWithAccount { get; set; }

        /// <summary>Lo más que los bancos aceptan que se vaya en cuotas, como parte del sueldo líquido (0,25 = 25 %).</summary>
        [JsonProperty("maximo_cuotas_sueldo")]
        public double MaxDebtShare { get; set; } = 0.25;

        /// <summary>Puntos que se pierden por cada punto porcentual de cuotas sobre ese máximo.</summary>
        [JsonProperty("por_punto_sobre_maximo")]
        public int PerPointOverMax { get; set; }

        /// <summary>Puntos que se pierden por cada mes de atraso de la cuota más atrasada.</summary>
        [JsonProperty("por_mes_atrasado")]
        public int PerMonthLate { get; set; }

        /// <summary>El puntaje más alto posible mientras estás en el registro de morosos.</summary>
        [JsonProperty("maximo_en_registro")]
        public int MaxWhileDelinquent { get; set; } = 250;

        /// <summary>Lo más que sube en un mes.</summary>
        [JsonProperty("sube_al_mes")]
        public int MaxRisePerMonth { get; set; }

        /// <summary>Lo más que baja en un mes.</summary>
        [JsonProperty("baja_al_mes")]
        public int MaxDropPerMonth { get; set; }

        /// <summary>Clave del nombre del registro de morosos del país ("DICOM" en Chile).</summary>
        [JsonProperty("registro", Required = Required.Always)]
        public string Registry { get; set; } = "";

        /// <summary>Los tramos con su frase, del más bajo al más alto (el primero parte en 1).</summary>
        [JsonProperty("tramos", Required = Required.Always)]
        public List<CreditBandDefinition> Bands { get; set; } = new List<CreditBandDefinition>();
    }
}
