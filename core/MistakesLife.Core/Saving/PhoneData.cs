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
    }
}
