using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Un mes de un capítulo: su nombre ("mayo") y las líneas del diario de ese mes.</summary>
    public sealed class ChapterMonthView
    {
        public ChapterMonthView(string month, IReadOnlyList<string> lines)
        {
            Month = month;
            Lines = lines;
        }

        /// <summary>Las apps donde pasó algo ese mes, sin repetir, para sus sellos (idea 14 de los logos).</summary>
        public IReadOnlyList<AppMarkView> Apps { get; set; } = new AppMarkView[0];

        public string Month { get; }

        public IReadOnlyList<string> Lines { get; }
    }
}
