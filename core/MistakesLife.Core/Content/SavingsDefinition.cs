using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Campo "economia.bancos.ahorro" de country.json (D6-3c): dónde se puede guardar plata en el
    /// banco (cuenta de ahorro, depósito a plazo, fondo de renta fija), para qué se suele ahorrar
    /// (las metas) y cuánto del sueldo se puede apartar apenas llega.
    /// </summary>
    public sealed class SavingsDefinition
    {
        /// <summary>Los productos de ahorro, en el orden en que se muestran.</summary>
        [JsonProperty("productos", Required = Required.Always)]
        public List<SavingsProductDefinition> Products { get; set; } = new List<SavingsProductDefinition>();

        /// <summary>Las metas que se pueden abrir, en el orden en que se ofrecen.</summary>
        [JsonProperty("metas", Required = Required.Always)]
        public List<SavingsGoalKindDefinition> Goals { get; set; } = new List<SavingsGoalKindDefinition>();

        /// <summary>Cuánto del sueldo se puede apartar apenas llega (0, 0.05, 0.1, 0.2).</summary>
        [JsonProperty("apartar", Required = Required.Always)]
        public List<double> AsideRates { get; set; } = new List<double>();

        /// <summary>La meta a la que va lo apartado si no tienes otra donde quepa (una que se guarde en cuenta o fondo).</summary>
        [JsonProperty("meta_apartado", Required = Required.Always)]
        public string AsideGoal { get; set; } = string.Empty;

        /// <summary>Línea del diario cuando cumples una meta.</summary>
        [JsonProperty("diario_meta_cumplida")]
        public string? GoalMetJournal { get; set; }

        /// <summary>Línea del diario cuando vence tu depósito a plazo y lo sacas.</summary>
        [JsonProperty("diario_deposito_vencido")]
        public string? DepositPaidJournal { get; set; }

        /// <summary>Busca un producto por id, o null.</summary>
        public SavingsProductDefinition? Product(string id) => Products.FirstOrDefault(p => p.Id == id);

        /// <summary>Busca una meta por id, o null.</summary>
        public SavingsGoalKindDefinition? Goal(string id) => Goals.FirstOrDefault(g => g.Id == id);
    }
}
