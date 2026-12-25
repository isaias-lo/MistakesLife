using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Cómo se llega a un embarazo y cómo sigue (D8-5a, "fertilidad" en <c>packs/base/salud/</c>): la biología
    /// es igual en todos los países. Un hijo nunca aparece de la nada (regla de Isaias del 21-12-2026): llega
    /// porque la pareja lo busca, o porque viven juntos o pololean hace rato y el método falló.
    /// </summary>
    public sealed class FertilityDefinition
    {
        /// <summary>Probabilidad de embarazo en un mes buscando, según la edad de quien se embaraza (en orden de edad).</summary>
        [JsonProperty("por_mes", ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<FertilityAgeRate> MonthlyChance { get; set; } = new List<FertilityAgeRate>();

        /// <summary>Probabilidad de perder el embarazo en los primeros meses, según la edad (en orden de edad).</summary>
        [JsonProperty("perdida", ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<FertilityAgeRate> LossChance { get; set; } = new List<FertilityAgeRate>();

        /// <summary>Parte de las parejas con dificultad para embarazarse (se decide al empezar a buscar).</summary>
        [JsonProperty("infertil")]
        public double Infertile { get; set; }

        /// <summary>Por cuánto se multiplica la probabilidad de cada mes en una pareja con dificultad.</summary>
        [JsonProperty("factor_infertil")]
        public double InfertileFactor { get; set; } = 0.1;

        /// <summary>Probabilidad en un año de que el método falle en una pareja estable que se cuida.</summary>
        [JsonProperty("falla_metodo_anual")]
        public double MethodFailurePerYear { get; set; }

        /// <summary>Desde qué edad puede haber embarazo.</summary>
        /// <summary>
        /// Qué parte de la probabilidad de un mes trae una sola noche sin cuidarse ("¿Te cuidas?").
        /// </summary>
        [JsonProperty("una_noche")]
        public double OneNightShare { get; set; } = 0.25;

        [JsonProperty("edad_minima")]
        public int MinimumAge { get; set; } = 15;

        /// <summary>Cuántas semanas después de embarazarse se sabe (el test).</summary>
        [JsonProperty("semanas_noticia")]
        public int NewsWeeks { get; set; } = 5;

        /// <summary>En qué semana del embarazo pasa la pérdida, si pasa.</summary>
        [JsonProperty("semanas_perdida")]
        public int LossWeeks { get; set; } = 10;

        /// <summary>En qué semana del embarazo nace la guagua.</summary>
        [JsonProperty("semanas_parto")]
        public int BirthWeeks { get; set; } = 39;

        /// <summary>Después de cuántos meses buscando sin embarazo llega el aviso de ir a la médica.</summary>
        [JsonProperty("meses_aviso")]
        public int WarningMonths { get; set; } = 12;

        /// <summary>Lo que vale para esa edad en una tabla por edad, o 0 si pasa la última.</summary>
        public static double ForAge(IReadOnlyList<FertilityAgeRate> table, int age)
        {
            FertilityAgeRate? rate = table.FirstOrDefault(r => age <= r.UpToAge);
            return rate?.Value ?? 0;
        }
    }
}
