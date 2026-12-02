using System;
using System.Collections.Generic;
using System.Linq;

namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// La cuenta de Flechazo de un personaje: a quién quiere ver, los perfiles de esta semana y sus
    /// matches. Ver <see cref="FlechazoSystem"/> y <see cref="FlechazoRules"/>.
    /// </summary>
    public sealed class FlechazoAccount
    {
        private readonly List<FlechazoProfile> _profiles = new List<FlechazoProfile>();
        private readonly List<FlechazoMatch> _matches = new List<FlechazoMatch>();

        public FlechazoAccount(FlechazoShow show, int minAge, int maxAge)
        {
            Show = show;
            SetAges(minAge, maxAge);
        }

        /// <summary>A quién quiere ver.</summary>
        public FlechazoShow Show { get; internal set; }

        /// <summary>La edad más baja que quiere ver (nunca menos de 18).</summary>
        public int MinAge { get; private set; }

        /// <summary>La edad más alta que quiere ver.</summary>
        public int MaxAge { get; private set; }

        /// <summary>La semana (TotalWeeks) de los perfiles que tiene; -1 si todavía no le llegan.</summary>
        public int ProfilesWeek { get; internal set; } = -1;

        /// <summary>Los perfiles de esta semana, en el orden en que aparecen.</summary>
        public IReadOnlyList<FlechazoProfile> Profiles => _profiles;

        /// <summary>Sus matches, del más viejo al más nuevo.</summary>
        public IReadOnlyList<FlechazoMatch> Matches => _matches;

        /// <summary>Con quién fue su última cita de Flechazo (quien le escribe después), o null.</summary>
        public int? LastDatePersonId { get; internal set; }

        /// <summary>Perfiles que todavía no mira esta semana.</summary>
        public int ProfilesLeft => _profiles.Count(p => p.State == FlechazoProfileState.New);

        /// <summary>Matches nuevos que todavía no ve (el globo de la app).</summary>
        public int UnseenMatches => _matches.Count(m => !m.Seen);

        internal void SetAges(int minAge, int maxAge)
        {
            if (minAge < FlechazoRules.MinAge || maxAge < minAge)
            {
                throw new ArgumentOutOfRangeException(nameof(minAge), $"Edades {minAge} a {maxAge}: desde {FlechazoRules.MinAge} y la más alta no menor que la más baja.");
            }

            MinAge = minAge;
            MaxAge = maxAge;
        }

        internal void NewProfiles(int week, IEnumerable<FlechazoProfile> profiles)
        {
            ProfilesWeek = week;
            _profiles.Clear();
            _profiles.AddRange(profiles);
        }

        internal void Add(FlechazoMatch match) => _matches.Add(match);

        /// <summary>Para leer un guardado.</summary>
        internal void Restore(FlechazoProfile? profile, FlechazoMatch? match)
        {
            if (profile != null)
            {
                _profiles.Add(profile);
            }

            if (match != null)
            {
                _matches.Add(match);
            }
        }
    }
}
