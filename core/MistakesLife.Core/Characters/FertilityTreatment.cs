using MistakesLife.Core.Time;

namespace MistakesLife.Core.Characters
{
    /// <summary>
    /// Un tratamiento de fertilidad en curso (D8-5b), guardado en el jugador: el camino elegido, cuándo es el
    /// próximo intento y cuántos llevan. Ver <see cref="Health.FertilityTreatmentRules"/>.
    /// </summary>
    public sealed class FertilityTreatment
    {
        public FertilityTreatment(string pathId, GameDate started)
        {
            PathId = pathId;
            Started = started;
        }

        /// <summary>El camino (<c>tratamiento.chile.pad</c>).</summary>
        public string PathId { get; }

        /// <summary>Cuándo lo eligieron.</summary>
        public GameDate Started { get; }

        /// <summary>Cuándo es el próximo intento, o null si esperan decidir después de uno que no resultó.</summary>
        public GameDate? NextAttempt { get; set; }

        /// <summary>Cuántos intentos llevan.</summary>
        public int Attempts { get; set; }

        /// <summary>Si el último intento no resultó y todavía no deciden qué hacer.</summary>
        public bool Failed { get; set; }
    }
}
