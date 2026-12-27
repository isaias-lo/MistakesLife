namespace MistakesLife.Core.Saving
{
    /// <summary>Una línea del chat de un directo de MiTubo, guardada (desde la versión 128).</summary>
    internal sealed class MiTuboLiveLineData
    {
        public string Kind { get; set; } = string.Empty;

        public string TextKey { get; set; } = string.Empty;

        public int? AuthorId { get; set; }

        public string? ChannelId { get; set; }

        public string Seed { get; set; } = string.Empty;

        public decimal Amount { get; set; }
    }
}
