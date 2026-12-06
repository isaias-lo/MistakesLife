using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Cómo nace una vida, para mostrarla en la ficha de Nueva vida (P4b, la ficha del Registro
    /// Civil): quién nace, dónde, cuándo y con quién vive.
    /// </summary>
    public sealed class BirthView
    {
        public BirthView(string name, bool isFemale, string sexLabel, string place, string homeLabel, IReadOnlyList<PersonView> parents)
            : this(name, isFemale, sexLabel, place, homeLabel, parents, string.Empty, string.Empty, string.Empty, string.Empty)
        {
        }

        public BirthView(string name, bool isFemale, string sexLabel, string place, string homeLabel, IReadOnlyList<PersonView> parents,
            string registry, string bornMonth, string commune, string family)
        {
            Name = name;
            IsFemale = isFemale;
            SexLabel = sexLabel;
            Place = place;
            HomeLabel = homeLabel;
            Parents = parents;
            Registry = registry;
            BornMonth = bornMonth;
            Commune = commune;
            Family = family;
        }

        /// <summary>Nombre y apellido de quien nace.</summary>
        public string Name { get; }

        public bool IsFemale { get; }

        /// <summary>"Niña" o "Niño", en el idioma del jugador.</summary>
        public string SexLabel { get; }

        /// <summary>Comuna, ciudad y país donde nace.</summary>
        public string Place { get; }

        /// <summary>Cómo es el hogar en una frase ("Hogar de clase media").</summary>
        public string HomeLabel { get; }

        /// <summary>La mamá y el papá (si los hay), con su edad.</summary>
        public IReadOnlyList<PersonView> Parents { get; }

        /// <summary>Dónde se inscribe el nacimiento, con su país ("Registro Civil · Chile").</summary>
        public string Registry { get; }

        /// <summary>El mes en que nace ("marzo").</summary>
        public string BornMonth { get; }

        /// <summary>Solo la comuna o el partido donde nace ("Puente Alto").</summary>
        public string Commune { get; }

        /// <summary>Con quién vive al nacer, en pocas palabras ("Mamá, papá y un hermano").</summary>
        public string Family { get; }
    }
}
