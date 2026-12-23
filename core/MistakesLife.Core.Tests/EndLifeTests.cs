using System;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Time;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// "Terminar esta vida" desde Pausa (Isaias, 21-12-2026, como With Life): el jugador muere aquí,
    /// sin causa ni enfermedad; después sigue con un hijo, empieza otra vida o vuelve al pasado.
    /// </summary>
    public class EndLifeTests
    {
        /// <summary>Partida de prueba (sin tabla de mortalidad) con el jugador de 30 años.</summary>
        private static LifeSession AdultSession()
        {
            var content = new ContentDatabase();
            content.AddCountryJson("pack.prueba", "country.json", CountryTests.CountryJson);
            var session = new LifeSession(content.Build(), 3);
            session.Advance(30 * GameDate.WeeksPerYear);
            return session;
        }

        [Fact]
        public void TerminarVida_SinHijos_LaPartidaTermina_SinEnfermedadNiAccidente()
        {
            LifeSession session = AdultSession();
            Assert.True(session.CanEndLife);

            session.EndLife();

            Character player = session.World.Player;
            Assert.False(player.IsAlive);
            Assert.Equal(LifeSession.CauseEndedLife, player.DeathCauseId);
            Assert.Equal(session.World.Date, player.DeathDate);
            Assert.True(session.IsOver);
            Assert.Contains(session.World.Journal, e => e.CharacterId == player.Id && e.TextKey == "diario.muerte");
        }

        [Fact]
        public void TerminarVida_ConHijos_SeSigueConElHeredero()
        {
            LifeSession session = AdultSession();
            Character parent = session.World.Player;
            Character child = FamilyFactory.CreateChild(session.World, session.Content, parent);
            var presenter = new LifePresenter(session);

            presenter.EndLife();

            Assert.Equal(LifePhase.ChoosingHeir, presenter.Phase);
            Assert.Equal(new[] { child }, session.Heirs);
            session.ContinueWith(child.Id);
            Assert.Equal(child.Id, session.World.PlayerId);
            Assert.True(session.World.Player.IsAlive);
        }

        [Fact]
        public void TerminarVida_NoSimulaElResto_ElTiempoNoAvanza()
        {
            LifeSession session = AdultSession();
            GameDate before = session.World.Date;

            session.EndLife();

            Assert.Equal(before, session.World.Date);
            Assert.Equal(0, session.Advance(10));
        }

        [Fact]
        public void TerminarVida_ConPareja_LaParejaQuedaViuda_NoSeparada()
        {
            LifeSession session = AdultSession();
            Character player = session.World.Player;
            Character partner = player.PartnerId.HasValue
                ? session.World.GetCharacter(player.PartnerId.Value)
                : FamilyFactory.CreatePartner(session.World, session.Content, player);

            session.EndLife();

            Assert.Null(partner.PartnerId);
            Assert.Null(player.PartnerId);
        }

        [Fact]
        public void TerminarVida_DosVeces_NoSePuede()
        {
            LifeSession session = AdultSession();
            session.EndLife();

            Assert.False(session.CanEndLife);
            Assert.Throws<InvalidOperationException>(() => session.EndLife());
        }

        [Fact]
        public void DespuesDeTerminar_SePuedeVolverAlPasado_YLaVidaSigue()
        {
            LifeSession session = AdultSession();
            session.EndLife();
            WorldSnapshot youth = session.TimeMachine.Snapshots.First(s => s.StageId == LifeStages.Youth);

            Assert.True(session.CanGoBackNow);
            session.GoBack(youth.Id);

            Assert.True(session.World.Player.IsAlive);
            Assert.True(session.CanEndLife);
        }
    }
}
