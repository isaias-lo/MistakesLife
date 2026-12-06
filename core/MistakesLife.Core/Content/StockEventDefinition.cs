using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Un elemento de "economia.bolsa.hechos": algo que le pasa a una empresa de la bolsa y que
    /// mueve su precio el día que lo informa (resultados del trimestre, una huelga, un contrato
    /// grande, una multa). Queda como marca en el gráfico con su noticia y le llega un correo a
    /// quien tiene sus acciones (ver Economy.StockMarketRules.SimulateWeek).
    /// </summary>
    public sealed class StockEventDefinition
    {
        /// <summary>Id del hecho, que es también la clave de su título ("bolsa.hecho.huelga").</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>Semanas del año en que puede pasar (vacío: cualquier semana).</summary>
        [JsonProperty("semanas")]
        public List<int> Weeks { get; set; } = new List<int>();

        /// <summary>Probabilidad de que le pase a cada empresa en cada semana en que puede pasar.</summary>
        [JsonProperty("probabilidad", Required = Required.Always)]
        public double Probability { get; set; }

        /// <summary>Probabilidad en otras fases del ciclo económico (id de la fase → probabilidad).</summary>
        [JsonProperty("probabilidad_fases")]
        public Dictionary<string, double> PhaseProbability { get; set; } = new Dictionary<string, double>();

        /// <summary>Lo que mueve el precio ese día, como parte del precio (−0.05 = baja 5 %), de un mínimo a un máximo.</summary>
        [JsonProperty("efecto_min", Required = Required.Always)]
        public double MinEffect { get; set; }

        [JsonProperty("efecto_max", Required = Required.Always)]
        public double MaxEffect { get; set; }

        /// <summary>La probabilidad en esa fase del ciclo.</summary>
        public double ProbabilityIn(string? phaseId) =>
            phaseId != null && PhaseProbability.TryGetValue(phaseId, out double p) ? p : Probability;
    }
}
