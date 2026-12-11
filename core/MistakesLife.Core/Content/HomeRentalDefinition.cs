using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Campo "economia.vivienda.comprar.arrendar_casa" de country.json (D7b-3b, bocetos de la sección Casa
    /// aprobados por Isaias el 06-12-2026): arrendar tu casa propia, ahora del lado del dueño. La publicas en
    /// Mi Techo o Mudate al precio que elijas (cerca del arriendo típico de tu comuna), te escriben
    /// postulantes, eliges a uno y cada mes te paga el arriendo, que se reajusta como cualquier contrato.
    /// Fuentes y estimaciones en SOURCES.md de cada país.
    /// </summary>
    public sealed class HomeRentalDefinition
    {
        /// <summary>
        /// Los precios que puedes pedir, como cambio sobre el arriendo típico de tu comuna
        /// (-0.05 = 5 % menos). El del medio debería ser 0 (el precio del mercado).
        /// </summary>
        [JsonProperty("precios")]
        public List<double> PriceSteps { get; set; } = new List<double>();

        /// <summary>Cuántos postulantes te escriben con cada precio (uno por cada precio de "precios"): más caro, menos gente.</summary>
        [JsonProperty("postulantes_por_precio")]
        public List<int> ApplicantsByPrice { get; set; } = new List<int>();

        /// <summary>Semanas hasta que te escriben los postulantes si la publicas tú.</summary>
        [JsonProperty("semanas_postulantes")]
        public int ApplicantWeeks { get; set; } = 2;

        /// <summary>Semanas hasta que te escriben si la publica un corredor (difunde más y filtra).</summary>
        [JsonProperty("semanas_postulantes_corredor")]
        public int BrokerApplicantWeeks { get; set; } = 1;

        /// <summary>Los meses de garantía que puedes pedir (cada uno es una opción).</summary>
        [JsonProperty("garantia_meses")]
        public List<int> DepositMonths { get; set; } = new List<int>();

        /// <summary>Comisión del corredor que paga el dueño, en meses de arriendo (Chile: medio mes).</summary>
        [JsonProperty("comision_meses")]
        public double BrokerFeeMonths { get; set; }

        /// <summary>Comisión del corredor que paga el dueño, como parte del total del contrato (CABA: 4,15 %).</summary>
        [JsonProperty("comision_contrato")]
        public double BrokerFeeContractShare { get; set; }

        /// <summary>Impuesto sobre la comisión (IVA: 0.19 en Chile, 0.21 en Argentina).</summary>
        [JsonProperty("impuesto_comision")]
        public double BrokerFeeTax { get; set; }

        /// <summary>Meses que dura el contrato que firmas con tu arrendatario.</summary>
        [JsonProperty("plazo_meses")]
        public int TermMonths { get; set; } = 12;

        /// <summary>
        /// Meses de aviso para pedirle la casa a tu arrendatario (Chile, desahucio de la Ley 18.101: 2
        /// meses), más los que suma cada año completo que vivió ahí, hasta el máximo. Igual se queda hasta
        /// que termine el contrato. 0 si el país no tiene desahucio: se va al terminar el contrato.
        /// </summary>
        [JsonProperty("aviso_meses")]
        public int NoticeMonths { get; set; }

        /// <summary>Meses de aviso que se suman por cada año completo que vivió ahí (Chile: 1).</summary>
        [JsonProperty("aviso_meses_por_ano")]
        public int NoticeMonthsPerYear { get; set; }

        /// <summary>Máximo de meses de aviso (Chile: 6).</summary>
        [JsonProperty("aviso_meses_maximo")]
        public int NoticeMonthsMax { get; set; }

        /// <summary>
        /// Qué tan seguido el arrendador anterior de un postulante lo recomienda aunque no pagaba bien
        /// (las referencias pueden mentir; estimación).
        /// </summary>
        [JsonProperty("referencia_miente")]
        public double ReferenceLies { get; set; }

        /// <summary>
        /// Metros cuadrados hasta los que una vivienda DFL2 no paga impuesto a la renta por su arriendo
        /// (Chile: 140 m², las dos primeras viviendas); 0 si el país no tiene esa exención.
        /// </summary>
        [JsonProperty("exento_renta_hasta_m2")]
        public int RentTaxExemptArea { get; set; }

        /// <summary>Edad mínima y máxima de los postulantes. (Las listas parten vacías: Newtonsoft suma lo del paquete a lo que ya tienen.)</summary>
        [JsonProperty("edad_postulantes")]
        public List<int> ApplicantAges { get; set; } = new List<int>();

        /// <summary>
        /// Probabilidad de que un postulante pida pagar menos de lo que pides (idea 3 del rediseño de
        /// Arrendarla, aprobada el 07-12-2026). Estimación: en un arriendo se negocia, pero no hay estadística.
        /// </summary>
        [JsonProperty("pide_rebaja")]
        public double DiscountAskChance { get; set; }

        /// <summary>Cuánto menos ofrece quien pide rebaja (0.05 = 5 % menos que tu precio).</summary>
        [JsonProperty("rebaja")]
        public double DiscountAsked { get; set; }

        /// <summary>Probabilidad de que acepte si le ofreces quedarse al medio (si no, se va a otro aviso).</summary>
        [JsonProperty("acepta_al_medio")]
        public double MiddleAccepted { get; set; }

        /// <summary>
        /// Probabilidad de que un postulante conozca a alguien de tu gente (idea 4): sale en su carta.
        /// Estimación, sin estadística pública.
        /// </summary>
        [JsonProperty("conocido_en_comun")]
        public double KnowsSomeoneChance { get; set; }
        /// <summary>
        /// Cuando el arriendo sale mal (D7b-3b-2, aprobado el 08-12-2026): probabilidad de que tu arrendatario
        /// deje de pagar en algún momento del contrato. Estimación del plan aprobado (8 %), sin estadística pública.
        /// </summary>
        [JsonProperty("no_paga")]
        public double StopsPayingChance { get; set; }

        /// <summary>
        /// Cuánto pesa lo que diría su arrendador anterior en esa probabilidad: buena, paga tarde y mala
        /// (por ejemplo [0.5, 1, 2.5]: quien no pagaba antes deja de pagar más). Estimación.
        /// </summary>
        [JsonProperty("no_paga_peso_referencia")]
        public List<double> StopsPayingByReference { get; set; } = new List<double>();

        /// <summary>Entre qué meses del contrato deja de pagar quien no paga ([desde, hasta]). Estimación.</summary>
        [JsonProperty("no_paga_desde_meses")]
        public List<int> StopsPayingMonths { get; set; } = new List<int>();

        /// <summary>Probabilidad de que pague lo que debe cuando le cobras por escrito. Estimación.</summary>
        [JsonProperty("paga_al_cobrar")]
        public double PaysWhenDemanded { get; set; }

        /// <summary>Probabilidad de que acepte pagar lo que debe en cuotas (idea 3; Isaias eligió la mitad).</summary>
        [JsonProperty("acepta_cuotas")]
        public double AcceptsInstallments { get; set; }

        /// <summary>En cuántas cuotas mensuales le ofreces pagar lo que debe. Estimación.</summary>
        [JsonProperty("cuotas")]
        public int Installments { get; set; } = 3;

        /// <summary>Lo que cobra un abogado por el juicio de arriendo, en dinero del paquete. Estimación sin fuente.</summary>
        [JsonProperty("abogado")]
        public decimal LawyerFee { get; set; }

        /// <summary>
        /// Cuántos meses dura el juicio hasta el lanzamiento ([desde, hasta]): Chile 2 a 4 (estimación aprobada
        /// por Isaias: la Ley 21.461 no fija cuánto dura en la práctica), Argentina 6 a 14 con la mediación (estimación).
        /// </summary>
        [JsonProperty("juicio_meses")]
        public List<int> LawsuitMonths { get; set; } = new List<int>();

        /// <summary>
        /// Si se puede pedir la restitución anticipada (Chile, Ley 21.461): el juez puede devolverte la casa
        /// antes; en el juego, lo que falta del juicio se acorta a la mitad (estimación).
        /// </summary>
        [JsonProperty("restitucion_anticipada")]
        public bool EarlyRestitution { get; set; }

        /// <summary>La ley con la que se cobra (clave de texto, por ejemplo "ley.chile.devuelveme_mi_casa").</summary>
        [JsonProperty("ley_cobro")]
        public string? CollectionLaw { get; set; }

        /// <summary>
        /// Probabilidad de que copien tu aviso mientras está publicado (idea 10): alguien usa tus fotos a un
        /// precio que tienta y cobra la garantía antes de mostrar la casa. Estimación (PDI: 779 denuncias de
        /// arriendos falsos en 2022; no hay tasa por aviso).
        /// </summary>
        [JsonProperty("aviso_copiado")]
        public double CopiedChance { get; set; }

        /// <summary>El precio del aviso falso, como parte de lo que pides (0,7 = 30 % más barato). Estimación.</summary>
        [JsonProperty("precio_copiado")]
        public double CopiedPrice { get; set; }

        /// <summary>
        /// Probabilidad de que tu arrendatario te pida dejar el reajuste en la mitad cuando toca (idea 13).
        /// Estimación del juego.
        /// </summary>
        [JsonProperty("reajuste_pide_medio")]
        public double AdjustAskChance { get; set; }
    }
}
