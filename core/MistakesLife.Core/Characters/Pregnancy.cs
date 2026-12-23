using MistakesLife.Core.Time;

namespace MistakesLife.Core.Characters
{
    /// <summary>
    /// Un embarazo en curso (D8-5a), guardado en el jugador aunque se embarace su pareja. Dura nueve meses y
    /// cada paso es un momento: la noticia, la pérdida si pasa, y el parto. Ver <see cref="Health.FertilityRules"/>.
    /// </summary>
    public sealed class Pregnancy
    {
        public Pregnancy(int carrierId, int? otherParentId, GameDate conceived, bool planned, GameDate? loss)
        {
            CarrierId = carrierId;
            Conceived = conceived;
            OtherParentId = otherParentId;
            Planned = planned;
            Loss = loss;
        }

        /// <summary>Quién está embarazada: el jugador o su pareja.</summary>
        public int CarrierId { get; }

        /// <summary>Cuándo empezó.</summary>
        public GameDate Conceived { get; }

        /// <summary>La otra mamá o papá (si se embarazó el jugador, su pareja; si se embarazó la pareja, el jugador).</summary>
        public int? OtherParentId { get; }

        /// <summary>Si lo buscaban.</summary>
        public bool Planned { get; }

        /// <summary>Cuándo se pierde, si se pierde (se decide al empezar, con el azar de la partida).</summary>
        public GameDate? Loss { get; }

        /// <summary>Si ya pasó el momento de la noticia.</summary>
        public bool Told { get; set; }

        /// <summary>Lo que decidieron con un embarazo que no buscaban: <c>tener</c> o <c>adopcion</c> (null si todavía no o si lo buscaban).</summary>
        public string? Decision { get; set; }
    }
}
