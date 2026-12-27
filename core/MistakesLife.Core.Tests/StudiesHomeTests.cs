using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Education;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>Estudios en una sola pantalla (D16c, parte 2): qué estudiar ahora, con quién, tus notas y tu libreta.</summary>
    public class StudiesHomeTests
    {
        private const string Math = "ramo.chile.matematica";
        private const string History = "ramo.chile.historia";

        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una vida en Chile en clases a esa edad, con el horario libre y sin prueba anunciada.</summary>
        private static LifeSession InClass(int age)
        {
            var session = new LifeSession(Content, 3, "pais.chile");
            session.TimeMachine.Enabled = false;
            Character player = session.World.Player;
            while (player.AgeInYears(session.World.Date) < age || !SchoolRules.InClasses(session.World, Content, player)
                || StudyRules.Sets(session.World, Content, player).Count == 0 || session.Pending != null)
            {
                if (session.Pending != null)
                {
                    session.Choose(session.Pending.AvailableOptions[0]);
                    continue;
                }

                session.Advance(1);
            }

            player.Routine = new Routine("libre");
            player.SchoolRecord!.TestSubjectId = null;
            player.SchoolRecord.TestMark = null;
            return session;
        }

        private static SchoolRecord Record(LifeSession session) => session.World.Player.SchoolRecord!;

        private static void Marks(LifeSession session, params (string Subject, double Mark)[] marks)
        {
            Record(session).Marks.Clear();
            foreach ((string subject, double mark) in marks)
            {
                Record(session).Marks[subject] = new List<double> { mark };
            }
        }

        private static LifePresenter Presenter(LifeSession session) => new LifePresenter(session);

        [Fact]
        public void ConPruebaAnunciada_LaTarjetaEsDeEseRamo_YDiceQueEsEsteMes()
        {
            LifeSession session = InClass(12);
            Record(session).TestSubjectId = History;
            Record(session).TestWeek = session.World.Date.TotalWeeks;

            StudyFocusView focus = Presenter(session).StudiesHome()!.Focus!;

            Assert.Equal(History, focus.SubjectId);
            Assert.True(focus.IsTest);
            Assert.Equal("Este mes", focus.When);
            Assert.StartsWith("Prueba: ", focus.Title);
        }

        [Fact]
        public void SinPrueba_LaTarjetaEsDelRamoQueMenosDominas()
        {
            LifeSession session = InClass(12);
            foreach (string subject in Record(session).Mastery.Keys.ToList())
            {
                Record(session).Mastery[subject] = subject == Math ? 10 : 70;
            }

            StudyFocusView focus = Presenter(session).StudiesHome()!.Focus!;

            Assert.Equal(Math, focus.SubjectId);
            Assert.False(focus.IsTest);
        }

        [Fact]
        public void AlTocarOtroRamo_LaTarjetaPasaAEseRamo()
        {
            LifeSession session = InClass(12);

            Assert.Equal(History, Presenter(session).StudiesHome(History)!.Focus!.SubjectId);
        }

        [Fact]
        public void ConQuienEstudias_TodosSePuedenElegirDeVerdad_YSiempreSePuedeSinNadie()
        {
            LifeSession session = InClass(12);
            StudyFocusView focus = Presenter(session).StudiesHome()!.Focus!;

            Assert.InRange(focus.Partners.Count, 1, 4);
            Assert.Contains(focus.Partners, p => p.PersonId == null && !p.Teacher);
            StudyPartnerView first = focus.Partners[0];
            Presenter(session).StartStudy(focus.SubjectId, first.Teacher ? null : first.PersonId, first.Teacher);
            Assert.NotNull(session.Study);
        }

        [Fact]
        public void SinTiempoLibre_LaTarjetaDicePorQueNoSePuede()
        {
            LifeSession session = InClass(12);
            FreeTimeRules.ThisMonth(session.World, session.World.Player);
            StudyFocusView before = Presenter(session).StudiesHome()!.Focus!;
            Assert.Null(before.Blocked);
            while (Presenter(session).StudiesHome()!.Focus!.Blocked == null)
            {
                Presenter(session).StartStudy(Math, null, false);
                Presenter(session).FinishStudy();
            }

            Assert.Equal("No te queda tiempo libre este mes.", Presenter(session).StudiesHome()!.Focus!.Blocked);
        }

        [Fact]
        public void TusNotas_PrimeroLasRojas_YComoMuchoCuatro()
        {
            LifeSession session = InClass(12);
            Marks(session, (Math, 6.0), (History, 3.2), ("ramo.chile.ingles", 5.5), ("ramo.chile.musica", 6.5), ("ramo.chile.artes", 6.1));

            IReadOnlyList<SubjectGradesView> grades = Presenter(session).StudiesHome()!.Grades;

            Assert.Equal(4, grades.Count);
            Assert.True(grades[0].Failing);
            Assert.Equal(History, grades[0].SubjectId);
        }

        [Fact]
        public void Libreta_ConUnRamoRojo_DiceElPromedioQueNecesitas()
        {
            LifeSession session = InClass(12);
            Marks(session, (Math, 6.0), (History, 3.0));

            ReportCardView card = Presenter(session).ReportCard()!;

            Assert.Equal(new[] { History }, card.Red.Select(r => r.SubjectId));
            Assert.Equal("Con un solo ramo rojo pasas si tu promedio es 4,5 o más. Vas en 4,5.", card.RedNote);
        }

        [Fact]
        public void Libreta_ConTresRamosRojos_DiceQueAsiRepites()
        {
            LifeSession session = InClass(12);
            Marks(session, (Math, 3.0), (History, 3.0), ("ramo.chile.ingles", 3.0));

            Assert.Equal("Con 3 ramos rojos repites de curso. Se puede pasar con 2 a lo más.", Presenter(session).ReportCard()!.RedNote);
        }

        [Fact]
        public void Libreta_SinRojos_NoAdvierteNada()
        {
            LifeSession session = InClass(12);
            Marks(session, (Math, 6.0));

            Assert.Empty(Presenter(session).ReportCard()!.Red);
            Assert.Equal(string.Empty, Presenter(session).ReportCard()!.RedNote);
        }

        [Fact]
        public void Libreta_MuestraTuAsistencia_ConElMinimoDelPais()
        {
            LifeSession session = InClass(12);
            Marks(session, (Math, 6.0));
            Record(session).Absences = 0;
            ReportCardView full = Presenter(session).ReportCard()!;
            Record(session).Absences = 3;
            ReportCardView less = Presenter(session).ReportCard()!;

            Assert.Equal(100, full.Attendance);
            Assert.Equal(85, full.MinAttendance);
            Assert.True(less.Attendance < 100);
        }

        [Fact]
        public void SinColegioNiCarrera_NoHayPantallaDeEstudios()
        {
            var session = new LifeSession(Content, 3, "pais.chile");

            Assert.Null(Presenter(session).StudiesHome());
        }
    }
}
