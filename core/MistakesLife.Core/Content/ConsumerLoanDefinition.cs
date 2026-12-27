using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Campo "economia.bancos.consumo" de country.json (D6-2b): el crédito de consumo que el
    /// jugador pide en su banco. Lo simula (cuánto y en cuántas cuotas) y el banco le contesta con
    /// lo que pagaría, o le dice que no y por qué. Cuánto presta como máximo y qué puntaje pide va
    /// en cada banco ("consumo_maximo", "consumo_puntaje_minimo"). Ver Economy/ConsumerLoanRules.cs.
    /// Los montos van en dinero de los paquetes (se ajustan con la inflación).
    /// </summary>
    public sealed class ConsumerLoanDefinition
    {
        /// <summary>La deuda de "economia.deudas" que queda (su tasa es la del crédito).</summary>
        [JsonProperty("deuda", Required = Required.Always)]
        public string Debt { get; set; } = string.Empty;

        /// <summary>Los montos que se pueden pedir, de menor a mayor (el primero es el mínimo).</summary>
        [JsonProperty("montos", Required = Required.Always)]
        public List<decimal> Amounts { get; set; } = new List<decimal>();

        /// <summary>En cuántas cuotas se puede pagar (12, 24, 36, 48).</summary>
        [JsonProperty("plazos", Required = Required.Always)]
        public List<int> Terms { get; set; } = new List<int>();

        /// <summary>Lo más que el banco acepta que se vaya en cuotas, como parte del sueldo líquido (0,25 = 25 %).</summary>
        [JsonProperty("maximo_cuotas_sueldo")]
        public double MaxDebtShare { get; set; } = 0.25;

        /// <summary>Cuántos meses en su trabajo pide el banco (antigüedad laboral).</summary>
        [JsonProperty("meses_trabajo_minimo")]
        public int MinMonthsInJob { get; set; }

        /// <summary>El impuesto al crédito por cada mes de plazo (Chile: 0,066 % de timbres y estampillas).</summary>
        [JsonProperty("impuesto_por_mes")]
        public double TaxPerMonth { get; set; }

        /// <summary>El tope de ese impuesto (Chile: 0,8 %).</summary>
        [JsonProperty("impuesto_maximo")]
        public double MaxTax { get; set; }

        /// <summary>Pagar el crédito antes, con lo que la ley deja cobrar por eso; sin él, no se ofrece.</summary>
        [JsonProperty("prepago")]
        public LoanPrepaymentDefinition? Prepayment { get; set; }

        /// <summary>Línea del diario cuando el banco presta.</summary>
        [JsonProperty("diario_aprobado")]
        public string? ApprovedJournal { get; set; }
    }
}
