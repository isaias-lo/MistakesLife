namespace MistakesLife.Core.Saving
{
    /// <summary>Un comentario en un video propio de MiTubo, guardado (desde la versión 121).</summary>
    internal sealed class MiTuboCommentData
    {
        public string Kind { get; set; } = string.Empty;

        public string TextKey { get; set; } = string.Empty;

        public int Week { get; set; }

        public int? AuthorId { get; set; }

        public string? ChannelId { get; set; }

        public string Seed { get; set; } = string.Empty;

        public int Likes { get; set; }

        public bool Hearted { get; set; }

        public bool Pinned { get; set; }

        public string? Reply { get; set; }

        public bool Deleted { get; set; }

        public bool Blocked { get; set; }
    }
}
