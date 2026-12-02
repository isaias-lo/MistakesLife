using System.Collections.Generic;

namespace MistakesLife.Core.Saving
{
    /// <summary>Un match de Flechazo guardado (desde la versión 70).</summary>
    internal sealed class FlechazoMatchData
    {
        public int PersonId { get; set; }

        public int SinceWeek { get; set; }

        public List<string> Interests { get; set; } = new List<string>();

        public string Stage { get; set; } = string.Empty;

        public int LastActivityWeek { get; set; }

        public string? PendingInterest { get; set; }

        public List<string> TalkedAbout { get; set; } = new List<string>();

        /// <summary>Las líneas de la conversación: "yo:" o "otro:" y la clave del texto.</summary>
        public List<string> Lines { get; set; } = new List<string>();

        public string? PlaceId { get; set; }

        public int? WhenWeek { get; set; }

        public bool Seen { get; set; }
    }
}
