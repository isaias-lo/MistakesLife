using System;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Health
{
    /// <summary>
    /// Una enfermedad que el jugador dejó pasar (B3): sabe el síntoma, no el nombre, porque ningún médico se lo dijo.
    /// Se va si se pasa sola o si se atiende. Ver <see cref="UntreatedRules"/>.
    /// </summary>
    public sealed class UntreatedIllness
    {
        public UntreatedIllness(string diagnosisId, GameDate since)
        {
            DiagnosisId = diagnosisId ?? throw new ArgumentNullException(nameof(diagnosisId));
            Since = since;
        }

        public string DiagnosisId { get; }

        public GameDate Since { get; }

        /// <summary>Cuántos meses empezó con esto encima.</summary>
        public int Months { get; set; }

        /// <summary>Si se complicó: ya no se puede esperar, toca urgencia.</summary>
        public bool Serious { get; set; }
    }
}
