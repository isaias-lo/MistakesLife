using System.Collections.Generic;

namespace MistakesLife.Core.Saving
{
    /// <summary>El canal de MiTubo de una persona, guardado con sus videos (desde la versión 108).</summary>
    internal sealed class MiTuboChannelData
    {
        public string CategoryId { get; set; } = string.Empty;

        public int OpenedWeek { get; set; }

        public int Subscribers { get; set; }

        public List<MiTuboVideoData> Videos { get; set; } = new List<MiTuboVideoData>();
    }
}
