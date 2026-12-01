using System.Collections.Generic;

namespace MistakesLife.Core.Saving
{
    /// <summary>La cuenta de Flechazo guardada (desde la versión 70).</summary>
    internal sealed class FlechazoAccountData
    {
        public string Show { get; set; } = string.Empty;

        public int MinAge { get; set; }

        public int MaxAge { get; set; }

        public int ProfilesWeek { get; set; }

        public int? LastDatePersonId { get; set; }

        public List<FlechazoProfileData> Profiles { get; set; } = new List<FlechazoProfileData>();

        public List<FlechazoMatchData> Matches { get; set; } = new List<FlechazoMatchData>();
    }
}
