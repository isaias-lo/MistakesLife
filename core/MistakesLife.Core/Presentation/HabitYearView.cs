using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Tu año por costumbre (idea 41, de Spotify Wrapped, aprobada por Isaias el 10-12-2026): la tarjeta
    /// que llega al cerrar el año, después de tu año en cifras, con cuántas cosas decidió tu costumbre,
    /// con quién, lo que más repetiste y cuántas veces repitió lo tuyo o salió de cómo eres.
    /// </summary>
    public sealed class HabitYearView
    {
        public HabitYearView(int year, string kicker, int total, string totalLabel, IReadOnlyList<HabitYearPersonView> people,
            string topChoice, string topChoiceTimes, int asLastTime, int byNature)
        {
            Year = year;
            Kicker = kicker;
            Total = total;
            TotalLabel = totalLabel;
            People = people;
            TopChoice = topChoice;
            TopChoiceTimes = topChoiceTimes;
            AsLastTime = asLastTime;
            ByNature = byNature;
        }

        /// <summary>El año.</summary>
        public int Year { get; }

        /// <summary>"Tu año por costumbre · 2063".</summary>
        public string Kicker { get; }

        /// <summary>Cuántas cosas decidió tu costumbre ese año (el número grande).</summary>
        public int Total { get; }

        /// <summary>Lo que va bajo el número: "cosas que hiciste por costumbre".</summary>
        public string TotalLabel { get; }

        /// <summary>Con quién decidió más (como mucho tres; "Tú solo" si fue sin nadie), de más a menos.</summary>
        public IReadOnlyList<HabitYearPersonView> People { get; }

        /// <summary>Lo que más repetiste ("Le propones ir a comer afuera."); vacío si nada se repitió.</summary>
        public string TopChoice { get; }

        /// <summary>"3 veces".</summary>
        public string TopChoiceTimes { get; }

        /// <summary>Cuántas repitieron lo que elegiste tú la última vez.</summary>
        public int AsLastTime { get; }

        /// <summary>Cuántas salieron de cómo eres.</summary>
        public int ByNature { get; }

        /// <summary>
        /// El rasgo que más pesó en lo que salió de cómo eres (idea 40): "Lo que más pesó: te cuesta decir
        /// que no". Vacío si ningún rasgo pesó.
        /// </summary>
        public string TopTrait { get; set; } = string.Empty;
    }
}
