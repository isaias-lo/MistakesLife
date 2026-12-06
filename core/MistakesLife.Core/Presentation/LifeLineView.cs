using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>La línea de tu vida (D15-5d, idea 15): tus hitos ordenados por edad, del primero al último.</summary>
    public sealed class LifeLineView
    {
        public LifeLineView(string title, string range, IReadOnlyList<LifeLineEntryView> entries, string hint)
        {
            Title = title;
            Range = range;
            Entries = entries;
            Hint = hint;
        }

        /// <summary>"La línea de tu vida".</summary>
        public string Title { get; }

        /// <summary>"0 a 24 años".</summary>
        public string Range { get; }

        /// <summary>Los hitos, del más viejo al más nuevo.</summary>
        public IReadOnlyList<LifeLineEntryView> Entries { get; }

        /// <summary>"Toca un año para leer su capítulo".</summary>
        public string Hint { get; }
    }
}
