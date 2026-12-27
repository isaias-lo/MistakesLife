using System.Collections.Generic;

namespace MistakesLife.Core.Saving
{
    /// <summary>El directo de MiTubo en curso (o su resumen), guardado (desde la versión 128).</summary>
    internal sealed class MiTuboLiveData
    {
        public string CategoryId { get; set; } = string.Empty;

        public string Goal { get; set; } = string.Empty;

        public int Week { get; set; }

        public int Number { get; set; }

        public decimal GoalAmount { get; set; }

        public int? ModeratorId { get; set; }

        public bool Notify { get; set; }

        public bool SlowChat { get; set; }

        public List<int> Present { get; set; } = new List<int>();

        public List<MiTuboLiveLineData> Lines { get; set; } = new List<MiTuboLiveLineData>();

        public int Step { get; set; }

        public int Viewers { get; set; }

        public int Peak { get; set; }

        public int ViewerSum { get; set; }

        public double Mood { get; set; } = 1;

        public int Visitors { get; set; }

        public string Ask { get; set; } = string.Empty;

        public List<string> Done { get; set; } = new List<string>();

        public List<string> Poll { get; set; } = new List<string>();

        public int PollFirst { get; set; }

        public decimal Raised { get; set; }

        public decimal Paid { get; set; }

        public int NewSubscribers { get; set; }

        public bool Finished { get; set; }

        public bool GoalMet { get; set; }
    }
}
