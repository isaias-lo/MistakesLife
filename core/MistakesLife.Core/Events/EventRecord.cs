using MistakesLife.Core.Time;

namespace MistakesLife.Core.Events
{
    /// <summary>Un evento vivido, para el historial.</summary>
    public sealed class EventRecord
    {
        public EventRecord(GameDate date, string eventId, int characterId, int? chosenOption, int? personId = null, bool byHabit = false)
        {
            ByHabit = byHabit;
            PersonId = personId;
            Date = date;
            EventId = eventId;
            CharacterId = characterId;
            ChosenOption = chosenOption;
        }

        public GameDate Date { get; }

        public string EventId { get; }

        public int CharacterId { get; }

        /// <summary>Índice de la opción elegida, o null si el evento no tenía opciones.</summary>
        public int? ChosenOption { get; }

        /// <summary>Con quién fue el momento (su <c>con</c>), o null. Así se sabe lo que viviste con cada persona.</summary>
        public int? PersonId { get; }

        /// <summary>
        /// Si lo decidió la costumbre y no el jugador (Vida ágil, o una carta que quedó sin responder):
        /// el capítulo del año lo cuenta en "Lo que hiciste por costumbre".
        /// </summary>
        public bool ByHabit { get; }
    }
}
