using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Un banco de "economia.bancos": qué cuenta da, cuánto cobra al mes y qué pide para abrirla.
    /// Los montos van en dinero de los paquetes (se ajustan con la inflación).
    /// </summary>
    public sealed class BankDefinition
    {
        /// <summary>Id del banco (banco.chile.nacional). Su nombre va en la tabla de idioma.</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = "";

        /// <summary>"estatal", "grande" o "digital": cómo se presenta en la lista.</summary>
        [JsonProperty("tipo", Required = Required.Always)]
        public string Kind { get; set; } = "";

        /// <summary>Clave de la cuenta que da (cuenta.vista, cuenta.corriente).</summary>
        [JsonProperty("cuenta", Required = Required.Always)]
        public string AccountKind { get; set; } = "";

        /// <summary>Lo que cobra al mes por mantener la cuenta (0 si no cobra).</summary>
        [JsonProperty("mantencion")]
        public decimal MonthlyFee { get; set; }

        /// <summary>Sueldo líquido mínimo que pide para abrirla (0 si no pide).</summary>
        [JsonProperty("renta_minima")]
        public decimal MinIncome { get; set; }

        /// <summary>Las claves de lo bueno y lo malo del banco, una por línea, para la tarjeta donde se elige.</summary>
        [JsonProperty("lineas")]
        public List<string> Lines { get; set; } = new List<string>();

        /// <summary>Lo más que presta en un crédito de consumo (0 si no presta). D6-2b.</summary>
        [JsonProperty("consumo_maximo")]
        public decimal LoanMax { get; set; }

        /// <summary>El puntaje que pide para prestar (0 si no mira el puntaje).</summary>
        [JsonProperty("consumo_puntaje_minimo")]
        public int LoanMinScore { get; set; }

        /// <summary>
        /// La línea de crédito de la cuenta (D6-2d), en veces el sueldo líquido (1 = un sueldo). 0 o
        /// sin él, la cuenta no trae línea: lo que falta en un mes queda como cuentas atrasadas.
        /// </summary>
        [JsonProperty("linea_veces_sueldo")]
        public double LineTimesIncome { get; set; }

        /// <summary>Las tarjetas de crédito que da (ids de "tarjetas"), de la más simple a la más alta. D6-2c.</summary>
        [JsonProperty("tarjetas")]
        public List<string> Cards { get; set; } = new List<string>();

        /// <summary>Si pide un trabajo con contrato para abrirla.</summary>
        [JsonProperty("pide_contrato")]
        public bool NeedsContract { get; set; }
    }
}
