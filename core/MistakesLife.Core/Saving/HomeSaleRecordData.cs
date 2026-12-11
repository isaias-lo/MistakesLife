namespace MistakesLife.Core.Saving
{
    /// <summary>La última casa que vendió, con su liquidación, guardada (D7b-3c, desde la versión 110).</summary>
    internal sealed class HomeSaleRecordData
    {
        public string CountryId { get; set; } = string.Empty;

        public string TypeId { get; set; } = string.Empty;

        public string CommuneId { get; set; } = string.Empty;

        public int SoldWeek { get; set; }

        public int BuyerId { get; set; }

        public decimal Units { get; set; }

        public decimal BoughtUnits { get; set; }

        public decimal Price { get; set; }

        public decimal Mortgage { get; set; }

        public decimal Prepayment { get; set; }

        public decimal Broker { get; set; }

        public decimal Costs { get; set; }

        public decimal Tax { get; set; }

        public decimal Net { get; set; }

        public bool LivedThere { get; set; }
    }
}
