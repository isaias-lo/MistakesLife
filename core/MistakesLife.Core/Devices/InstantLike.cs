using MistakesLife.Core.Time;

namespace MistakesLife.Core.Devices
{
    /// <summary>Un "me gusta" de una persona de tu vida a una de tus fotos de Instante.</summary>
    public sealed class InstantLike
    {
        public InstantLike(int personId, GameDate date)
        {
            PersonId = personId;
            Date = date;
        }

        /// <summary>Quién le dio me gusta.</summary>
        public int PersonId { get; }

        /// <summary>Cuándo.</summary>
        public GameDate Date { get; }
    }
}
