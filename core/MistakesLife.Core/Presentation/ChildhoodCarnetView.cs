using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>El final de "Tus 17 años": tu carnet al llegar al último año del colegio, con quién vives, cómo estás y tus notas.</summary>
    public sealed class ChildhoodCarnetView
    {
        public ChildhoodCarnetView(string title, HomeMemberView you, string place, string home, IReadOnlyList<ChildhoodStatView> stats,
            string averageTitle, string average, IReadOnlyList<ChildhoodYearView> years, string nextTitle, string next)
        {
            Title = title;
            You = you;
            Place = place;
            Home = home;
            Stats = stats;
            AverageTitle = averageTitle;
            Average = average;
            Years = years;
            NextTitle = nextTitle;
            Next = next;
        }

        /// <summary>"Así llegas a 4° medio".</summary>
        public string Title { get; }

        public HomeMemberView You { get; }

        /// <summary>"17 años, Puente Alto".</summary>
        public string Place { get; }

        /// <summary>"Vives con tu mamá y tu hermano".</summary>
        public string Home { get; }

        /// <summary>Felicidad, salud, mente y aspecto, de 0 a 100.</summary>
        public IReadOnlyList<ChildhoodStatView> Stats { get; }

        /// <summary>"Tu promedio en la media".</summary>
        public string AverageTitle { get; }

        /// <summary>"5,8", o vacío si no hay notas.</summary>
        public string Average { get; }

        /// <summary>El promedio de cada año del colegio, del primero al último.</summary>
        public IReadOnlyList<ChildhoodYearView> Years { get; }

        /// <summary>"Lo que viene: la PAES, en noviembre."</summary>
        public string NextTitle { get; }

        /// <summary>"Desde aquí decides tú."</summary>
        public string Next { get; }
    }
}
