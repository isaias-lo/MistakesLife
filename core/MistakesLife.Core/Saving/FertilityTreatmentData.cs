namespace MistakesLife.Core.Saving
{
    /// <summary>Un tratamiento de fertilidad guardado (desde la versión 126 del formato).</summary>
    internal sealed class FertilityTreatmentData
    {
        public string PathId { get; set; } = string.Empty;

        public int StartedWeek { get; set; }

        public int? NextAttemptWeek { get; set; }

        public int Attempts { get; set; }

        public bool Failed { get; set; }
    }
}
