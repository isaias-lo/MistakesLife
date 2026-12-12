namespace MistakesLife.Core.Saving
{
    /// <summary>Un video de un canal de MiTubo, guardado.</summary>
    internal sealed class MiTuboVideoData
    {
        public string TemplateId { get; set; } = string.Empty;

        public int Week { get; set; }

        public int TargetViews { get; set; }

        public int Views { get; set; }

        public int Likes { get; set; }

        public int Comments { get; set; }
    }
}
