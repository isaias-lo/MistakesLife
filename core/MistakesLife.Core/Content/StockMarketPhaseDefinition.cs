using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>Cómo se mueve la bolsa durante una fase del ciclo económico ("economia.bolsa.fases").</summary>
    public sealed class StockMarketPhaseDefinition
    {
        /// <summary>La fase del ciclo, por ejemplo "economia.ciclo.crisis".</summary>
        [JsonProperty("fase", Required = Required.Always)]
        public string PhaseId { get; set; } = string.Empty;

        /// <summary>Cuánto gana la bolsa al año sobre la inflación, en promedio, durante la fase (-0.2 = pierde 20 %).</summary>
        [JsonProperty("retorno_real", Required = Required.Always)]
        public double RealReturn { get; set; }

        /// <summary>Cuánto se mueve la bolsa en un año (desviación estándar anual: 0.16 = 16 %).</summary>
        [JsonProperty("volatilidad", Required = Required.Always)]
        public double Volatility { get; set; }

        /// <summary>Cuánto cae el índice el primer día de la fase (0.14 = 14 %). Si falta, no cae de una vez.</summary>
        [JsonProperty("caida_al_entrar")]
        public double EntryDrop { get; set; }
    }
}
