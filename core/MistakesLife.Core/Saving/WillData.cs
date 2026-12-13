namespace MistakesLife.Core.Saving
{
    /// <summary>Un testamento (idea 18), como se guarda.</summary>
    internal sealed class WillData
    {
        public int Week { get; set; }

        public string Form { get; set; } = string.Empty;

        public decimal Cost { get; set; }

        public int? FreeToId { get; set; }

        public string? FreeToFoundation { get; set; }

        public int? BettermentToId { get; set; }

        public string? Reason { get; set; }

        public int AgeAtSigning { get; set; }

        public static WillData? From(Economy.Will? will) => will == null ? null : new WillData
        {
            Week = will.Date.TotalWeeks,
            Form = will.Form,
            Cost = will.Cost,
            FreeToId = will.FreeToId,
            FreeToFoundation = will.FreeToFoundation.Length == 0 ? null : will.FreeToFoundation,
            BettermentToId = will.BettermentToId,
            Reason = will.Reason.Length == 0 ? null : will.Reason,
            AgeAtSigning = will.AgeAtSigning,
        };

        public static Economy.Will? To(WillData? data) => data == null ? null : new Economy.Will(new Time.GameDate(data.Week), data.Form)
        {
            Cost = data.Cost,
            FreeToId = data.FreeToId,
            FreeToFoundation = data.FreeToFoundation ?? string.Empty,
            BettermentToId = data.BettermentToId,
            Reason = data.Reason ?? string.Empty,
            AgeAtSigning = data.AgeAtSigning,
        };
    }
}
