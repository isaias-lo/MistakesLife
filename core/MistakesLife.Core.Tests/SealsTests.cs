using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// D15-5f, los sellos de una vida (idea 16 aprobada por Isaias el 05-12-2026): el expediente
    /// cerrado se timbra solo con lo que la vida logró de verdad.
    /// </summary>
    public class SealsTests
    {
        private static LifePresenter Adult()
        {
            var session = new LifeSession(RepoPacks.Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new Simulation.WeekCycle().AdvanceWeeks(world, (40 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            return new LifePresenter(session);
        }

        [Fact]
        public void ConTituloYDeuda_TimbraElTitulo_YLaDeudaQuedaNoLograda()
        {
            LifePresenter presenter = Adult();
            Character player = presenter.Session.World.Player;
            player.AddDegree("carrera.software.nivel.analista_programador");
            player.AddDebt(new Debt("deuda.chile.consumo", 300000m, 10, 1));

            ClosedFileView file = presenter.ClosedFile();

            var degree = file.Seals.Single(s => s.Id == "titulo");
            Assert.True(degree.Done);
            Assert.False(file.Seals.Single(s => s.Id == "sin_deudas").Done);
            Assert.False(file.Seals.Single(s => s.Id == "ochenta").Done);
            Assert.Equal("no logrado", file.NotDone);
            Assert.Equal("Vivió 40 años. Sellos de su vida:", file.Lived);
            Assert.StartsWith("Expediente cerrado · año ", file.Kicker);
            int done = file.Seals.Count(s => s.Done);
            Assert.Equal(done + " de " + LifePresenter.SealIds.Length + " sellos de esta vida", file.Count);
            Assert.All(file.Seals.Take(done), s => Assert.True(s.Done));
        }

        [Fact]
        public void LosSellosHablanEnElGeneroDeLaPersona()
        {
            LifePresenter presenter = Adult();
            Character player = presenter.Session.World.Player;
            player.AddDegree("carrera.software.nivel.analista_programador");

            player.Gender = Gender.Female;
            Assert.Contains(presenter.ClosedFile().Seals, s => s.Label == "Titulada");
            player.Gender = Gender.Male;
            Assert.Contains(presenter.ClosedFile().Seals, s => s.Label == "Titulado");
        }

        [Fact]
        public void UnaVidaJugadaHastaElFinal_TieneSuExpedienteCerrado()
        {
            var session = new LifeSession(RepoPacks.Content, 2, "pais.chile");
            session.TimeMachine.Enabled = false;
            var presenter = new LifePresenter(session);
            var decider = new Decisions.AutoDecider(RepoPacks.Content);
            Randomness.GameRandom random = new Randomness.GameRandom(2).Fork("decisiones");
            for (int i = 0; i < 20000 && presenter.Phase != LifePhase.ChoosingHeir && presenter.Phase != LifePhase.Over; i++)
            {
                if (session.Pending != null)
                {
                    session.Choose(decider.Choose(session.World, session.Pending, random));
                }
                else
                {
                    session.Advance(52);
                }
            }

            ClosedFileView file = presenter.ClosedFile();

            Assert.False(session.World.Player.IsAlive);
            Assert.Equal(LifePresenter.SealIds.Length, file.Seals.Count);
            Assert.DoesNotContain(file.Seals, s => s.Label.StartsWith("ui."));
        }
    }
}
