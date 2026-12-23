namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Cuando dejas de pagar el dividendo de tu casa (D7b-3d): quién te llamó de cobranza, la demanda del banco,
    /// lo que se debe en el juicio, el aviso y el remate, y la entrega. Las semanas se guardan como número de
    /// semana de la partida. Ver <see cref="HomeForeclosureRules"/>.
    /// </summary>
    public sealed class HomeForeclosure
    {
        /// <summary>Quien te llamó de cobranza del banco (una persona), o null si todavía no te llaman.</summary>
        public int? CollectorId { get; set; }

        /// <summary>La semana en que el banco te demandó, o null si todavía no.</summary>
        public int? SuedWeek { get; set; }

        /// <summary>El receptor que te entregó el requerimiento (una persona), o null.</summary>
        public int? ReceptorId { get; set; }

        /// <summary>Los dividendos atrasados que cobra el juicio (desde la demanda se suman los que no pagas).</summary>
        public decimal Owed { get; set; }

        /// <summary>Cuántos dividendos atrasados cobra el juicio.</summary>
        public int MonthsOwed { get; set; }

        /// <summary>El interés por mora acumulado sobre lo atrasado.</summary>
        public decimal Penalty { get; set; }

        /// <summary>Las costas del juicio.</summary>
        public decimal Costs { get; set; }

        /// <summary>La semana del remate, o null.</summary>
        public int? AuctionWeek { get; set; }

        /// <summary>El mínimo del remate (en pesos): lo que se debe, con la mora y las costas, o menos tras un remate desierto.</summary>
        public decimal Minimum { get; set; }

        /// <summary>Si ya salió el aviso de este remate.</summary>
        public bool NoticeSent { get; set; }

        /// <summary>Cuántos remates seguidos quedaron desiertos.</summary>
        public int Deserted { get; set; }

        /// <summary>
        /// El paso que espera un momento esta semana: "cobranza" (la llamada), "receptor" (el requerimiento en tu
        /// reja), "aviso" (el aviso de remate) o "remate" (el remate en videollamada). Vacío si nada.
        /// </summary>
        public string Step { get; set; } = string.Empty;

        /// <summary>La semana en que se abrió ese paso.</summary>
        public int StepWeek { get; set; }

        /// <summary>La semana en que entregas la casa después del remate, o null si todavía no se remata.</summary>
        public int? HandoverWeek { get; set; }

        /// <summary>Si ya te demandaron.</summary>
        public bool Sued => SuedWeek.HasValue;

        /// <summary>Si ya se remató y solo falta entregarla.</summary>
        public bool Auctioned => HandoverWeek.HasValue;

        /// <summary>A quiénes ya les pediste plata en este atraso y te dijeron que no (idea 7): no se les vuelve a pedir.</summary>
        public System.Collections.Generic.List<int> AskedIds { get; } = new System.Collections.Generic.List<int>();
    }
}
