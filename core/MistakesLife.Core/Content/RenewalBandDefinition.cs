using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>Un tramo de <see cref="FixedTermContractsDefinition.Renewal"/>: hasta qué desempeño y con qué probabilidad te renuevan.</summary>
    public sealed class RenewalBandDefinition
    {
        /// <summary>El tramo vale si tu desempeño es menor que esto; null en el último tramo (vale siempre).</summary>
        [JsonProperty("desempeno_menor_a")]
        public int? PerformanceBelow { get; set; }

        /// <summary>De 0 a 1: probabilidad de que te renueven.</summary>
        [JsonProperty("probabilidad", Required = Required.Always)]
        public double Probability { get; set; }
    }
}
