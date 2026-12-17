using System.Linq;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// D15-7, ideas 17 y 32 aprobadas por Isaias el 06-12-2026 (de Reigns): las decisiones chicas
    /// llegan como cartas que no detienen el tiempo; se juntan y se responden al cerrar el mes, y al
    /// pie dicen qué cosas de tu vida mueven, sin decir si suben o bajan.
    /// </summary>
    public class DecisionCardTests
    {
        /// <summary>Juega desde los 20 años hasta que llegan cartas (respondiendo lo demás con la 1.ª opción).</summary>
        private static LifePresenter UntilCards(ulong seed)
        {
            var session = new LifeSession(RepoPacks.Content, seed, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new Simulation.WeekCycle().AdvanceWeeks(world, (20 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            var presenter = new LifePresenter(session);
            for (int i = 0; i < 600 && !presenter.CardsDue && world.Player.IsAlive; i++)
            {
                if (session.Pending != null)
                {
                    presenter.Choose(0);
                }
                else
                {
                    presenter.AdvanceMonth();
                }
            }

            Assert.True(presenter.CardsDue);
            return presenter;
        }

        [Fact]
        public void LaCarta_NoDetieneElTiempo_YEsperaAlCierreDelMes()
        {
            LifePresenter presenter = UntilCards(3);

            Assert.Null(presenter.Session.Pending);
            Assert.Equal(LifePhase.Living, presenter.Phase);
            Assert.True(presenter.Session.World.Date.IsFirstWeekOfMonth);
            Assert.All(presenter.Session.Cards, c => Assert.True(presenter.Session.Content.GetEvent(c.EventId).Card));
        }

        [Fact]
        public void AlResponderLaCarta_PasaLoQueElegiste_YQuedaEnTuHistoria()
        {
            LifePresenter presenter = UntilCards(3);
            World world = presenter.Session.World;
            PendingEvent card = presenter.Session.Cards[0];
            int before = presenter.Session.Cards.Count;

            presenter.ChooseCard(0, 1);

            Assert.Equal(before - 1, presenter.Session.Cards.Count);
            EventRecord last = world.EventHistory.Last();
            Assert.Equal(card.EventId, last.EventId);
            Assert.Equal(card.AvailableOptions[1], last.ChosenOption);
        }

        [Fact]
        public void SiSigueSinResponder_SeDecidePorCostumbre()
        {
            LifePresenter presenter = UntilCards(3);
            string eventId = presenter.Session.Cards[0].EventId;

            presenter.AdvanceMonth();

            Assert.DoesNotContain(presenter.Session.Cards, c => c.EventId == eventId && c.Date < presenter.Session.World.Date.AddWeeks(-6));
            Assert.Contains(presenter.Session.World.EventHistory, r => r.EventId == eventId);
        }

        [Fact]
        public void LaCarta_DiceCuandoLlego_YLoQueToca()
        {
            LifePresenter presenter = UntilCards(3);

            DecisionCardView view = presenter.DecisionCards()[0];

            Assert.Equal(2, view.Moment.Options.Count);
            Assert.NotEmpty(view.Touches);
            Assert.Equal(view.TouchIds.Count, view.Touches.Count);
            Assert.Contains(" · ", view.When);
            Assert.Equal("2 de 4 decisiones del mes", presenter.DecisionCardCount(2, 4));
            Assert.Equal("La decisión del mes", presenter.DecisionCardCount(1, 1));
        }

        [Fact]
        public void LaCartaDelMes_SeVeComoLaCartaAlCentro_ConFranjaDadoYCuenta()
        {
            // Regla de Isaias del 11-12-2026: toda decisión como la carta al centro, también las chicas del mes.
            LifePresenter presenter = UntilCards(3);
            int total = presenter.Session.Cards.Count;

            MomentCardView card = presenter.MonthCard(0, total)!;

            Assert.Equal(2, card.Choices.Count);
            Assert.Single(card.Choices, c => c.Recommended);
            Assert.Equal(presenter.DecisionCardCount(1, total), card.Batch);
            Assert.False(card.AllowsRule);
            int dice = presenter.RollMonthCardDice();
            Assert.InRange(dice, 0, 1);

            presenter.ChooseCard(0, dice);

            Assert.Equal(total - 1, presenter.Session.Cards.Count);
            if (total > 1)
            {
                Assert.Equal(presenter.DecisionCardCount(2, total), presenter.MonthCard(1, total)!.Batch);
            }
            else
            {
                Assert.Null(presenter.MonthCard(1, total));
            }
        }

        [Fact]
        public void LasCartas_SeGuardanYVuelven()
        {
            LifePresenter presenter = UntilCards(3);
            var cards = presenter.Session.Cards.Select(c => (c.EventId, c.Date, c.PersonId)).ToList();

            LifeSession loaded = LifeSession.Load(RepoPacks.Content, presenter.Session.SaveToText());

            Assert.Equal(cards, loaded.Cards.Select(c => (c.EventId, c.Date, c.PersonId)).ToList());
        }

        [Theory]
        [InlineData("jugador.dinero += 96000", "dinero")]
        [InlineData("jugador.felicidad -= 5", "animo")]
        [InlineData("persona.carino += 4", "gente")]
        [InlineData("jugador.padre.carino += 6", "gente")]
        [InlineData("jugador.conocer('amistad')", "gente")]
        [InlineData("jugador.desempeno += 2", "pega")]
        [InlineData("diario('diario.algo')", null)]
        public void CadaEfecto_DiceQueToca_SinDecirSiSubeOBaja(string effect, string? touch)
        {
            Assert.Equal(touch, CardTouches.TouchOf(effect));
        }

        [Fact]
        public void TodasLasCartasDeLosPaquetes_SonChicas_YTocanAlgo()
        {
            var cards = RepoPacks.Content.Events.Where(e => e.Card).ToList();

            Assert.True(cards.Count >= 30);
            Assert.All(cards, e =>
            {
                Assert.False(e.KeyDay);
                Assert.Null(e.SeedType);
                Assert.Equal(2, e.Options.Count);
                Assert.NotEmpty(CardTouches.Of(e));
            });
        }

        [Fact]
        public void UnaCartaEnUnDiaClave_EsUnError()
        {
            var content = new ContentDatabase();
            content.AddEventsJson("pack.prueba", "events/e.json", @"[ { ""id"": ""evento.x"", ""carta"": true, ""dia_clave"": true,
                ""opciones"": [ { ""texto"": ""opcion.a"", ""efectos"": [""jugador.felicidad += 1""] }, { ""texto"": ""opcion.b"" } ] } ]");

            var ex = Assert.Throws<ContentLoadException>(() => content.Build());

            Assert.Contains(ex.Errors, e => e.Message.Contains("carta va solo"));
        }
    }
}
