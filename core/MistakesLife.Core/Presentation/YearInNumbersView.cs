using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Tu año en cifras (idea 25, aprobada por Isaias el 06-12-2026): al empezar enero, un resumen
    /// corto del año que terminó. Lo que ganaste, gastaste y te quedó, a quién viste más, el título
    /// de tu año y lo que volvió de tu pasado (el error o lo bueno). Todo sale de lo que de verdad
    /// pasó: tu libro de años, los momentos con tu gente, los capítulos y las semillas que despertaron.
    /// </summary>
    public sealed class YearInNumbersView
    {
        public YearInNumbersView(int year, string title, string kicker, IReadOnlyList<YearLineView> money, IReadOnlyList<YearLineView> life)
        {
            Year = year;
            Title = title;
            Kicker = kicker;
            Money = money;
            Life = life;
        }

        /// <summary>El año que cerró.</summary>
        public int Year { get; }

        /// <summary>"Tu año en cifras".</summary>
        public string Title { get; }

        /// <summary>"Año 31 · cumpliste 30".</summary>
        public string Kicker { get; }

        /// <summary>Ganaste, gastaste y lo que te quedó (o lo que gastaste de más). Vacía si no se movió plata.</summary>
        public IReadOnlyList<YearLineView> Money { get; }

        /// <summary>A quién viste más, el título de tu año y lo que volvió de tu pasado.</summary>
        public IReadOnlyList<YearLineView> Life { get; }
    }
}
