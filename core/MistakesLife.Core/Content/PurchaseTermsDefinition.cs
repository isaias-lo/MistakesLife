using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Campo "economia.vivienda.comprar" de country.json (D7b, bocetos aprobados por Isaias el
    /// 29-11-2026): cómo se compra una casa en el país. Los avisos de venta salen en la app de
    /// casas del celular ("Mi Techo" en Chile), con el precio en la unidad en que se venden las
    /// casas (la UF en Chile) y lo que pagarías al mes con un crédito hipotecario. Lo que pide el
    /// banco y lo que cuesta son datos reales del país; fuentes en SOURCES.md de cada país.
    /// </summary>
    public sealed class PurchaseTermsDefinition
    {
        /// <summary>La app de casas del celular, por ejemplo "app.mi_techo". Cada país tiene la suya.</summary>
        [JsonProperty("app", Required = Required.Always)]
        public string AppId { get; set; } = string.Empty;

        /// <summary>
        /// Clave de texto de la unidad en que se publican los precios ("moneda.uf"). Los precios de
        /// "ventas" de cada comuna van en esta unidad.
        /// </summary>
        [JsonProperty("unidad", Required = Required.Always)]
        public string Unit { get; set; } = string.Empty;

        /// <summary>
        /// Cuánto vale una unidad en dinero de los paquetes (la UF de hoy en pesos). Sube con el
        /// índice de precios del país, como la UF de verdad: el precio en UF se queda y el de pesos sube.
        /// </summary>
        [JsonProperty("valor_unidad", Required = Required.Always)]
        public decimal UnitValue { get; set; }

        /// <summary>Parte del precio que pone el comprador como pie (en Chile, 0.2: los bancos financian hasta el 80 %).</summary>
        [JsonProperty("pie_minimo")]
        public double MinDownPayment { get; set; } = 0.2;

        /// <summary>Tasa anual del crédito hipotecario, en la unidad (en Chile, cerca de 4 % en UF).</summary>
        [JsonProperty("tasa_anual")]
        public double AnnualRate { get; set; }

        /// <summary>Los plazos que dan los bancos, en años.</summary>
        [JsonProperty("plazos_anos")]
        public List<int> TermsYears { get; set; } = new List<int>();

        /// <summary>El plazo con que el aviso calcula lo que pagarías al mes.</summary>
        [JsonProperty("plazo_aviso")]
        public int ListingTermYears { get; set; }

        /// <summary>Parte del sueldo líquido que puede llevarse el dividendo (en Chile, 0.25).</summary>
        [JsonProperty("maximo_dividendo_sueldo")]
        public double MaxPaymentShare { get; set; } = 0.25;

        /// <summary>Meses en el mismo trabajo que piden los bancos.</summary>
        [JsonProperty("meses_trabajo")]
        public int MonthsInJob { get; set; }

        /// <summary>Seguros de desgravamen e incendio al mes, como parte de lo prestado.</summary>
        [JsonProperty("seguros_mes")]
        public double MonthlyInsurance { get; set; }

        /// <summary>Gastos de compra (notaría, Conservador, tasación, estudio de títulos), como parte del precio.</summary>
        [JsonProperty("gastos_compra")]
        public double PurchaseCosts { get; set; }

        /// <summary>Cuántos avisos de venta hay al mes de cada vivienda en cada comuna.</summary>
        [JsonProperty("avisos_por_vivienda")]
        public int ListingsPerType { get; set; } = 2;

        /// <summary>Cuánto se alejan los precios de los avisos del típico de la comuna (0.08 = hasta 8 % más o menos).</summary>
        [JsonProperty("variacion_precio")]
        public double PriceSpread { get; set; }

        /// <summary>Edad desde la que aparece la app de casas en el celular.</summary>
        [JsonProperty("edad_app")]
        public int AppAge { get; set; } = 18;
    }
}
