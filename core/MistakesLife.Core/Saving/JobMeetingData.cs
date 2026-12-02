namespace MistakesLife.Core.Saving
{
    /// <summary>Desde la versión 69: la cita a una entrevista en persona (D15-3f).</summary>
    internal sealed class JobMeetingData
    {
        public int InterviewerId { get; set; }

        public int Week { get; set; }

        public int Day { get; set; }

        public int MinuteOfDay { get; set; }

        public string SizeId { get; set; } = string.Empty;

        public double? Points { get; set; }

        public double? AskedRaise { get; set; }

        public bool Attended { get; set; }
    }
}
