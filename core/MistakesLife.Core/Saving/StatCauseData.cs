using System.Collections.Generic;

namespace MistakesLife.Core.Saving
{
    /// <summary>Una causa guardada de lo que cambió en las estadísticas (ver StatCause).</summary>
    internal sealed class StatCauseData
    {
        public string Kind { get; set; } = "";

        public string Subject { get; set; } = "";

        public string Choice { get; set; } = "";

        public int? PersonId { get; set; }

        public Dictionary<string, int> Points { get; set; } = new Dictionary<string, int>();
    }
}
