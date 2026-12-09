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
    }
}
