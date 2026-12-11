namespace MistakesLife.Core.Saving
{
    /// <summary>Una denuncia guardada (desde la versión 98 del formato).</summary>
    internal sealed class PoliceReportData
    {
        public string Kind { get; set; } = string.Empty;

        public int Week { get; set; }

        public bool Filed { get; set; }
    }
}
