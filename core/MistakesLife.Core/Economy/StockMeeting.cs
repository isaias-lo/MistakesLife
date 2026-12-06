using MistakesLife.Core.Time;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// La junta ordinaria de accionistas de una empresa de la bolsa a la que citaron a alguien
    /// porque tenía acciones: cuándo es, el dividendo que propone el directorio, cómo votó esa
    /// persona y, después de la junta, con cuántas acciones votó y cuánto salió a favor (ver
    /// <see cref="StockMeetingRules"/>).
    /// </summary>
    public sealed class StockMeeting
    {
        public StockMeeting(int characterId, string instrumentId, GameDate date, decimal dividend)
        {
            CharacterId = characterId;
            InstrumentId = instrumentId;
            Date = date;
            Dividend = dividend;
        }

        /// <summary>A quién citaron.</summary>
        public int CharacterId { get; }

        public string InstrumentId { get; }

        /// <summary>La semana de la junta.</summary>
        public GameDate Date { get; }

        /// <summary>El dividendo por acción que propone el directorio.</summary>
        public decimal Dividend { get; }

        public StockMeetingVote Vote { get; internal set; }

        public StockMeetingDirector Director { get; internal set; }

        /// <summary>Si ya se hizo la junta.</summary>
        public bool Held { get; internal set; }

        /// <summary>Con cuántas acciones votó (las que tenía el día de la junta).</summary>
        public int Units { get; internal set; }

        /// <summary>Qué parte de los votos aprobó el dividendo (después de la junta).</summary>
        public double InFavor { get; internal set; }

        /// <summary>
        /// Si va (o fue) a la junta en persona, al salón del hotel (parte 4b). Esa semana el tiempo
        /// se detiene ahí, con quien preside el directorio.
        /// </summary>
        public bool InPerson { get; internal set; }

        /// <summary>
        /// Por qué preguntó al pedir la palabra en la junta (<see cref="StockMeetingRules.QuestionDividend"/>
        /// o <see cref="StockMeetingRules.QuestionWorkers"/>), o null si no habló. Sale en el acta.
        /// </summary>
        public string? Question { get; internal set; }

        /// <summary>Si votó (desde el celular) antes de la junta.</summary>
        public bool Voted => Vote != StockMeetingVote.None || Director != StockMeetingDirector.None;
    }
}
