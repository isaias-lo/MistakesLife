namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Un mes en la tira de "Tu terapia" (D8-4b, idea 72 "cómo estás este mes"): el mes, una cara para el
    /// ánimo con su palabra (nunca solo la cara) y a cuántas sesiones fuiste.
    /// </summary>
    public sealed class TherapyMonthView
    {
        /// <summary>Ánimo bajo (felicidad bajo 35).</summary>
        public const int Low = 0;

        /// <summary>Ánimo más o menos.</summary>
        public const int Middle = 1;

        /// <summary>Ánimo bien (felicidad 60 o más).</summary>
        public const int Good = 2;

        public TherapyMonthView(string month, int mood, string moodWord, string sessions, bool now)
        {
            Month = month;
            Mood = mood;
            MoodWord = moodWord;
            Sessions = sessions;
            Now = now;
        }

        /// <summary>"abr".</summary>
        public string Month { get; }

        /// <summary><see cref="Low"/>, <see cref="Middle"/> o <see cref="Good"/>: qué cara va.</summary>
        public int Mood { get; }

        /// <summary>"Mal", "Más o menos", "Bien".</summary>
        public string MoodWord { get; }

        /// <summary>"2 sesiones" o "Sin plata".</summary>
        public string Sessions { get; }

        /// <summary>Si es el último mes (va destacado).</summary>
        public bool Now { get; }
    }
}
