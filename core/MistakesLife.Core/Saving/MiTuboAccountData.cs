using System.Collections.Generic;

namespace MistakesLife.Core.Saving
{
    /// <summary>Lo que el jugador hace en MiTubo como espectador, guardado (desde la versión 112).</summary>
    internal sealed class MiTuboAccountData
    {
        public List<int> Checked { get; set; } = new List<int>();

        public List<string> Subscriptions { get; set; } = new List<string>();

        public List<string> Likes { get; set; } = new List<string>();

        public List<string> Shared { get; set; } = new List<string>();

        public Dictionary<string, decimal> Supported { get; set; } = new Dictionary<string, decimal>();

        public Dictionary<string, string> Comments { get; set; } = new Dictionary<string, string>();

        public Dictionary<string, string> Replies { get; set; } = new Dictionary<string, string>();

        public Dictionary<string, int> Watched { get; set; } = new Dictionary<string, int>();

        public int WatchMonthKey { get; set; }

        public int WatchMinutes { get; set; }

        public bool LockSeen { get; set; }

        public int LastOpenedWeek { get; set; }

        /// <summary>Su canal propio (paquete Creador de contenido), desde la versión 117.</summary>
        public MiTuboStudioData? Studio { get; set; }
    }
}
