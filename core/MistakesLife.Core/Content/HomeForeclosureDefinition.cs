using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Campo "economia.vivienda.comprar.remate_casa" de country.json (D7b-3d, bocetos "Si dejas de pagar tu casa"
    /// aprobados por Isaias el 12-12-2026): lo que pasa si dejas de pagar el dividendo. Te llama cobranza, el banco
    /// te demanda (en Chile, el juicio especial de la Ley General de Bancos, art. 103), el receptor te entrega el
    /// requerimiento, sale el aviso de remate y la casa se remata (en Chile por videoconferencia, Ley 21.394). Con
    /// lo que se paga en el remate se paga la deuda, los intereses por mora y las costas; si sobra, es tuyo. Las
    /// cifras sin fuente son estimaciones marcadas en SOURCES.md de cada país.
    /// </summary>
    public sealed class HomeForeclosureDefinition
    {
        /// <summary>Con cuántos dividendos sin pagar te llama alguien de cobranza del banco.</summary>
        [JsonProperty("meses_cobranza")]
        public int CollectionMonths { get; set; } = 2;

        /// <summary>Con cuántos dividendos sin pagar el banco te demanda.</summary>
        [JsonProperty("meses_demanda")]
        public int LawsuitMonths { get; set; } = 6;

        /// <summary>Cuántos meses pasan desde la demanda hasta el remate: entre el primero y el segundo.</summary>
        [JsonProperty("meses_remate")]
        public List<int> AuctionMonths { get; set; } = new List<int>();

        /// <summary>Cuántos meses antes del remate sale el aviso en el diario.</summary>
        [JsonProperty("meses_aviso")]
        public int NoticeMonths { get; set; } = 2;

        /// <summary>Interés por mora de cada mes sobre los dividendos atrasados (0.015 = 1,5 %).</summary>
        [JsonProperty("mora_mensual")]
        public double MonthlyPenalty { get; set; }

        /// <summary>Las costas del juicio, como parte de lo que se debe al demandar (0.02 = 2 %).</summary>
        [JsonProperty("costas")]
        public double Costs { get; set; }

        /// <summary>
        /// Hasta cuánto de lo que vale la casa llega lo que se paga en un remate (0.9 = 90 %): el precio sale
        /// entre el mínimo y eso.
        /// </summary>
        [JsonProperty("tope_precio")]
        public double PriceCap { get; set; } = 0.9;

        /// <summary>Probabilidad de que un remate quede desierto (sin postores).</summary>
        [JsonProperty("desierto")]
        public double DesertedChance { get; set; }

        /// <summary>Cuánto baja el mínimo en el remate siguiente si quedó desierto (0.3333 = un tercio).</summary>
        [JsonProperty("rebaja_desierto")]
        public double DesertedCut { get; set; }

        /// <summary>Cuántos meses después de un remate desierto se hace el siguiente.</summary>
        [JsonProperty("meses_nuevo_remate")]
        public int RetryMonths { get; set; } = 2;

        /// <summary>Con cuántos remates desiertos seguidos el banco se queda con la casa por el mínimo.</summary>
        [JsonProperty("desiertos_para_banco")]
        public int DesertedToBank { get; set; } = 2;

        /// <summary>Cuántos meses después del remate tienes que entregar la casa.</summary>
        [JsonProperty("meses_entrega")]
        public int HandoverMonths { get; set; } = 1;

        /// <summary>Edad de quien llama de cobranza y del receptor: entre la primera y la segunda.</summary>
        [JsonProperty("edad_funcionarios")]
        public List<int> OfficialAges { get; set; } = new List<int>();

        /// <summary>La ley con que demanda el banco (clave de texto, para el papel de la demanda).</summary>
        [JsonProperty("ley")]
        public string? Law { get; set; }

        /// <summary>Repactar con el banco (idea 2, D7b-3d-3), o null si el país no lo tiene.</summary>
        [JsonProperty("repactar")]
        public MortgageRescheduleDefinition? Reschedule { get; set; }

        /// <summary>El seguro de cesantía del crédito (idea 3, D7b-3d-3), o null si el país no lo tiene.</summary>
        [JsonProperty("seguro_cesantia")]
        public MortgageInsuranceDefinition? Insurance { get; set; }

        /// <summary>Pedirle plata a tu gente para ponerte al día (idea 7, D7b-3d-3), o null si el país no lo tiene.</summary>
        [JsonProperty("pedir_plata")]
        public HomeLoanAskDefinition? AskPeople { get; set; }
    }
}
