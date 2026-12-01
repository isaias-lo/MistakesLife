namespace MistakesLife.Core.Saving
{
    /// <summary>Desde la versión 67: la llamada de una empresa por un aviso del portal (D15-3e).</summary>
    internal sealed class JobCallData
    {
        public string CallerName { get; set; } = string.Empty;

        public bool CallerFemale { get; set; }

        public string PostingId { get; set; } = string.Empty;

        public int AppliedWeek { get; set; }

        public int Week { get; set; }

        public int Day { get; set; }

        public int MinuteOfDay { get; set; }

        public bool Missed { get; set; }

        public int CallbackUntilWeek { get; set; }

        public bool Returned { get; set; }

        public double? Points { get; set; }

        public int Seconds { get; set; }
    }
}
