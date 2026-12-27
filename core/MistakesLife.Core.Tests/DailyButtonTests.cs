using MistakesLife.Core.Characters;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Education;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>El botón de la barra que se llama como tu vida: Colegio, La U o Trabajo (D16c).</summary>
    public class DailyButtonTests
    {
        private static LifeSession Life(int age)
        {
            var session = new LifeSession(RepoPacks.Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            new WeekCycle().AdvanceWeeks(session.World, age * GameDate.WeeksPerYear);
            return session;
        }

        private static DailyButtonView Button(LifeSession session) => new LifePresenter(session).DailyButton();

        private static void Work(LifeSession session, JobKind kind) =>
            session.World.Player.Job = new Job(kind, 900000m, 1);

        private static void UntilMonth(LifeSession session, int month)
        {
            while (session.World.Date.Month != month)
            {
                new WeekCycle().AdvanceWeeks(session.World, 1);
            }
        }

        [Fact]
        public void AntesDelColegio_DiceColegio_PeroTodaviaNoAbre()
        {
            DailyButtonView button = Button(Life(2));

            Assert.Equal(DailyButtonView.School, button.Kind);
            Assert.False(button.Enabled);
        }

        [Fact]
        public void EnElColegio_DiceColegio()
        {
            var session = new LifeSession(RepoPacks.Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            while (session.PlayerAgeInYears < 10)
            {
                if (session.Pending != null)
                {
                    session.Choose(session.Pending.AvailableOptions[0]);
                    continue;
                }

                session.Advance(4);
            }

            DailyButtonView button = Button(session);

            Assert.Equal("Colegio", button.Label);
            Assert.Equal("estudios", button.Group);
            Assert.True(button.Enabled);
        }

        [Theory]
        [InlineData("pais.chile")]
        [InlineData("pais.argentina")]
        public void AlTerminarElColegio_YaNoDiceColegio_AunqueGuardesTuLibreta(string country)
        {
            var session = new LifeSession(RepoPacks.Content, 1, country);
            session.TimeMachine.Enabled = false;
            while (session.PlayerAgeInYears < 24 && !session.IsOver)
            {
                if (session.Pending != null)
                {
                    session.Choose(session.Pending.AvailableOptions[0]);
                    continue;
                }

                session.Advance(4);
            }

            session.World.Player.Studies = null;
            session.World.Player.SchoolClass = null;

            Assert.NotNull(new LifePresenter(session).ReportCard());
            Assert.Equal(DailyButtonView.Work, Button(session).Kind);
        }

        [Theory]
        [InlineData(JobKind.Freelance)]
        [InlineData(JobKind.Employee)]
        public void SiTrabajas_AunqueSeaPorTuCuenta_DiceTrabajoYSePuedeTocar(JobKind kind)
        {
            LifeSession session = Life(30);
            Work(session, kind);

            DailyButtonView button = Button(session);

            Assert.Equal("Trabajo", button.Label);
            Assert.Equal("trabajo", button.Group);
            Assert.True(button.Enabled);
        }

        [Fact]
        public void SiEstudiasEnLaU_DiceLaU_YSiAdemasTrabajasQuedaAUnToque()
        {
            LifeSession session = Life(20);
            session.World.Player.Studies = new CareerStudies("carrera.software", "carrera.software.nivel.ingenieria_civil_computacion", "universidad", 11);
            UntilMonth(session, 5);

            Assert.Equal("La U", Button(session).Label);
            Assert.Null(Button(session).Other);

            Work(session, JobKind.Freelance);
            Assert.Equal(DailyButtonView.University, Button(session).Kind);
            Assert.Equal(DailyButtonView.Work, Button(session).Other);

            // En las vacaciones de verano no hay clases: manda la pega.
            UntilMonth(session, 1);
            Assert.Equal(DailyButtonView.Work, Button(session).Kind);
            Assert.Equal(DailyButtonView.University, Button(session).Other);
        }

        /// <summary>Un adulto que ya salió del colegio y todavía guarda su libreta de cuarto medio.</summary>
        private static LifeSession Graduated()
        {
            LifeSession session = Life(24);
            var record = new SchoolRecord();
            record.LastFinals["ramo.chile.matematica"] = 5.5;
            session.World.Player.SchoolRecord = record;
            UntilMonth(session, 5);
            return session;
        }

        [Fact]
        public void AdultoConPega_QueGuardaSuLibretaDelColegio_DiceTrabajo()
        {
            LifeSession session = Graduated();
            Work(session, JobKind.Employee);

            DailyButtonView button = Button(session);

            Assert.Equal(DailyButtonView.Work, button.Kind);
            Assert.Null(button.Other);
        }

        [Fact]
        public void AdultoSinPega_QueGuardaSuLibretaDelColegio_DiceTrabajo()
        {
            Assert.Equal(DailyButtonView.Work, Button(Graduated()).Kind);
        }
    }
}
