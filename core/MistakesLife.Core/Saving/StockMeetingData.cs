namespace MistakesLife.Core.Saving
{
    /// <summary>Una junta de accionistas a la que citaron a alguien, guardada (desde la versión 90).</summary>
    internal sealed class StockMeetingData
    {
        public int CharacterId { get; set; }

        public string InstrumentId { get; set; } = string.Empty;

        public int Week { get; set; }

        public decimal Dividend { get; set; }

        public int Vote { get; set; }

        public int Director { get; set; }

        public bool Held { get; set; }

        public int Units { get; set; }

        public double InFavor { get; set; }

        /// <summary>Si fue en persona (desde la versión 94).</summary>
        public bool InPerson { get; set; }

        /// <summary>Por qué preguntó al pedir la palabra, o null (desde la versión 94).</summary>
        public string? Question { get; set; }
    }
}
