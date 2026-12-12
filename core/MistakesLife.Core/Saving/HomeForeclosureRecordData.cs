namespace MistakesLife.Core.Saving
{
    /// <summary>La última casa que le remataron, con su liquidación, guardada (D7b-3d, desde la versión 112).</summary>
    internal sealed class HomeForeclosureRecordData
    {
        public string CountryId { get; set; } = string.Empty;

        public string TypeId { get; set; } = string.Empty;

        public string CommuneId { get; set; } = string.Empty;

        public int AuctionedWeek { get; set; }

        public decimal Price { get; set; }

        public bool ToBank { get; set; }

        public decimal Mortgage { get; set; }

        public decimal Penalty { get; set; }

        public decimal Costs { get; set; }

        public decimal Surplus { get; set; }

        public decimal Leftover { get; set; }

        public decimal Value { get; set; }

        public bool LivedThere { get; set; }
    }
}
