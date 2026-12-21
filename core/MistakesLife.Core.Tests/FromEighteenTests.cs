using System;
using System.Linq;
using MistakesLife.Core.Content;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>Desde los 18 (P4d): el simulador vive tu infancia y te entrega la vida en el último año del colegio.</summary>
    public class FromEighteenTests
    {
        [Theory]
        [InlineData("pais.chile", "etapa.chile.media", 4)]
        [InlineData("pais.argentina", "etapa.argentina.secundaria", 6)]
        public void VivirLaInfancia_EntregaLaVida_AlEmpezarElUltimoAnoDelColegio(string country, string stage, int level)
        {
            for (ulong seed = 1; seed <= 3; seed++)
            {
                var session = new LifeSession(RepoPacks.Content, seed, country);
                session.LiveChildhood();

                var player = session.World.Player;
                Assert.True(player.IsAlive);
                Assert.Equal(session.World.Date, session.World.TookOverDate);
                Assert.Null(session.Pending);
                Assert.Empty(session.Cards);
                Assert.InRange(player.AgeInYears(session.World.Date), 16, 18);
                Assert.Equal(stage, player.SchoolClass?.StageId);
                Assert.Equal(level, player.SchoolClass?.Level);
            }
        }

        [Fact]
        public void VivirLaInfancia_TodoLoTuyoLoDecideLaCostumbre_NuncaElJugador()
        {
            var session = new LifeSession(RepoPacks.Content, 4, "pais.chile");
            session.LiveChildhood();

            var chosen = session.World.EventHistory.Where(r => r.CharacterId == session.World.PlayerId && r.ChosenOption.HasValue).ToList();
            Assert.NotEmpty(chosen);
            Assert.All(chosen, r => Assert.True(r.ByHabit, r.EventId));
        }

        [Fact]
        public void VivirLaInfancia_SoloAlEmpezarLaVida()
        {
            var session = new LifeSession(RepoPacks.Content, 5, "pais.chile");
            session.LiveChildhood();
            Assert.Throws<InvalidOperationException>(() => session.LiveChildhood());
        }

        [Fact]
        public void TuInfanciaEnUnMinuto_TraeRecuerdosConFotoYConQueLlegas()
        {
            var normal = new LifePresenter(new LifeSession(RepoPacks.Content, 6, "pais.chile"));
            Assert.Null(normal.Childhood());

            var session = new LifeSession(RepoPacks.Content, 6, "pais.chile");
            var presenter = new LifePresenter(session);
            Assert.Contains("4° medio", presenter.TakeOverMoment());
            session.LiveChildhood();

            ChildhoodView childhood = presenter.Childhood()!;
            Assert.True(childhood.Alive);
            Assert.True(childhood.Memories.Count >= 3, $"Solo {childhood.Memories.Count} recuerdos");
            Assert.Contains(childhood.Memories, m => m.Photo != null);
            Assert.All(childhood.Memories, m => Assert.True(m.Age < 18));
            Assert.Equal("Llegas a 4° medio con", childhood.ArrivalTitle);
            Assert.Contains(childhood.Arrival, a => a.StartsWith("Promedio ", StringComparison.Ordinal));
            Assert.Contains("La PAES en noviembre", childhood.Arrival);
            Assert.Contains(childhood.Arrival, a => a.StartsWith("Vives ", StringComparison.Ordinal));
            Assert.DoesNotContain(childhood.Arrival.Concat(new[] { childhood.Title, childhood.Range, childhood.Start }), t => t.StartsWith("ui.", StringComparison.Ordinal));
        }

        [Fact]
        public void Guardar_ConservaCuandoTomasteTuVida()
        {
            var session = new LifeSession(RepoPacks.Content, 7, "pais.argentina");
            session.LiveChildhood();

            LifeSession loaded = LifeSession.Load(RepoPacks.Content, session.SaveToText());
            Assert.Equal(session.World.TookOverDate, loaded.World.TookOverDate);
            Assert.Null(LifeSession.Load(RepoPacks.Content, new LifeSession(RepoPacks.Content, 7).SaveToText()).World.TookOverDate);
        }
    }
}
