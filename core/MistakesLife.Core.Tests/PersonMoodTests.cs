using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Decisions;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Time;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// D15-5g, las caras que reaccionan (idea 14 aprobada por Isaias el 05-12-2026): cada persona de
    /// tu gente tiene una palabra, un motivo y un gesto según cómo está contigo.
    /// </summary>
    public class PersonMoodTests
    {
        private static LifePresenter Play(ulong seed, int years)
        {
            var session = new LifeSession(RepoPacks.Content, seed);
            session.TimeMachine.Enabled = false;
            var decider = new AutoDecider(RepoPacks.Content);
            GameRandom random = new GameRandom(seed).Fork("decisiones");
            int target = years * GameDate.WeeksPerYear;
            while (session.World.Player.IsAlive && session.World.Player.AgeInWeeks(session.World.Date) < target)
            {
                PendingEvent? pending = session.Pending;
                if (pending == null)
                {
                    session.Advance(4);
                    continue;
                }

                session.Choose(decider.Choose(session.World, pending, random));
            }

            return new LifePresenter(session);
        }

        [Theory]
        [InlineData(80, 80, 80, "sonrisa")]
        [InlineData(50, 80, 80, "")]
        [InlineData(20, 80, 80, "pena")]
        [InlineData(80, 80, 20, "cansancio")]
        [InlineData(80, 20, 80, "cansancio")]
        public void TuCara_SegunComoEstas_TieneSuGesto(int happiness, int health, int energy, string expression)
        {
            var session = new LifeSession(RepoPacks.Content, 7);
            Stats stats = session.World.Player.Stats;
            stats.Happiness = happiness;
            stats.Health = health;
            stats.Energy = energy;

            Assert.Equal(expression, new LifePresenter(session).PlayerExpression());
        }

        [Fact]
        public void EnLaCasa_CadaPersona_LlevaElMismoGestoQueEnSuFoto()
        {
            LifePresenter presenter = Play(7, 20);

            var members = presenter.Snapshot().Home.Members;

            Assert.Contains(members, m => m.IsPlayer);
            Assert.All(members, m => Assert.Equal(m.IsPlayer ? presenter.PlayerExpression() : presenter.PersonFigure(m.Id)!.Expression, m.Expression));
        }

        [Theory]
        [InlineData(80, 0, LifePresenter.MoodHappy, "sonrisa")]
        [InlineData(45, 0, LifePresenter.MoodCalm, "")]
        [InlineData(20, 0, LifePresenter.MoodDistant, "pena")]
        [InlineData(90, 60, LifePresenter.MoodUpset, "enojo")]
        public void ElAnimo_SaleDelCarinoYDelRencor(int affection, int resentment, string kind, string expression)
        {
            var toward = new Relationship(1, affection, 50, 50, resentment);

            Assert.Equal(kind, LifePresenter.MoodKind(toward));
            Assert.Equal(expression, LifePresenter.ExpressionOf(kind));
        }

        [Fact]
        public void TuGente_TienePalabraYMotivoSinClaves_YLaFotoLlevaElGesto()
        {
            LifePresenter presenter = Play(1, 25);

            var close = presenter.People().Close.Where(p => p.IsAlive).ToList();
            Assert.NotEmpty(close);
            foreach (PersonRowView row in close)
            {
                PersonMoodView? mood = presenter.PersonMood(row.Id);
                Assert.NotNull(mood);
                Assert.False(string.IsNullOrEmpty(mood!.Word));
                Assert.False(string.IsNullOrEmpty(mood.Reason));
                Assert.DoesNotContain("ui.", mood.Word + mood.Reason);
                Assert.Equal(mood.Expression, presenter.PersonFigure(row.Id)!.Expression);
            }
        }

        [Fact]
        public void ConQuienVivisteUnMomento_ElMotivoDiceQuePasoYEnQueMes()
        {
            LifePresenter presenter = Play(2, 30);

            var reasons = presenter.People().Close.Where(p => p.IsAlive)
                .Select(p => presenter.PersonMood(p.Id)!.Reason).ToList();
            Assert.Contains(reasons, r => r.EndsWith(")"));
            // Nunca una cuenta de días ("hace 3 días"); una opción elegida sí puede decir "al día siguiente".
            Assert.DoesNotContain(reasons, r => System.Text.RegularExpressions.Regex.IsMatch(r, @"\d+ días?\b"));
        }

        [Fact]
        public void ElJugadoryLosQueNoExisten_NoTienenAnimo()
        {
            var presenter = new LifePresenter(new LifeSession(RepoPacks.Content, 4));

            Assert.Null(presenter.PersonMood(presenter.Session.World.Player.Id));
            Assert.Null(presenter.PersonMood(-999));
            Assert.Equal(string.Empty, presenter.PersonFigure(presenter.Session.World.Player.Id)!.Expression);
        }
    }
}
