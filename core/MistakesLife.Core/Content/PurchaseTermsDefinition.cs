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
        /// Si para el crédito se puede sumar el sueldo de la pareja con la que vives (codeudora o
        /// cotitular): el banco mira lo que ganan entre los dos. Null = no se puede.
        /// </summary>
        [JsonProperty("suma_pareja")]
        public PartnerLoanDefinition? Partner { get; set; }

        /// <summary>
        /// A cuántos años se muestra cuánto habrá subido la cuota en pesos si la inflación sigue como
        /// el último año (5 = "año 6"). Sirve donde el crédito se ajusta por inflación y la inflación
        /// es alta (el crédito UVA de Argentina). 0 = no se muestra.
        /// </summary>
        [JsonProperty("cuota_despues_anos")]
        public int LaterPaymentYears { get; set; }

        /// <summary>
        /// La marca de la app en el país: su color ("mitecho" en Chile, "mudate" en Argentina).
        /// Unity la busca por este nombre en Theme.cs; el nombre de la app cambia con la variante del idioma.
        /// </summary>
        [JsonProperty("marca")]
        public string Brand { get; set; } = "mitecho";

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

        /// <summary>En cuántas semanas queda la visita con el corredor al pedirla en la app (D7b-1b).</summary>
        [JsonProperty("semanas_visita")]
        public int VisitWeeks { get; set; } = 1;

        /// <summary>Cuánto menos se ofrece al ofrecer menos (0.05 = 5 % bajo el precio publicado).</summary>
        [JsonProperty("rebaja_oferta")]
        public double OfferDiscount { get; set; } = 0.05;

        /// <summary>En cuántas semanas, como mucho, contesta el dueño una oferta (por el corredor).</summary>
        [JsonProperty("semanas_respuesta_oferta")]
        public int OfferAnswerWeeks { get; set; } = 2;

        /// <summary>La probabilidad de que el dueño acepte la oferta si pide el precio típico de la comuna.</summary>
        [JsonProperty("acepta_oferta")]
        public double OfferAcceptance { get; set; } = 0.4;

        /// <summary>
        /// Cuánto sube esa probabilidad por cada vez el precio típico que pide de más (3 = con un 10 %
        /// sobre el típico, 30 puntos más): quien pide caro tiene margen para bajar; quien pide barato, no.
        /// </summary>
        [JsonProperty("acepta_por_sobreprecio")]
        public double OfferAcceptancePerOverprice { get; set; } = 3;

        /// <summary>Los bancos que dan créditos hipotecarios, con su tasa y lo que piden (D7b-1c).</summary>
        [JsonProperty("bancos")]
        public List<MortgageBankDefinition> Banks { get; set; } = new List<MortgageBankDefinition>();

        /// <summary>Los papeles entre la preaprobación y la firma (D7b-2), o null si el país todavía no los tiene.</summary>
        [JsonProperty("tramites")]
        public PaperworkDefinition? Paperwork { get; set; }

        /// <summary>Si no te alcanza el pie: a quién de tu familia le pides ayuda y cuánto te puede dar (D7b-1c2). Null si el país no lo tiene.</summary>
        [JsonProperty("ayuda_pie")]
        public DownPaymentHelpDefinition? DownPaymentHelp { get; set; }

        /// <summary>Cuánto vale tu casa con los años (D7b-3a), o null si el país todavía no lo tiene.</summary>
        [JsonProperty("valor_casa")]
        public HomeValueDefinition? HomeValue { get; set; }

        /// <summary>Los impuestos que paga el dueño de una casa (D7b-3a): contribuciones, ABL, Inmobiliario.</summary>
        [JsonProperty("impuestos_casa")]
        public List<PropertyTaxDefinition> PropertyTaxes { get; set; } = new List<PropertyTaxDefinition>();

        /// <summary>Arrendar tu casa propia (D7b-3b), o null si el país todavía no lo tiene.</summary>
        [JsonProperty("arrendar_casa")]
        public HomeRentalDefinition? Rental { get; set; }

        /// <summary>
        /// Si los precios de las casas se muestran en pesos grandes con la unidad chica al lado (Chile: la UF
        /// confunde a quien no es de ahí, decisión de Isaias del 10-12-2026). False: la unidad en grande y los
        /// pesos al lado (Argentina: las casas se venden en dólares).
        /// </summary>
        [JsonProperty("mostrar_en_pesos")]
        public bool ShowInPesos { get; set; }

        /// <summary>Vender tu casa propia (D7b-3c), o null si el país todavía no lo tiene.</summary>
        [JsonProperty("vender_casa")]
        public HomeSaleDefinition? Sale { get; set; }

        /// <summary>Si dejas de pagar el dividendo: cobranza, demanda y remate (D7b-3d), o null si el país todavía no lo tiene.</summary>
        [JsonProperty("remate_casa")]
        public HomeForeclosureDefinition? Foreclosure { get; set; }
    }
}
