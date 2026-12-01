namespace MistakesLife.Core.Saving
{
    /// <summary>Desde la versión 67: una línea del historial de llamadas del celular (D15-3e).</summary>
    internal sealed class PhoneCallData
    {
        public string CallerName { get; set; } = string.Empty;

        public string CompanyNameId { get; set; } = string.Empty;

        public string? PositionId { get; set; }

        public int Week { get; set; }

        public int Day { get; set; }

        public int MinuteOfDay { get; set; }

        public string Status { get; set; } = string.Empty;

        public int Seconds { get; set; }
    }
}
