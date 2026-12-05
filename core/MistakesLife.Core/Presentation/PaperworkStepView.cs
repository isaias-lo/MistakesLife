namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Un paso de "Mis trámites" (D7b-2): la promesa, la tasación, los títulos... con su símbolo además
    /// del color (✓ hecho, ◷ en curso, ○ falta, ! te espera una decisión) y lo que pasa en palabras.
    /// </summary>
    public sealed class PaperworkStepView
    {
        public const string Done = "hecho";
        public const string Running = "en_curso";
        public const string Waiting = "falta";
        public const string Decide = "decidir";

        public PaperworkStepView(string state, string title, string detail)
        {
            State = state;
            Title = title;
            Detail = detail;
        }

        /// <summary><see cref="Done"/>, <see cref="Running"/>, <see cref="Waiting"/> o <see cref="Decide"/>.</summary>
        public string State { get; }

        /// <summary>"✓", "◷", "○" o "!".</summary>
        public string Symbol => State switch
        {
            Done => "✓",
            Running => "◷",
            Decide => "!",
            _ => "○",
        };

        public string Title { get; }

        public string Detail { get; }
    }
}
