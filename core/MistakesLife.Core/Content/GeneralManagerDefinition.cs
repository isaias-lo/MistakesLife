using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Cómo se elige al gerente general de una empresa de la bolsa ("gerencia" en "bolsa" del país,
    /// Mercado parte 4c). En Chile lo designa el directorio y lo puede cambiar cuando quiera (Ley
    /// 18.046 art. 49). Las cifras sin fuente están marcadas como estimación en el SOURCES.md del país.
    /// </summary>
    public sealed class GeneralManagerDefinition
    {
        /// <summary>
        /// Probabilidad de que el gerente general deje el cargo en un año (fuera de jubilar). Con
        /// una mediana de 4,7 años en el cargo (ESE, 2020), ln 2 / 4,7 ≈ 0,147.
        /// </summary>
        [JsonProperty("salida_anual", Required = Required.Always)]
        public double LeavePerYear { get; set; }

        /// <summary>Parte de los cambios de gerente general que eligen a alguien de adentro.</summary>
        [JsonProperty("internos", Required = Required.Always)]
        public double Internal { get; set; }

        /// <summary>Sueldo bruto mensual del cargo, en dinero del paquete.</summary>
        [JsonProperty("sueldo", Required = Required.Always)]
        public decimal Salary { get; set; }

        /// <summary>Meses mínimos en el cargo más alto para que el directorio te considere.</summary>
        [JsonProperty("meses_minimos", Required = Required.Always)]
        public int MinMonths { get; set; }

        /// <summary>Desempeño mínimo (0 a 100) para que el directorio te considere.</summary>
        [JsonProperty("desempeno_minimo", Required = Required.Always)]
        public int MinPerformance { get; set; }

        /// <summary>
        /// Si no estás en el cargo más alto pero conoces a quien preside el directorio: la
        /// probabilidad de que igual te llame. Tu opción también vale menos (ver <see cref="ContactsWeight"/>).
        /// </summary>
        [JsonProperty("por_conocidos", Required = Required.Always)]
        public double ByContacts { get; set; }

        /// <summary>Cuánto vale tu opción si llegaste por conocer al directorio (0.5 = la mitad).</summary>
        [JsonProperty("peso_conocidos", Required = Required.Always)]
        public double ContactsWeight { get; set; }

        /// <summary>Cuánta confianza (0 a 100) te debe tener quien preside el directorio para el camino de los conocidos.</summary>
        [JsonProperty("confianza_minima", Required = Required.Always)]
        public int MinTrust { get; set; }

        /// <summary>Semanas desde que te llaman hasta la entrevista con el directorio.</summary>
        [JsonProperty("semanas_entrevista", Required = Required.Always)]
        public int InterviewWeeks { get; set; }

        /// <summary>Semanas desde la entrevista hasta que el directorio decide.</summary>
        [JsonProperty("semanas_decision", Required = Required.Always)]
        public int DecisionWeeks { get; set; }

        /// <summary>
        /// Meses en que las empresas publican sus estados financieros (trimestrales y anual). El
        /// mes de cada uno es el periodo de bloqueo: quien dirige no compra ni vende acciones de su
        /// empresa (Ley 18.045 art. 16, inciso quinto: los 30 días antes de publicarlos).
        /// </summary>
        [JsonProperty("meses_resultados", Required = Required.Always)]
        public List<int> ResultsMonths { get; set; } = new List<int>();
    }
}
