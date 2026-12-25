using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Campo "economia.contratos" de country.json (paso 1b de "el jugador decide, la máquina no"):
    /// cuántos de los contratos nuevos son a plazo fijo, cuánto duran y qué pasa al vencer. En Chile
    /// (art. 159 N° 4 del Código del Trabajo) un plazo fijo dura como mucho un año, y la segunda
    /// renovación (o seguir trabajando después de que venció) lo vuelve indefinido. Si falta, todo
    /// contrato del país es indefinido.
    /// </summary>
    public sealed class FixedTermContractsDefinition
    {
        /// <summary>Hasta qué edad (sin incluirla) se usa <see cref="YoungShare"/>.</summary>
        [JsonProperty("edad_joven")]
        public int YoungAge { get; set; } = 25;

        /// <summary>De 0 a 1: qué parte de los contratos nuevos de los jóvenes son a plazo fijo.</summary>
        [JsonProperty("proporcion_plazo_fijo_joven", Required = Required.Always)]
        public double YoungShare { get; set; }

        /// <summary>De 0 a 1: qué parte de los contratos nuevos desde <see cref="YoungAge"/> son a plazo fijo.</summary>
        [JsonProperty("proporcion_plazo_fijo", Required = Required.Always)]
        public double Share { get; set; }

        /// <summary>Los largos posibles de un plazo fijo, en meses (se elige uno al azar en cada contrato o renovación).</summary>
        [JsonProperty("meses", Required = Required.Always)]
        public List<int> Months { get; set; } = new List<int>();

        /// <summary>
        /// Los largos posibles del plazo fijo de los jóvenes (antes de <see cref="YoungAge"/>), en meses: suelen ser
        /// más cortos. Si falta, usan <see cref="Months"/>.
        /// </summary>
        [JsonProperty("meses_joven")]
        public List<int> YoungMonths { get; set; } = new List<int>();

        /// <summary>Los largos que se usan para alguien de esa edad.</summary>
        public IReadOnlyList<int> MonthsFor(int age) => age < YoungAge && YoungMonths.Count > 0 ? YoungMonths : Months;

        /// <summary>
        /// Cuántas renovaciones a plazo fijo permite la ley: la siguiente renovación ya es un contrato
        /// indefinido (Chile: 1; la segunda renovación lo vuelve indefinido).
        /// </summary>
        [JsonProperty("renovaciones_maximas")]
        public int MaxRenewals { get; set; } = 1;

        /// <summary>
        /// Probabilidad de que te renueven al vencer, según tu desempeño (de menor a mayor). Se usa el
        /// primer tramo cuyo "desempeno_menor_a" sea mayor que tu desempeño; el último no lo lleva.
        /// La fase de la economía la cambia ("renovacion" en <see cref="EconomicPhaseDefinition"/>).
        /// </summary>
        [JsonProperty("renovar", Required = Required.Always)]
        public List<RenewalBandDefinition> Renewal { get; set; } = new List<RenewalBandDefinition>();

    }
}
