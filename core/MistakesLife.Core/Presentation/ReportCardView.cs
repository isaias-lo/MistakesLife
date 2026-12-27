using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Tu libreta de notas: los ramos del año que va (o, en vacaciones, las notas finales del
    /// año pasado) y el promedio general.
    /// </summary>
    public sealed class ReportCardView
    {
        public ReportCardView(IReadOnlyList<SubjectGradesView> subjects, string? general, bool finals, int repeatedYears, bool semester = false)
        {
            Semester = semester;
            Subjects = subjects;
            General = general;
            Finals = finals;
            RepeatedYears = repeatedYears;
        }

        /// <summary>Los ramos, en el orden de la etapa.</summary>
        public IReadOnlyList<SubjectGradesView> Subjects { get; }

        /// <summary>El promedio general ("5,9"); null si todavía no hay notas.</summary>
        public string? General { get; }

        /// <summary>Si son las notas finales del año que terminó (en vacaciones) y no las del año que va.</summary>
        public bool Finals { get; }

        /// <summary>Si es la libreta de un semestre de la universidad, el CFT o el instituto: las finales son del último semestre cerrado.</summary>
        public bool Semester { get; }

        /// <summary>Cuántos años repitió.</summary>
        public int RepeatedYears { get; }

        /// <summary>
        /// El timbre de la libreta cuando son notas finales ("Aprobado", "Repitió"): lo que quedó
        /// anotado al cerrar el año o el semestre. Vacío si el año va en curso o no se sabe.
        /// </summary>
        public string Verdict { get; set; } = string.Empty;

        /// <summary>Si el timbre es una buena noticia (pasó de curso, aprobó el semestre).</summary>
        public bool VerdictGood { get; set; }

        /// <summary>La frase que acompaña al timbre ("Pasaste de curso"); vacía si no hay timbre.</summary>
        public string VerdictNote { get; set; } = string.Empty;

        /// <summary>Tu asistencia del año que va, de 0 a 100; null si el año no va en curso o tu país no pide un mínimo.</summary>
        public int? Attendance { get; set; }

        /// <summary>La asistencia mínima para pasar de curso (85 en Chile): la raya de la barra.</summary>
        public int MinAttendance { get; set; }

        /// <summary>Los ramos que van bajo la nota para aprobar en el año que va.</summary>
        public IReadOnlyList<SubjectGradesView> Red { get; set; } = new List<SubjectGradesView>();

        /// <summary>Qué pasa si el año cerrara así, con la regla de tu país; vacío si no hay ramos rojos.</summary>
        public string RedNote { get; set; } = string.Empty;
    }
}
