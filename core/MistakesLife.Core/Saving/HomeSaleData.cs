using System.Collections.Generic;

namespace MistakesLife.Core.Saving
{
    /// <summary>La venta de tu casa propia, guardada (D7b-3c, desde la versión 109).</summary>
    internal sealed class HomeSaleData
    {
        public decimal AskedUnits { get; set; }

        public int PriceStep { get; set; }

        public bool ByBroker { get; set; }

        public int? ListedWeek { get; set; }

        public int? OffersWeek { get; set; }

        public bool Lowered { get; set; }

        public decimal FirstAskedUnits { get; set; }

        public bool Unsolicited { get; set; }

        public List<int>? OfferIds { get; set; }

        public int? BuyerId { get; set; }

        public decimal AgreedUnits { get; set; }

        public int? AgreedWeek { get; set; }

        public int Step { get; set; } = -1;

        public int? StepEndsWeek { get; set; }

        public bool WillFall { get; set; }

        public decimal DepositReceived { get; set; }

        public int Falls { get; set; }
    }
}
