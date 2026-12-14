using System.Linq;
using MistakesLife.Core.Decisions;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Time;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>"Tu vida" (opción A del 14-12-2026): los módulos en cinco grupos fijos, con lo que te espera arriba.</summary>
    public class LifeGroupsTests
    {
        private static LifeSession Played(ulong seed, int years)
        {
            var session = new LifeSession(RepoPacks.Content, seed);
            var decider = new AutoDecider(RepoPacks.Content);
            GameRandom random = new GameRandom(seed).Fork("decisiones");
            int target = years * GameDate.WeeksPerYear;
            while (session.World.Player.IsAlive && session.World.Player.AgeInWeeks(session.World.Date) < target)
            {
                PendingEvent? pending = session.Pending;
                if (pending != null)
                {
                    session.Choose(decider.Choose(session.World, pending, random));
                    continue;
                }

                session.Advance(4);
            }

            return session;
        }

        [Fact]
        public void TuVida_SiempreTieneLosCincoGruposEnOrden_ConNombreYTexto()
        {
            LifeGroupsView view = new LifePresenter(new LifeSession(RepoPacks.Content, 3)).LifeGroups();

            Assert.Equal(new[] { "cuerpo", "casa", "pega", "tiempo", "papeles" }, view.Groups.Select(g => g.Id).ToArray());
            Assert.All(view.Groups, g => Assert.DoesNotContain("ui.", g.Title));
            Assert.All(view.Groups.SelectMany(g => g.Modules), m =>
            {
                Assert.DoesNotContain("ui.", m.Title);
                Assert.DoesNotContain("ui.", m.Line);
                Assert.DoesNotContain("ui.", m.Section);
            });
        }

        [Fact]
        public void Guagua_TieneSalud_YTrabajoConCandadoQueDiceLoQuePide()
        {
            LifeGroupsView view = new LifePresenter(new LifeSession(RepoPacks.Content, 3)).LifeGroups();

            LifeModuleView health = view.Groups.Single(g => g.Id == "cuerpo").Modules.Single(m => m.Id == "salud");
            LifeModuleView work = view.Groups.Single(g => g.Id == "pega").Modules.Single(m => m.Id == "trabajo");
            Assert.True(health.IsOpen);
            Assert.False(work.IsOpen);
            Assert.False(string.IsNullOrWhiteSpace(work.Locked));
        }

        [Fact]
        public void Adulto_AbreTrabajoYDondeVives_YElGrupoSumaLoQueEspera()
        {
            LifeSession session = Played(7, 30);
            Assert.True(session.World.Player.IsAlive);
            LifeGroupsView view = new LifePresenter(session).LifeGroups();

            Assert.True(view.Groups.Single(g => g.Id == "pega").Modules.Single(m => m.Id == "trabajo").IsOpen);
            Assert.All(view.Groups, g => Assert.Equal(g.Modules.Sum(m => m.Badge), g.Badge));
            Assert.All(view.Waiting, w => Assert.Contains(view.Groups.SelectMany(g => g.Modules), m => m.Id == w.ModuleId));
        }
    }
}
