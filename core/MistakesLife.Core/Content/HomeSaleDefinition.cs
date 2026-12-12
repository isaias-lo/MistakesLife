using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Campo "economia.vivienda.comprar.vender_casa" de country.json (D7b-3c, bocetos de Vender tu casa
    /// aprobados por Isaias el 10-12-2026): vender tu casa propia. La publicas en Mi Techo o Mudate al precio
    /// que elijas (cerca de lo que vale), te llegan ofertas de compradores, aceptas una (o contraofertas) y la
    /// venta avanza paso a paso en meses hasta que te pagan, se paga lo que debes al banco y entregas las
    /// llaves. Fuentes y estimaciones en SOURCES.md de cada país.
    /// </summary>
    public sealed class HomeSaleDefinition
    {
        /// <summary>Los precios que puedes pedir, como cambio sobre lo que vale tu casa (-0.05 = 5 % menos). El del medio es 0.</summary>
        [JsonProperty("precios")]
        public List<double> PriceSteps { get; set; } = new List<double>();

        /// <summary>Meses hasta que llegan las ofertas con cada precio (uno por cada precio), si la publica un corredor.</summary>
        [JsonProperty("meses_ofertas")]
        public List<int> OfferMonths { get; set; } = new List<int>();

        /// <summary>Meses que se suman si la publicas tú, sin corredor (llega a menos gente).</summary>
        [JsonProperty("meses_sin_corredor")]
        public int MonthsWithoutBroker { get; set; }

        /// <summary>Cuántas ofertas llegan con cada precio (uno por cada precio): más caro, menos ofertas.</summary>
        [JsonProperty("ofertas_por_precio")]
        public List<int> OffersByPrice { get; set; } = new List<int>();

        /// <summary>Cuántas personas ven tu aviso y piden visita en un mes con cada precio (idea 1).</summary>
        [JsonProperty("visitas_por_precio")]
        public List<int> VisitsByPrice { get; set; } = new List<int>();

        /// <summary>Qué parte de los compradores ofrece menos de lo que pides.</summary>
        [JsonProperty("ofrece_menos")]
        public double OffersLessChance { get; set; }

        /// <summary>Cuánto menos ofrecen los que ofrecen menos: entre el primero y el segundo (0.03 = 3 %).</summary>
        [JsonProperty("rebaja")]
        public List<double> Discount { get; set; } = new List<double>();

        /// <summary>Si contraofertas al medio, qué tan seguido el comprador acepta (si no, se va).</summary>
        [JsonProperty("acepta_al_medio")]
        public double MiddleAccepted { get; set; }

        /// <summary>Qué parte de los compradores llega con el crédito preaprobado.</summary>
        [JsonProperty("preaprobado")]
        public double PreapprovedChance { get; set; }

        /// <summary>Qué tan seguido se cae la venta (no aprueban el crédito o el comprador se arrepiente) si no tiene preaprobación.</summary>
        [JsonProperty("se_cae")]
        public double FallsThrough { get; set; }

        /// <summary>Lo mismo, si el comprador tiene el crédito preaprobado.</summary>
        [JsonProperty("se_cae_preaprobado")]
        public double FallsThroughPreapproved { get; set; }

        /// <summary>
        /// La multa de la promesa (Chile) o la seña del boleto (Argentina), como parte del precio: si el
        /// comprador se cae, te la quedas; si te arrepientes tú, la pagas (en Argentina, devuelves la seña doble).
        /// </summary>
        [JsonProperty("multa")]
        public double Penalty { get; set; }

        /// <summary>Si la seña se paga al firmar el boleto (Argentina): es parte del precio y llega antes.</summary>
        [JsonProperty("sena_adelantada")]
        public bool DepositUpFront { get; set; }

        /// <summary>Los pasos de la venta desde que aceptas una oferta hasta que te pagan, en orden.</summary>
        [JsonProperty("pasos")]
        public List<HomeSaleStepDefinition> Steps { get; set; } = new List<HomeSaleStepDefinition>();

        /// <summary>Comisión del corredor que paga quien vende, como parte del precio (Chile 2 %, CABA ~3 %).</summary>
        [JsonProperty("comision")]
        public double BrokerFee { get; set; }

        /// <summary>Impuesto sobre la comisión (IVA: 0.19 en Chile, 0.21 en Argentina).</summary>
        [JsonProperty("impuesto_comision")]
        public double BrokerFeeTax { get; set; }

        /// <summary>Otros gastos de quien vende, como parte del precio (CABA: su mitad de Sellos y los certificados).</summary>
        [JsonProperty("gastos_vendedor")]
        public List<HomeSaleCostDefinition> Costs { get; set; } = new List<HomeSaleCostDefinition>();

        /// <summary>Meses de interés que cobra el banco por pagar el crédito antes (Chile, Ley 18.010: hasta 1,5).</summary>
        [JsonProperty("prepago_meses_interes")]
        public double PrepaymentInterestMonths { get; set; }

        /// <summary>Ganancia que no paga impuesto, en la unidad del país (Chile: 8.000 UF); 0 si no hay impuesto.</summary>
        [JsonProperty("ganancia_exenta")]
        public decimal ExemptGain { get; set; }

        /// <summary>Impuesto a la ganancia sobre lo que pase de la parte exenta (Chile: 10 % único, opcional).</summary>
        [JsonProperty("impuesto_ganancia")]
        public double GainTax { get; set; }

        /// <summary>Qué tan seguido al año alguien te ofrece comprar tu casa sin que la publiques (idea 9).</summary>
        [JsonProperty("oferta_sin_publicar")]
        public double UnsolicitedPerYear { get; set; }

        /// <summary>Cuánto ofrece quien te escribe sin publicar, como cambio sobre lo que vale (entre el primero y el segundo).</summary>
        [JsonProperty("precio_sin_publicar")]
        public List<double> UnsolicitedPrice { get; set; } = new List<double>();

        /// <summary>Meses sin ofertas aceptadas después de los cuales la app te sugiere bajar el precio (idea 4).</summary>
        [JsonProperty("sugiere_bajar_meses")]
        public int SuggestLowerMonths { get; set; } = 2;
    }
}
