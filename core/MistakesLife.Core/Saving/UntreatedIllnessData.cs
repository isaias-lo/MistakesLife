namespace MistakesLife.Core.Saving
{
    /// <summary>La enfermedad que el jugador dejó pasar, tal como se guarda.</summary>
    internal sealed class UntreatedIllnessData
    {
        public string DiagnosisId { get; set; } = string.Empty;

        public int SinceWeek { get; set; }

        public int Months { get; set; }

        public bool Serious { get; set; }
    }
}
