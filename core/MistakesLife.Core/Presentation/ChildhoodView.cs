using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// "Tu infancia en un minuto" (Desde los 18, P4d; boceto aprobado por Isaias el 05-12-2026): lo que el
    /// simulador vivió por ti, un recuerdo por año con su foto 3D, y con qué llegas al último año del colegio.
    /// </summary>
    public sealed class ChildhoodView
    {
        public ChildhoodView(string title, string range, IReadOnlyList<LifeLineEntryView> memories, string arrivalTitle, IReadOnlyList<string> arrival, string start, bool alive)
        {
            Title = title;
            Range = range;
            Memories = memories;
            ArrivalTitle = arrivalTitle;
            Arrival = arrival;
            Start = start;
            Alive = alive;
        }

        /// <summary>"Tu infancia en un minuto".</summary>
        public string Title { get; }

        /// <summary>"De 0 a 17 años".</summary>
        public string Range { get; }

        /// <summary>Un recuerdo por año (el título de su capítulo), con su foto y lo que volvió de tu pasado.</summary>
        public IReadOnlyList<LifeLineEntryView> Memories { get; }

        /// <summary>"Llegas a 4° medio con".</summary>
        public string ArrivalTitle { get; }

        /// <summary>Con qué llegas: tu promedio, lo que viene, con quién vives, tu amistad de siempre, los errores que pueden volver.</summary>
        public IReadOnlyList<string> Arrival { get; }

        /// <summary>El botón: "Empezar tu vida".</summary>
        public string Start { get; }

        /// <summary>Si sigues vivo (una infancia también puede terminar antes).</summary>
        public bool Alive { get; }
    }
}
