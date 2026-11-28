using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Campo "economia.bancos.tarjetas" de country.json (D6-2c): las tarjetas de crédito que se
    /// piden en el banco, de la más simple a la más alta. Cada banco dice cuáles da
    /// ("tarjetas" en su línea de "lista"). Ver Economy/CreditCardRules.cs.
    /// </summary>
    public sealed class CreditCardsDefinition
    {
        /// <summary>La deuda de "economia.deudas" donde queda lo que se compra con la tarjeta (rotativa).</summary>
        [JsonProperty("deuda", Required = Required.Always)]
        public string Debt { get; set; } = string.Empty;

        /// <summary>Las tarjetas, de la más simple a la más alta.</summary>
        [JsonProperty("lista", Required = Required.Always)]
        public List<CreditCardDefinition> Cards { get; set; } = new List<CreditCardDefinition>();

        /// <summary>
        /// Los gastos del mes que se pueden pagar con la tarjeta: ids de "economia.servicios",
        /// "supermercado" (la compra del mes) y "plan_salud" (el plan privado que pagas tú).
        /// </summary>
        [JsonProperty("gastos")]
        public List<string> Expenses { get; set; } = new List<string>();

        /// <summary>Línea del diario cuando el banco factura la tarjeta y no alcanzas a pagar el total.</summary>
        [JsonProperty("diario_minimo")]
        public string? MinimumJournal { get; set; }

        /// <summary>Línea del diario cuando el banco te da la tarjeta.</summary>
        [JsonProperty("diario_aprobada")]
        public string? ApprovedJournal { get; set; }

        /// <summary>Busca una tarjeta por id, o null.</summary>
        public CreditCardDefinition? Card(string id) => Cards.FirstOrDefault(c => c.Id == id);
    }
}
