namespace MistakesLife.Core.Saving
{
    /// <summary>La casa que el jugador está viendo para comprar, guardada (desde la versión 64 del formato).</summary>
    internal sealed class HomePurchaseData
    {
        public string ListingId { get; set; } = string.Empty;

        public string CommuneId { get; set; } = string.Empty;

        public string TypeId { get; set; } = string.Empty;

        public decimal UnitPrice { get; set; }

        public decimal BaseCommonFees { get; set; }

        public int Floor { get; set; }

        public int AgentId { get; set; }

        public int VisitWeek { get; set; }

        public string Stage { get; set; } = string.Empty;

        public decimal? OfferUnitPrice { get; set; }

        public int? AnswerWeek { get; set; }

        public decimal AgreedUnitPrice { get; set; }
    }
}
