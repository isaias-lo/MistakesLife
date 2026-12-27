using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Estudios en una sola pantalla (D16c, parte 2, boceto A aprobado por Isaias el 27-12-2026): tu curso, qué
    /// estudiar ahora con quien quieras y tus notas. La libreta completa es <see cref="LifePresenter.ReportCard"/>.
    /// </summary>
    public sealed class StudiesHomeView
    {
        public StudiesHomeView(string title, FreeTimeView? freeTime, StudyFocusView? focus, IReadOnlyList<SubjectGradesView> grades, bool hasReport, int subjects)
        {
            Title = title;
            FreeTime = freeTime;
            Focus = focus;
            Grades = grades;
            HasReport = hasReport;
            Subjects = subjects;
        }

        /// <summary>"7º básico A", "Sección 2 A · Enfermería".</summary>
        public string Title { get; }

        public FreeTimeView? FreeTime { get; }

        /// <summary>Qué estudiar ahora; null si tu curso no tiene ramos con preguntas.</summary>
        public StudyFocusView? Focus { get; }

        /// <summary>Hasta cuatro notas: primero las rojas.</summary>
        public IReadOnlyList<SubjectGradesView> Grades { get; }

        /// <summary>Si hay libreta que abrir.</summary>
        public bool HasReport { get; }

        /// <summary>Cuántos ramos se pueden estudiar con preguntas.</summary>
        public int Subjects { get; }
    }
}
