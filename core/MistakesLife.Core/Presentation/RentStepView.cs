namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Un paso del cobro o del juicio, como el seguimiento de un envío (D7b-3b-2, idea 1): qué es, una nota
    /// corta y el mes en que pasó o pasaría. Nunca días (regla de tiempo).
    /// </summary>
    public sealed class RentStepView
    {
        public RentStepView(string title, string note, string when, string state)
        {
            Title = title;
            Note = note;
            When = when;
            State = state;
        }

        public string Title { get; }

        public string Note { get; }

        /// <summary>El mes ("septiembre"), "¿noviembre?" si es lo que se espera, o vacío.</summary>
        public string When { get; }

        /// <summary>"hecho", "ahora" o "falta" (la pantalla lo dibuja con su marca, nunca solo con color).</summary>
        public string State { get; }
    }
}
