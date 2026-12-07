namespace MistakesLife.Core.Saving
{
    /// <summary>La búsqueda de gerente general en que compitió el jugador, guardada (desde la versión 100).</summary>
    internal sealed class ManagerSuccessionData
    {
        public int CandidateId { get; set; }

        public int RivalId { get; set; }

        public int? OutgoingId { get; set; }

        public int InterviewWeek { get; set; }

        public int DecisionWeek { get; set; }

        public bool ViaContacts { get; set; }

        public string? Answer { get; set; }

        public bool Decided { get; set; }

        public bool Won { get; set; }
    }
}
