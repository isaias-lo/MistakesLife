namespace MistakesLife.Core.Saving
{
    /// <summary>Un video del canal propio del jugador en MiTubo, guardado (desde la versión 118).</summary>
    internal sealed class MiTuboOwnVideoData
    {
        public string IdeaId { get; set; } = string.Empty;

        public string CategoryId { get; set; } = string.Empty;

        public string Form { get; set; } = string.Empty;

        public int Part { get; set; } = 1;

        public int Week { get; set; }

        public int? WithId { get; set; }

        public int Thumbnail { get; set; }

        public bool BigText { get; set; }

        public int Title { get; set; }

        public bool Ads { get; set; }

        public bool CommentsOpen { get; set; }

        public double Quality { get; set; }

        public double Retention { get; set; }

        public int TargetViews { get; set; }

        public int Views { get; set; }

        public int Likes { get; set; }

        public int Comments { get; set; }

        public int WatchMinutes { get; set; }

        public int NewSubscribers { get; set; }
    }
}
