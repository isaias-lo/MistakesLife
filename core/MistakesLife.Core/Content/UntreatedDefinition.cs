using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Qué pasa cuando una enfermedad se deja pasar ("sin_tratar" de un diagnóstico, B3 aprobado por Isaias el
    /// 27-12-2026): cada mes puede pasarse sola, complicarse o quedarse y bajar tu salud. Las cifras van en SOURCES.md.
    /// </summary>
    public sealed class UntreatedDefinition
    {
        /// <summary>La probabilidad de que se pase sola cada mes, de 0 a 1.</summary>
        [JsonProperty("se_pasa", Required = Required.Always)]
        public double Heals { get; set; }

        /// <summary>Cuánta salud quita cada mes que sigue.</summary>
        [JsonProperty("salud_mes", Required = Required.Always)]
        public int HealthPerMonth { get; set; }

        /// <summary>La probabilidad de que se complique cada mes, por edad: vale la última línea cuya edad ya cumplió. Vacía: no se complica sola.</summary>
        [JsonProperty("se_complica")]
        public List<UntreatedRisk> Complications { get; set; } = new List<UntreatedRisk>();

        /// <summary>La probabilidad de complicarse a esa edad.</summary>
        public double ComplicationAt(int age)
        {
            double chance = 0;
            foreach (UntreatedRisk risk in Complications)
            {
                if (age >= risk.FromAge)
                {
                    chance = risk.Chance;
                }
            }

            return chance;
        }
    }
}
