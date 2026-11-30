namespace MistakesLife.Core.Saving
{
    /// <summary>Una hora médica pedida o atendida, guardada (desde la versión 62 del formato).</summary>
    internal sealed class MedicalVisitData
    {
        public int Week { get; set; }

        public string PlaceId { get; set; } = string.Empty;

        public int DoctorId { get; set; }
    }
}
