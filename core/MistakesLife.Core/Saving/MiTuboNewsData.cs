namespace MistakesLife.Core.Saving
{
    /// <summary>Un aviso de un video propio de MiTubo, guardado (desde la versión 121).</summary>
    internal sealed class MiTuboNewsData
    {
        public string Kind { get; set; } = string.Empty;

        public int Week { get; set; }

        public int? PersonId { get; set; }

        public string? ChannelId { get; set; }

        public int Number { get; set; }

        public bool Seen { get; set; }
    }
}
