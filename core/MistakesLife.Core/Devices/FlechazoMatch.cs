using System.Collections.Generic;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// Un match de Flechazo: una persona real del mundo (nació al hacer match) y la conversación
    /// que llevan en la app, hasta que se conocen en persona, ella dice que no o se enfría.
    /// </summary>
    public sealed class FlechazoMatch
    {
        private readonly List<FlechazoLine> _lines = new List<FlechazoLine>();
        private readonly List<string> _talkedAbout = new List<string>();
        private readonly List<string> _interests;

        public FlechazoMatch(int personId, GameDate since, IEnumerable<string> interests)
        {
            PersonId = personId;
            Since = since;
            LastActivity = since;
            _interests = new List<string>(interests);
        }

        /// <summary>La persona con quien hizo match.</summary>
        public int PersonId { get; }

        /// <summary>Los gustos de su perfil (de ellos te pregunta).</summary>
        public IReadOnlyList<string> Interests => _interests;

        /// <summary>Cuándo hicieron match.</summary>
        public GameDate Since { get; }

        public FlechazoMatchStage Stage { get; internal set; }

        /// <summary>Cuándo fue lo último que pasó en la conversación (para saber si se enfría).</summary>
        public GameDate LastActivity { get; internal set; }

        /// <summary>El gusto sobre el que le preguntó y espera respuesta, o null.</summary>
        public string? PendingInterest { get; internal set; }

        /// <summary>Los gustos de los que ya hablaron, en orden.</summary>
        public IReadOnlyList<string> TalkedAbout => _talkedAbout;

        /// <summary>La conversación, de la primera línea a la última.</summary>
        public IReadOnlyList<FlechazoLine> Lines => _lines;

        /// <summary>El lugar de la cita a la que la invitó (lugar.barrio.cafe, ...), o null.</summary>
        public string? PlaceId { get; internal set; }

        /// <summary>Invitada: la semana en que contesta. Con cita: la semana de la cita.</summary>
        public GameDate? When { get; internal set; }

        /// <summary>Si el jugador ya vio que hicieron match (para el globo de la app).</summary>
        public bool Seen { get; internal set; }

        internal void Add(FlechazoLine line) => _lines.Add(line);

        internal void Talked(string interestId) => _talkedAbout.Add(interestId);
    }
}
