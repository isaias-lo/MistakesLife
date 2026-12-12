using System.Collections.Generic;

namespace MistakesLife.Core.Saving
{
    /// <summary>Un celular guardado (desde la versión 12).</summary>
    internal sealed class PhoneData
    {
        public int SinceWeek { get; set; }

        public List<string> Apps { get; set; } = new List<string>();

        /// <summary>Desde la versión 67: el historial de llamadas.</summary>
        public List<PhoneCallData> Calls { get; set; } = new List<PhoneCallData>();

        /// <summary>Desde la versión 112: el orden en que el jugador dejó sus apps (idea 10 de los logos).</summary>
        public List<string>? Order { get; set; }

        /// <summary>Desde la versión 112: las apps que el jugador ya conoce (idea 7 de los logos); null si no miró el celular.</summary>
        public List<string>? Known { get; set; }
    }
}
