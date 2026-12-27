using System.Linq;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Ordenar tu celular (idea 10 de los logos, aprobada por Isaias el 07-12-2026): el jugador cambia
    /// de lugar sus apps; el orden se guarda y las apps nuevas llegan al final.
    /// </summary>
    public class PhoneOrderTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una vida en Chile a los 20 años, con celular, correo, Mensajito e Instante.</summary>
        private static LifeSession WithPhone()
        {
            var session = new LifeSession(Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (20 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Run(world, "jugador.dar_celular()");
            Run(world, "jugador.crear_correo()");
            Run(world, "jugador.instalar_app('app.mensajito')");
            Run(world, "jugador.instalar_app('app.instante')");
            return session;
        }

        private static void Run(World world, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(world, Content, world.Player, null, readOnly: false));

        private static string[] Ids(LifePresenter presenter) => presenter.Phone().Apps.Select(a => a.AppId).ToArray();

        [Fact]
        public void CambiarDeLugarDosApps_LasDejaDondeLasPusoElJugador()
        {
            var presenter = new LifePresenter(WithPhone());
            string[] before = Ids(presenter);
            string first = before[0];
            string last = before[before.Length - 1];

            presenter.SwapApps(first, last);

            string[] after = Ids(presenter);
            Assert.Equal(last, after[0]);
            Assert.Equal(first, after[after.Length - 1]);
            Assert.Equal(before.OrderBy(x => x), after.OrderBy(x => x));
        }

        [Fact]
        public void UnaAppQueLlegaDespues_VaAlFinal()
        {
            LifeSession session = WithPhone();
            var presenter = new LifePresenter(session);
            string[] before = Ids(presenter);
            presenter.SwapApps(before[0], before[1]);

            Run(session.World, "jugador.instalar_app('app.mitubo')");

            Assert.Equal("app.mitubo", Ids(presenter).Last());
        }

        [Fact]
        public void ElOrden_SeGuardaYSeCarga()
        {
            LifeSession session = WithPhone();
            var presenter = new LifePresenter(session);
            string[] before = Ids(presenter);
            presenter.SwapApps(before[0], before[before.Length - 1]);
            string[] ordered = Ids(presenter);

            LifeSession loaded = LifeSession.Load(Content, session.SaveToText());

            Assert.Equal(ordered, Ids(new LifePresenter(loaded)));
        }

        [Fact]
        public void LasAppsQueYaTenias_NoSonNuevas_YLaQueLlegaDespuesSi_HastaQueLaAbres()
        {
            LifeSession session = WithPhone();
            var presenter = new LifePresenter(session);
            // Vitrina es la excepción: sale nueva hasta que la abres (su carta de la primera vez).
            Assert.Equal("app.vitrina", Assert.Single(presenter.Phone().Apps, a => a.IsNew).AppId);
            presenter.OpenedApp("app.vitrina");
            Assert.DoesNotContain(presenter.Phone().Apps, a => a.IsNew);

            Run(session.World, "jugador.instalar_app('app.sonar')");
            AppView sonar = Assert.Single(presenter.Phone().Apps, a => a.IsNew);
            Assert.Equal("app.sonar", sonar.AppId);

            presenter.OpenedApp("app.sonar");
            Assert.DoesNotContain(presenter.Phone().Apps, a => a.IsNew);
        }

        [Fact]
        public void UnaAppNueva_SigueNuevaAlGuardarYCargar()
        {
            LifeSession session = WithPhone();
            var presenter = new LifePresenter(session);
            presenter.Phone();
            presenter.OpenedApp("app.vitrina");
            Run(session.World, "jugador.instalar_app('app.sonar')");

            LifeSession loaded = LifeSession.Load(Content, session.SaveToText());

            Assert.Equal("app.sonar", Assert.Single(new LifePresenter(loaded).Phone().Apps, a => a.IsNew).AppId);
        }

        [Fact]
        public void SinCelular_OConUnaAppQueNoEsta_NoPasaNada()
        {
            LifeSession session = WithPhone();
            var presenter = new LifePresenter(session);
            string[] before = Ids(presenter);

            presenter.SwapApps(before[0], "app.no_existe");

            Assert.Equal(before, Ids(presenter));
            Assert.Empty(session.World.Player.Phone!.Order);
        }
    }
}
