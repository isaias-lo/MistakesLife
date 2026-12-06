using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Algo que se compra en la bolsa: la acción de una empresa, un fondo o dólares.
    /// Su precio se mueve cada día de bolsa: sube con la inflación del país más su
    /// "retorno_real_propio", sigue a la bolsa según su "beta" y además se mueve solo
    /// según su "volatilidad".
    /// </summary>
    public sealed class StockInstrumentDefinition
    {
        public const string Share = "accion";
        public const string Fund = "fondo";
        public const string Dollar = "dolar";

        /// <summary>Por ejemplo "accion.chile.banco_nacional".</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>"accion", "fondo" o "dolar".</summary>
        [JsonProperty("tipo", Required = Required.Always)]
        public string Kind { get; set; } = Share;

        /// <summary>El código corto con que se transa (el nemotécnico), por ejemplo "NACIONAL".</summary>
        [JsonProperty("nemotecnico", Required = Required.Always)]
        public string Ticker { get; set; } = string.Empty;

        /// <summary>Su rubro (id de "rubros").</summary>
        [JsonProperty("rubro", Required = Required.Always)]
        public string SectorId { get; set; } = string.Empty;

        /// <summary>Su ícono (un emoji).</summary>
        [JsonProperty("icono")]
        public string? Icon { get; set; }

        /// <summary>
        /// Solo las acciones: la clave del nombre de la empresa del mundo (la misma que usan
        /// los avisos de trabajo y el banco, por ejemplo "banco.chile.nacional").
        /// </summary>
        [JsonProperty("empresa")]
        public string? CompanyNameId { get; set; }

        /// <summary>Solo las acciones: las carreras y oficios que trabajan en la empresa. La primera es la de su gerente general.</summary>
        [JsonProperty("carreras")]
        public List<string> Careers { get; set; } = new List<string>();

        /// <summary>Su precio al empezar, en dinero de los paquetes.</summary>
        [JsonProperty("precio_inicial", Required = Required.Always)]
        public decimal InitialPrice { get; set; }

        /// <summary>Cuánto sigue a la bolsa: 1 = igual, 1.5 = se mueve 50 % más, negativo = al revés.</summary>
        [JsonProperty("beta")]
        public double Beta { get; set; } = 1;

        /// <summary>Lo que se mueve por su cuenta en un año (desviación estándar anual).</summary>
        [JsonProperty("volatilidad")]
        public double Volatility { get; set; }

        /// <summary>Lo que gana (o pierde) al año sobre la inflación aparte de la bolsa (-0.02 = pierde 2 %).</summary>
        [JsonProperty("retorno_real_propio")]
        public double OwnRealReturn { get; set; }

        /// <summary>El dividendo anual como parte del precio (0.05 = 5 %). 0 = no reparte.</summary>
        [JsonProperty("dividendo")]
        public double DividendYield { get; set; }

        /// <summary>Cuántas acciones tiene la empresa en total (para saber qué parte de los votos son tuyos). 0 = no se sabe.</summary>
        [JsonProperty("acciones_emitidas")]
        public long SharesOutstanding { get; set; }

        /// <summary>Si la ganancia al venderla paga el impuesto único de la bolsa (en Chile, Ley 21.420).</summary>
        [JsonProperty("impuesto_unico")]
        public bool SoleTax { get; set; } = true;

        public bool IsShare => Kind == Share;
    }
}
