using MistakesLife.Core.Time;

namespace MistakesLife.Core.Health
{
    /// <summary>
    /// Un mes de terapia (D8-4b, idea 72): cuándo fue, a cuántas sesiones fue (0 si ese mes no tuvo plata)
    /// y su ánimo (la felicidad, de 0 a 100) al cerrar el mes. Nadie lo elige: sale de cómo estaba.
    /// </summary>
    public sealed class TherapyMonth
    {
        public TherapyMonth(GameDate date, int sessions, int mood)
        {
            Date = date;
            Sessions = sessions;
            Mood = mood;
        }

        public GameDate Date { get; }

        public int Sessions { get; }

        /// <summary>La felicidad al cerrar el mes, de 0 a 100.</summary>
        public int Mood { get; }
    }
}
