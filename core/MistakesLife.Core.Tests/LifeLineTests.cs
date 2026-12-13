using System.Linq;
using MistakesLife.Core.Decisions;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Seeds;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// D15-5d, la línea de tu vida (idea 15 aprobada por Isaias el 05-12-2026): tus hitos por
    /// edad, sacados de tu diario, y lo que vuelve de tu pasado con su palabra.
    /// </summary>
    public class LifeLineTests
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

        [Fact]
        public void UnaVidaNueva_PartePorTuNacimiento()
        {
            var presenter = new LifePresenter(new LifeSession(RepoPacks.Content, 3));

            LifeLineView line = presenter.LifeLine();

            LifeLineEntryView first = line.Entries[0];
            Assert.Equal(0, first.Age);
            Assert.Equal(LifePresenter.LineMilestone, first.Kind);
            Assert.Equal("La línea de tu vida", line.Title);
            Assert.Equal("0 a 0 años", line.Range);
        }

        [Fact]
        public void UnaVidaJugada_TieneHitosPorEdad_QueSonLosTitulosDeSusCapitulos()
        {
            LifePresenter presenter = Play(1, 30);

            LifeLineView line = presenter.LifeLine();

            var milestones = line.Entries.Where(e => e.Kind == LifePresenter.LineMilestone).ToList();
            Assert.True(milestones.Count >= 4, $"Solo {milestones.Count} hitos en 30 años.");
            Assert.Equal(line.Entries.Select(e => e.Age).OrderBy(a => a), line.Entries.Select(e => e.Age));
            var titles = presenter.Chapters().Select(c => c.Title).ToList();
            Assert.All(milestones.Skip(1), m => Assert.Contains(m.Text, titles));
            Assert.All(line.Entries, e => Assert.DoesNotContain("ui.", e.Text));
        }

        [Fact]
        public void LoQueVuelveDeTuPasado_DiceQueVuelveYDeQueDecisionViene()
        {
            // Que vuelva un error depende del azar de la vida: se busca una donde haya vuelto uno
            // (la prueba no depende de una sola semilla).
            LifePresenter presenter = Play(1, 40);
            for (ulong seed = 2; seed < 12 && !presenter.Session.World.Seeds.All.Any(s => s.AwakenedDate != null && s.Origin != null && s.Polarity == SeedPolarity.Negative); seed++)
                presenter = Play(seed, 40);

            LifeLineView line = presenter.LifeLine();

            // Las noches que marcaron algo también son paradas, con su propia etiqueta (11-12-2026).
            var back = line.Entries.Where(e => e.Kind != LifePresenter.LineMilestone && e.Tag != "La noche").ToList();
            Assert.NotEmpty(back);
            Assert.All(back, e =>
            {
                Assert.StartsWith("Vuelve ", e.Tag);
                Assert.False(string.IsNullOrWhiteSpace(e.Text));
                Assert.StartsWith("De ", e.Detail);
            });
            Seed woke = presenter.Session.World.Seeds.All.First(s => s.AwakenedDate != null && s.Origin != null && s.Polarity == SeedPolarity.Negative);
            Assert.Contains(back, e => e.Kind == LifePresenter.LineError && e.Tag == "Vuelve un error");
            Assert.NotNull(woke);
        }
    }
}
