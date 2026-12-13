using MistakesLife.Core.Time;

namespace MistakesLife.Core.Game
{
    /// <summary>
    /// Lo que el jugador eligió en un momento de la tanda del período (P4g-2): para la cartola del
    /// cierre ("lo que decidiste tú"), con la fecha en que pasó el momento y no la del cierre.
    /// </summary>
    public sealed class BatchChoice
    {
        public BatchChoice(string eventId, int optionIndex, GameDate date, int? personId)
        {
            EventId = eventId;
            OptionIndex = optionIndex;
            Date = date;
            PersonId = personId;
        }

        /// <summary>El momento.</summary>
        public string EventId { get; }

        /// <summary>La opción elegida (su índice en el evento, desde 0).</summary>
        public int OptionIndex { get; }

        /// <summary>Cuándo pasó el momento.</summary>
        public GameDate Date { get; }

        /// <summary>Con quién fue, si fue con alguien.</summary>
        public int? PersonId { get; }
    }
}
