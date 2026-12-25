using System;
using System.Collections.Generic;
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

        /// <summary>Se cambió a otra psicóloga (idea 76): el avance sigue en la terapia nueva.</summary>
        public const string Changed = "cambio";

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

        /// <summary>Cómo terminó (<see cref="Discharged"/>, <see cref="Quit"/> o <see cref="Changed"/>), o null si sigue.</summary>
        public string? EndReason { get; set; }

        /// <summary>
        /// Cada mes de la terapia (idea 72 "cómo estás este mes"): cuántas sesiones fue y cómo estaba su
        /// ánimo al cerrar el mes. Al cambiarse de psicóloga, los meses siguen en la terapia nueva.
        /// </summary>
        public List<TherapyMonth> Months { get; } = new List<TherapyMonth>();

        public bool Active => End == null;
    }
}
