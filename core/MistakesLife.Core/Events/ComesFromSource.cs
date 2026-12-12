using MistakesLife.Core.Time;

namespace MistakesLife.Core.Events
{
    /// <summary>
    /// Lo que hizo el jugador de donde nace un momento con "viene_de": qué fue (una línea del
    /// diario, una foto o un match), cuándo y con quién, si se sabe.
    /// </summary>
    public sealed class ComesFromSource
    {
        public ComesFromSource(string key, GameDate date, int? personId)
        {
            Key = key;
            Date = date;
            PersonId = personId;
        }

        /// <summary>La clave de lo que pasó: "diario.deudas.moroso", "foto.vacaciones" o "flechazo.match".</summary>
        public string Key { get; }

        public GameDate Date { get; }

        /// <summary>La persona de eso (el match), si la hay.</summary>
        public int? PersonId { get; }
    }
}
