using System;
using System.Collections.Generic;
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

        [Theory]
        [InlineData("pais.chile", "4° medio", "PAES")]
        [InlineData("pais.argentina", "último año", "secundario")]
        public void TusDiecisieteAnos_SonPocosMomentosEnOrdenYUnCarnet(string country, string arrival, string next)
        {
            for (ulong seed = 1; seed <= 6; seed++)
            {
                var session = new LifeSession(RepoPacks.Content, seed, country);
                var presenter = new LifePresenter(session);
                Assert.Null(presenter.Childhood());
                session.LiveChildhood();
                ChildhoodView childhood = presenter.Childhood()!;

                Assert.InRange(childhood.Steps.Count, 3, LifePresenter.MaxChildhoodSteps);
                Assert.Equal(ChildhoodStepView.Birth, childhood.Steps[0].Kind);
                Assert.Equal(childhood.Steps.OrderBy(s => s.Age).Select(s => s.Title), childhood.Steps.Select(s => s.Title));
                Assert.Equal(childhood.Steps.Count, childhood.Steps.Select(s => s.Title).Distinct().Count());
                Assert.All(childhood.Steps, s =>
                {
                    Assert.InRange(s.Age, 0, 18);
                    Assert.Equal(s.Age, s.You.AgeInYears);
                    Assert.InRange(s.People.Count, 0, 2);
                    AssertReadable(s.Title, s.Line, s.Stamp, s.AgeWord);
                });

                ChildhoodCarnetView carnet = childhood.Carnet;
                Assert.Contains(arrival, carnet.Title);
                Assert.Contains(next, carnet.NextTitle);
                Assert.Equal(4, carnet.Stats.Count);
                Assert.NotEmpty(carnet.Average);
                Assert.All(carnet.Years, y => Assert.InRange(y.Height, 0f, 1f));
                // La cara al lado de "con tu mamá y Alonso" es de quien te cría, y falta solo si no hay nadie.
                var player = session.World.Player;
                Assert.True(carnet.HomeFace == null || carnet.HomeFace.Id == player.MotherId || carnet.HomeFace.Id == player.FatherId || carnet.HomeFace.Id == player.LivesWithId);
                AssertReadable(carnet.Title, carnet.Place, carnet.Home, carnet.AverageTitle, carnet.NextTitle, carnet.Next);
            }
        }

        [Fact]
        public void TusDiecisieteAnos_LoQueVolvioMuestraTambienCuandoSeGuardo()
        {
            int returned = 0;
            for (ulong seed = 1; seed <= 12; seed++)
            {
                var session = new LifeSession(RepoPacks.Content, seed, "pais.chile");
                session.LiveChildhood();
                IReadOnlyList<ChildhoodStepView> steps = new LifePresenter(session).Childhood()!.Steps;
                int back = steps.ToList().FindIndex(s => s.Kind == ChildhoodStepView.Good || s.Kind == ChildhoodStepView.Error || s.Kind == ChildhoodStepView.Back);
                if (back >= 0)
                {
                    returned++;
                    Assert.Contains(steps, s => s.Kind == ChildhoodStepView.Kept);
                    Assert.All(steps.Where(s => s.Kind != ChildhoodStepView.Birth && s.Kind != ChildhoodStepView.Milestone), s => Assert.NotEmpty(s.Stamp));
                }
            }

            Assert.True(returned > 0, "En 12 infancias no volvió nada.");
        }

        [Fact]
        public void RecuerdosDeLaInfancia_CuentanSemillasYLineasQueExisten()
        {
            Assert.All(RepoPacks.Content.ChildhoodMemories.Where(m => m.IsSeed), m => Assert.True(RepoPacks.Content.HasSeedType(m.Source), m.Source));
            Assert.All(RepoPacks.Content.ChildhoodMemories.Where(m => !m.IsSeed), m => Assert.NotNull(RepoPacks.Content.ChapterTitleFor(m.Source)));
        }

        [Fact]
        public void ObjetosDeLosRecuerdos_TienenSuModelo3D()
        {
            string models = System.IO.Path.Combine(RepoPacks.Directory, "..", "unity", "Assets", "MistakesLife", "Resources", "Modelos");
            var ids = RepoPacks.Content.ChildhoodMemories.SelectMany(m => new[] { m.ObjectId, m.BackObjectId }).Where(id => id != null).Distinct().ToList();
            Assert.NotEmpty(ids);
            Assert.All(ids, id => Assert.True(System.IO.File.Exists(System.IO.Path.Combine(models, id + ".fbx")), id));
        }

        /// <summary>Nada de claves sueltas ni marcas sin cambiar en lo que lee el jugador.</summary>
        private static void AssertReadable(params string[] texts) =>
            Assert.All(texts, t => Assert.False(t.Contains('{') || t.StartsWith("ui.", StringComparison.Ordinal) || t.StartsWith("infancia.", StringComparison.Ordinal), t));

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
