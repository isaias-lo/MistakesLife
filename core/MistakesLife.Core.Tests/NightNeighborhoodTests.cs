using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Tu barrio de noche (D8-E2d-4, idea 46 aprobada por Isaias el 14-12-2026): si desde que vives aquí
    /// te robaron o asaltaron dos veces volviendo de noche, Dónde vives lo muestra con dónde, cuándo y
    /// lo que puedes hacer.
    /// </summary>
    public class NightNeighborhoodTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private static LifeSession Adult()
        {
            var session = new LifeSession(Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            Advance(session, 25 * GameDate.WeeksPerYear);
            return session;
        }

        private static void Advance(LifeSession session, int weeks)
        {
            new WeekCycle().AdvanceWeeks(session.World, weeks);
            while (session.Pending is PendingEvent pending)
            {
                session.Choose(pending.AvailableOptions[0]);
            }
        }

        private static void Write(LifeSession session, string key) => session.World.WriteJournal(session.World.PlayerId, key);

        [Fact]
        public void UnaSolaVez_NoAparece()
        {
            LifeSession session = Adult();
            Write(session, "diario.chile.noche.hurto");

            Assert.Null(new LifePresenter(session).NightNeighborhood());
        }

        [Fact]
        public void DosVeces_AparecenConDondeCuandoYQueHacer()
        {
            LifeSession session = Adult();
            Character player = session.World.Player;
            player.NightRide = "vuelta.micro_nocturna";
            Write(session, "diario.chile.noche.hurto");
            Advance(session, GameDate.WeeksPerYear);
            Write(session, "diario.chile.noche.asalto");
            var presenter = new LifePresenter(session);

            NightNeighborhoodView night = presenter.NightNeighborhood()!;

            Assert.NotNull(night);
            Assert.Equal(presenter.Text(player.Residence!.CommuneId), night.Heading);
            Assert.Equal("vuelta.cabify", night.RideId);
            Assert.Contains("2", night.Summary);
            Assert.Equal(2, night.Incidents.Count);
            Assert.StartsWith(presenter.Text("ui.noche.barrio.tipo.hurto"), night.Incidents[0]);
            Assert.StartsWith(presenter.Text("ui.noche.barrio.tipo.asalto"), night.Incidents[1]);
            Assert.Equal(2, night.Tips.Count);
            Assert.Contains(presenter.Text("vuelta.cabify"), night.Tips[0]);
            Assert.Contains("$", night.Tips[0]);
            Assert.NotNull(night.Photo);
        }

        [Fact]
        public void SiYaVuelveEnLoMasSeguro_SoloSugiereMirarOtroBarrio()
        {
            LifeSession session = Adult();
            session.World.Player.NightRide = "vuelta.cabify";
            Write(session, "diario.chile.noche.hurto");
            Write(session, "diario.chile.noche.hurto_billetera");

            NightNeighborhoodView night = new LifePresenter(session).NightNeighborhood()!;

            Assert.Single(night.Tips);
        }

        [Fact]
        public void ElegirVolverEnLoMasSeguro_QuedaDeCostumbre_YElConsejoSeVa()
        {
            LifeSession session = Adult();
            Character player = session.World.Player;
            player.NightRide = "vuelta.caminar";
            Write(session, "diario.chile.noche.asalto");
            Write(session, "diario.chile.noche.asalto");
            var presenter = new LifePresenter(session);
            NightNeighborhoodView before = presenter.NightNeighborhood()!;

            Assert.True(presenter.ChooseNightRide(before.RideId));

            Assert.Equal("vuelta.cabify", player.NightRide);
            NightNeighborhoodView after = presenter.NightNeighborhood()!;
            Assert.Empty(after.RideId);
            Assert.Single(after.Tips);
            Assert.False(presenter.ChooseNightRide("vuelta.auto"));
        }

        [Fact]
        public void LoDeAntesDeMudarte_NoCuenta()
        {
            LifeSession session = Adult();
            Write(session, "diario.chile.noche.asalto");
            Write(session, "diario.chile.noche.asalto");
            Advance(session, 4);
            Write(session, ListingRules.MovedJournal);
            Advance(session, 4);
            Write(session, "diario.chile.noche.hurto");

            Assert.Null(new LifePresenter(session).NightNeighborhood());
        }

        [Fact]
        public void CaerseDeNoche_NoCuentaComoBarrio()
        {
            LifeSession session = Adult();
            Write(session, "diario.chile.noche.caida");
            Write(session, "diario.chile.noche.caida");

            Assert.Null(new LifePresenter(session).NightNeighborhood());
        }
    }
}
