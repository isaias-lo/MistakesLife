using System.Collections.Generic;

namespace MistakesLife.Core.Saving
{
    internal sealed class HomeRentalData
    {
        public decimal BaseRent { get; set; }

        public double AdjustedPriceIndex { get; set; } = 1;

        public int MonthsSinceAdjustment { get; set; }

        public int PriceStep { get; set; }

        public int DepositMonths { get; set; } = 1;

        public bool ByBroker { get; set; }

        public int? ListedWeek { get; set; }

        public List<int>? ApplicantIds { get; set; }

        public int? TenantId { get; set; }

        public int? StartedWeek { get; set; }

        public decimal Deposit { get; set; }

        public int? EndsWeek { get; set; }
    }
}
