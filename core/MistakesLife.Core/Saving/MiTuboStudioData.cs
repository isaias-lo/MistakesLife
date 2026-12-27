using System.Collections.Generic;

namespace MistakesLife.Core.Saving
{
    /// <summary>El canal propio del jugador en MiTubo (paquete Creador de contenido), guardado (desde la versión 118).</summary>
    internal sealed class MiTuboStudioData
    {
        public string NameKey { get; set; } = string.Empty;

        public int OpenedWeek { get; set; }

        public int Subscribers { get; set; }

        public List<MiTuboOwnVideoData> Videos { get; set; } = new List<MiTuboOwnVideoData>();

        public List<string> Found { get; set; } = new List<string>();

        public List<string> Stars { get; set; } = new List<string>();

        public int Streak { get; set; }

        public int LastUploadMonth { get; set; }

        /// <summary>Los desconocidos bloqueados (desde la versión 121).</summary>
        public List<string> Blocked { get; set; } = new List<string>();

        public Dictionary<int, int> MonthMinutes { get; set; } = new Dictionary<int, int>();

        /// <summary>El directo en curso o su resumen (desde la versión 128, como lo que sigue).</summary>
        public MiTuboLiveData? Live { get; set; }

        public int Lives { get; set; }

        public int BestLive { get; set; }

        public string? Asked { get; set; }

        public bool HasMicrophone { get; set; }

        public bool ShowedStreet { get; set; }
    }
}
