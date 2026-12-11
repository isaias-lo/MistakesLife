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

        public int? StopsPayingMonth { get; set; }

        public int MonthsIn { get; set; } = 1;

        public string? Trouble { get; set; }

        public int MonthsOwed { get; set; }

        public decimal Owed { get; set; }

        public bool InstallmentsOffered { get; set; }

        public decimal Installment { get; set; }

        public int InstallmentsLeft { get; set; }

        public int? SuedWeek { get; set; }

        public int? EvictionWeek { get; set; }

        public bool EarlyRestitution { get; set; }

        public decimal CopiedRent { get; set; }

        public int? CopyVictimId { get; set; }

        public bool CopyReported { get; set; }

        public bool CopyFiled { get; set; }

        public double AdjustAskIndex { get; set; }

        public double AdjustFromIndex { get; set; }
    }
}
