using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Education;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Estudios en una sola pantalla (D16c, parte 2).</summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Cuántas notas salen en la pantalla que resume.</summary>
        public const int MaxGrades = 4;

        /// <summary>
        /// Tus estudios en una pantalla. Con <paramref name="subjectId"/>, la tarjeta es de ese ramo (el que se tocó);
        /// si no, del que tiene prueba o, sin prueba, del que menos dominas. Null si no vas a un curso.
        /// </summary>
        public StudiesHomeView? StudiesHome(string? subjectId = null)
        {
            SchoolClassView? cls = SchoolClass();
            if (cls == null)
            {
                return null;
            }

            IReadOnlyList<StudySubjectView> subjects = StudySubjects();
            StudySubjectView? subject = subjects.FirstOrDefault(s => s.SubjectId == subjectId) ?? UrgentStudySubjects(1).FirstOrDefault();
            ReportCardView? report = ReportCard();
            List<SubjectGradesView> grades = (report?.Subjects ?? new List<SubjectGradesView>())
                .Where(g => g.Average.Length > 0).OrderByDescending(g => g.Failing).Take(MaxGrades).ToList();
            // En la U, solo el semestre: con la sección y la carrera el título no cabe.
            string title = cls.Section ? Text("ui.sala.semestre", Session.World.Player.SchoolClass!.Level) : cls.Name;
            return new StudiesHomeView(title, subject == null ? null : Focus(subject), grades, report != null, subjects.Count);
        }

        private StudyFocusView Focus(StudySubjectView subject)
        {
            World world = Session.World;
            Character player = world.Player;
            QuestionSetDefinition set = StudyRules.Set(world, Session.Content, player, subject.SubjectId)!;
            string unit = T(StudyRules.CurrentUnit(world, Session.Content, player, set).Id);
            bool test = subject.Upcoming != null;
            string when = T("ui.sala.ahora");
            if (test)
            {
                int month = new GameDate(player.SchoolRecord!.TestWeek).Month;
                when = month == world.Date.Month ? T("ui.sala.este_mes") : Text("ui.sala.en_mes", T("ui.mes." + month));
            }

            // Tu gente primero y sin nadie al final: estudiar con alguien también los acerca.
            IReadOnlyList<StudyPartnerView> all = StudyIntro(subject.SubjectId).Partners;
            List<StudyPartnerView> partners = all.OrderBy(p => p.PersonId.HasValue ? 0 : p.Teacher ? 1 : 2).ToList();
            string? blocked = subject.CanStudy ? null
                : T(StudyRules.InClassWeeks(world, Session.Content, player) ? "ui.estudio.sin_tardes" : "ui.estudio.vacaciones");
            return new StudyFocusView(subject.SubjectId, subject.Name,
                test ? Text(subject.Makeup ? "ui.sala.recuperativa" : "ui.sala.prueba", unit) : unit,
                when, test, subject.Mastery, subject.MasteryLabel, subject.Level, partners, StudyRules.Afternoons, blocked);
        }

        /// <summary>Le agrega a la libreta del año que va la asistencia, los ramos rojos y lo que dice la regla de tu país.</summary>
        private void YearInCourse(ReportCardView card, Character player, SchoolRecord record, IReadOnlyDictionary<string, double> averages, GradeScaleDefinition scale)
        {
            CountryDefinition country = Session.Content.GetCountry(player.Residence!.CountryId);
            EducationStageDefinition? stage = player.SchoolClass == null ? null : country.EducationStages.FirstOrDefault(s => s.Id == player.SchoolClass.StageId);
            if (stage == null)
            {
                return;
            }

            if (stage.MinAttendance.HasValue)
            {
                card.Attendance = (int)Math.Round(100 * GradeRules.Attendance(country, Session.World.Date, record));
                card.MinAttendance = (int)Math.Round(100 * stage.MinAttendance.Value);
            }

            card.Red = card.Subjects.Where(s => s.Failing).ToList();
            int red = card.Red.Count;
            if (red == 0 || stage.Promotion.Count == 0)
            {
                return;
            }

            List<PromotionRuleDefinition> fits = stage.Promotion.Where(r => r.Failed >= red).ToList();
            if (fits.Count == 0)
            {
                card.RedNote = Text("ui.notas.rojo.repites", red, stage.Promotion.Max(r => r.Failed));
            }
            else if (fits.Any(r => !r.MinAverage.HasValue))
            {
                card.RedNote = red == 1 ? T("ui.notas.rojo.uno_pasas") : Text("ui.notas.rojo.varios_pasas", red);
            }
            else
            {
                string needed = MarkText(fits.Min(r => r.MinAverage!.Value));
                string now = MarkText(GradeRules.General(averages, scale)!.Value);
                card.RedNote = red == 1 ? Text("ui.notas.rojo.uno", needed, now) : Text("ui.notas.rojo.varios", red, needed, now);
            }
        }
    }
}
