using System;
using System.Collections.Generic;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Health
{
    /// <summary>
    /// Una línea de la ficha médica (D8-1): un diagnóstico que dio un médico, cuándo, si se
    /// trata, quién lo dijo y dónde. La ficha solo crece: lo que se anotó no se borra, como en
    /// una ficha real.
    /// </summary>
    public sealed class MedicalEntry
    {
        /// <summary>Se trata (toma el remedio, va a sus controles).</summary>
        public const string Treated = "en_tratamiento";

        /// <summary>Se lo dijeron, pero no se trata.</summary>
        public const string Untreated = "sin_tratamiento";

        /// <summary>Los estados que puede tener un diagnóstico.</summary>
        public static readonly string[] States = { Treated, Untreated };

        public MedicalEntry(string diagnosisId, GameDate date, string state, int? doctorId, string? placeId, IReadOnlyList<string>? causes = null)
        {
            if (string.IsNullOrWhiteSpace(diagnosisId))
            {
                throw new ArgumentException("Falta el diagnóstico.", nameof(diagnosisId));
            }

            if (Array.IndexOf(States, state) < 0)
            {
                throw new ArgumentException($"Estado '{state}' no existe (usa {string.Join(", ", States)}).", nameof(state));
            }

            DiagnosisId = diagnosisId;
            Date = date;
            State = state;
            DoctorId = doctorId;
            PlaceId = placeId;
            Causes = causes ?? Array.Empty<string>();
        }

        /// <summary>Id del diagnóstico (<c>diagnostico.hipertension</c>).</summary>
        public string DiagnosisId { get; }

        /// <summary>Cuándo se lo dijeron.</summary>
        public GameDate Date { get; }

        /// <summary>Uno de <see cref="States"/>.</summary>
        public string State { get; }

        /// <summary>El médico que lo dijo (la persona del momento), o null si no fue con alguien con nombre.</summary>
        public int? DoctorId { get; }

        /// <summary>Dónde se lo dijeron (un lugar de atención), o null.</summary>
        public string? PlaceId { get; }

        /// <summary>
        /// Las causas de su vida que el médico vio ese día (ids de <c>causa.</c> de ese diagnóstico),
        /// en el orden del paquete. Vacío si el diagnóstico no tiene causas o no tenía ninguna.
        /// </summary>
        public IReadOnlyList<string> Causes { get; }

        /// <summary>
        /// Dónde sacó el remedio de esta receta (D8-E1c): una forma del paquete
        /// (<c>forma.bioequivalente</c>, <c>forma.marca</c>, <c>forma.popular</c>), <see cref="FromClinic"/> si
        /// se lo dio el consultorio, o null si todavía no lo compra.
        /// </summary>
        public string? MedicineForm { get; set; }

        /// <summary>Lo que pagó por el remedio, en pesos de ese día (0 si fue gratis o no lo compró).</summary>
        public decimal MedicinePaid { get; set; }

        /// <summary>El consultorio le entregó el remedio gratis.</summary>
        public const string FromClinic = "forma.cesfam";
    }
}
