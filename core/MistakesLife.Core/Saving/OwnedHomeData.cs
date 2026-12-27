namespace MistakesLife.Core.Saving
{
    /// <summary>La casa que es suya, guardada (D7b-2a-3).</summary>
    internal sealed class OwnedHomeData
    {
        public HomePurchaseData Purchase { get; set; } = new HomePurchaseData();

        public int KeysWeek { get; set; }

        public bool LivesThere { get; set; }

        public int? LastTenantId { get; set; }

        public int? MoveWeek { get; set; }

        public int? MovedWeek { get; set; }

        public HomeRentalData? Rental { get; set; }

        /// <summary>La venta de la casa (desde la versión 110), o null.</summary>
        public HomeSaleData? Sale { get; set; }

        /// <summary>La cobranza o el juicio por el dividendo (desde la versión 115), o null.</summary>
        public HomeForeclosureData? Foreclosure { get; set; }

        /// <summary>Repactar y el seguro de cesantía del crédito (desde la versión 120).</summary>
        public int? RescheduledWeek { get; set; }

        public int? RescheduleAskedWeek { get; set; }

        public int? InsuredSince { get; set; }

        public int? InsuranceClaimWeek { get; set; }

        public int InsurancePaid { get; set; }

        /// <summary>Tu pareja paga la cuota contigo (desde la versión 128).</summary>
        public int? PartnerPaysId { get; set; }

        public int? PartnerRefusedWeek { get; set; }
    }
}
