namespace MistakesLife.Core.Saving
{
    /// <summary>Un embarazo en curso guardado (desde la versión 125 del formato).</summary>
    internal sealed class PregnancyData
    {
        public int CarrierId { get; set; }

        public int? OtherParentId { get; set; }

        public int ConceivedWeek { get; set; }

        public bool Planned { get; set; }

        public int? LossWeek { get; set; }

        public bool Told { get; set; }

        public string? Decision { get; set; }
    }
}
