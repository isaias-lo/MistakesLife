using System.Collections.Generic;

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

        public double? DownShare { get; set; }

        public int? Years { get; set; }

        public bool WithPartner { get; set; }

        public int? PartnerAnswerWeek { get; set; }

        public bool? PartnerAgreed { get; set; }

        public List<MortgageRequestData>? Requests { get; set; }

        public List<FamilyHelpRequestData>? FamilyHelp { get; set; }

        public string? PaidWith { get; set; }

        public HomePaperworkData? Paperwork { get; set; }

        /// <summary>Lo que la casa esconde y si se lo preguntó a un vecino (D7b-2a-4).</summary>
        public string? Secret { get; set; }

        public bool NeighborAsked { get; set; }

        public bool NeighborVisit { get; set; }
    }
}
