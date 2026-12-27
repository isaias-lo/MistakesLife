using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// El riesgo de una enfermedad que crece con la edad ("riesgo_edad" de un diagnóstico, B3): se escribe el dato oficial
    /// que publica cada país (qué parte de la gente la tiene antes de cierta edad) y de ahí sale el riesgo de cada año.
    /// </summary>
    public sealed class AgeRiskDefinition
    {
        /// <summary>Desde qué edad se cuenta.</summary>
        [JsonProperty("desde", Required = Required.Always)]
        public int FromAge { get; set; }

        /// <summary>Hasta qué edad llega el dato oficial (75 en GLOBOCAN).</summary>
        [JsonProperty("hasta", Required = Required.Always)]
        public int UntilAge { get; set; }

        /// <summary>La parte de la gente que la tiene antes de <see cref="UntilAge"/>, por país (0,155 = 15,5 %).</summary>
        [JsonProperty("por_pais", Required = Required.Always)]
        public Dictionary<string, double> ByCountry { get; set; } = new Dictionary<string, double>();

        /// <summary>Cuánto suman en promedio las causas en toda la población: el dato oficial ya las incluye, así que se descuenta.</summary>
        [JsonProperty("promedio_causas")]
        public double AverageCauses { get; set; } = 1;

        /// <summary>
        /// La probabilidad de tenerla en un año a esa edad, para alguien sin causas. Crece con la cuarta potencia de la
        /// edad, y sumada hasta <see cref="UntilAge"/> da el dato del país.
        /// </summary>
        public double YearlyAt(int age, string? countryId)
        {
            if (age < FromAge || countryId == null || !ByCountry.TryGetValue(countryId, out double share))
            {
                return 0;
            }

            double area = (Math.Pow(UntilAge, 5) - Math.Pow(FromAge, 5)) / 5;
            return -Math.Log(1 - share) * Math.Pow(age, 4) / area / AverageCauses;
        }
    }
}
