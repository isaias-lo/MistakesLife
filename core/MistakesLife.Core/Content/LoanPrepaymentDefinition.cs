using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Campo "prepago" de "economia.bancos.consumo" (el banco por dentro, idea 9 aprobada por Isaias el
    /// 26-12-2026): pagar el crédito antes, con lo que la ley del país deja cobrar por eso. Ver
    /// Economy/LoanPrepaymentRules.cs.
    /// </summary>
    public sealed class LoanPrepaymentDefinition
    {
        /// <summary>Cuántos meses de interés de lo que se adelanta cobra el banco (Chile: 1, Ley 18.010 art. 10).</summary>
        [JsonProperty("meses_interes")]
        public double InterestMonths { get; set; }

        /// <summary>Qué parte de lo que se adelanta cobra el banco (Argentina: 0,0363, 3 % más IVA).</summary>
        [JsonProperty("comision")]
        public double Fee { get; set; }

        /// <summary>La menor parte de la deuda que se puede adelantar (Chile: 0,1).</summary>
        [JsonProperty("minimo_parte")]
        public double MinShare { get; set; }

        /// <summary>Pagarlo entero no tiene costo si ya pasó esta parte del plazo (Argentina: 0,25; 0 = siempre cobra).</summary>
        [JsonProperty("gratis_desde_parte")]
        public double FreeAfterShare { get; set; }

        /// <summary>Y si además pasaron estos meses (Argentina: 6; vale el que llegue más tarde).</summary>
        [JsonProperty("gratis_desde_meses")]
        public int FreeAfterMonths { get; set; }
    }
}
