using System;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Health
{
    /// <summary>
    /// Una terapia con psicóloga (D8-4a): con quién, de qué forma (GES, bono, particular), cuántas sesiones
    /// lleva y cuánto avanzó (100 es el alta). Termina con el alta o cuando el jugador la deja.
    /// </summary>
    public sealed class Therapy
    {
        /// <summary>Terminó con el alta.</summary>
        public const string Discharged = "alta";

        /// <summary>El jugador la dejó a medias.</summary>
        public const string Quit = "dejo";

        public Therapy(string formId, int therapistId, string diagnosisId, GameDate start)
        {
            if (string.IsNullOrWhiteSpace(formId) || string.IsNullOrWhiteSpace(diagnosisId))
            {
                throw new ArgumentException("Falta la forma o el diagnóstico de la terapia.");
            }

            FormId = formId;
            TherapistId = therapistId;
            DiagnosisId = diagnosisId;
            Start = start;
        }

        public string FormId { get; }

        /// <summary>La psicóloga: una persona con nombre.</summary>
        public int TherapistId { get; }

        public string DiagnosisId { get; }

        public GameDate Start { get; }

        /// <summary>Sesiones a las que fue.</summary>
        public int Sessions { get; set; }

        /// <summary>Cuánto avanzó, de 0 a 100 (el alta).</summary>
        public int Progress { get; set; }

        /// <summary>Cuándo terminó, o null si sigue.</summary>
        public GameDate? End { get; set; }

        /// <summary>Cómo terminó (<see cref="Discharged"/> o <see cref="Quit"/>), o null si sigue.</summary>
        public string? EndReason { get; set; }

        public bool Active => End == null;
    }
}
