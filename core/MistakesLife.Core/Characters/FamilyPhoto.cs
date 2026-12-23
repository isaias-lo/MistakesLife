using System.Collections.Generic;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Characters
{
    /// <summary>
    /// La foto familiar de un año (pantallas de tu familia, idea 3): quiénes vivían contigo
    /// cuando cumpliste esa edad. Con las fotos de cada año se ve quién llegó y quién se fue.
    /// </summary>
    public sealed class FamilyPhoto
    {
        public FamilyPhoto(GameDate date, int age, IReadOnlyList<int> peopleIds, string communeId)
        {
            CommuneId = communeId;
            Date = date;
            Age = age;
            PeopleIds = peopleIds;
        }

        /// <summary>La semana en que se sacó.</summary>
        public GameDate Date { get; }

        /// <summary>Los años que cumplías.</summary>
        public int Age { get; }

        /// <summary>Quiénes salen contigo (los que vivían en tu casa), del mayor al menor.</summary>
        public IReadOnlyList<int> PeopleIds { get; }

        /// <summary>La comuna o el partido donde vivías (vacío si no se sabe).</summary>
        public string CommuneId { get; }
    }
}
