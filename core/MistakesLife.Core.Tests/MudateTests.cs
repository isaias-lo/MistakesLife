using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Comprar casa en Argentina, parte 1d-2 (D7b): Mudate, con los avisos en dólares por barrio,
    /// el dólar del juego que sube con la inflación y la visita con la inmobiliaria.
    /// </summary>
    public class MudateTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una vida en Argentina a los 30 años, con celular, tardes libres y plata.</summary>
        private static LifeSession Adult(ulong seed = 7)
        {
            var session = new LifeSession(Content, seed, "pais.argentina");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (30 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            while (session.Pending is PendingEvent pending)
            {
                session.Choose(pending.AvailableOptions[0]);
            }

            Character player = world.Player;
            Effect.Parse("jugador.dar_celular()").Apply(new EventScope(world, Content, player, null, readOnly: false));
            Effect.Parse("jugador.instalar_app('app.mensajito')").Apply(new EventScope(world, Content, player, null, readOnly: false));
            session.DownloadApp("app.mi_techo");
            player.Chats ??= new ChatInbox(world.Journal.Count);
            player.Money = 300000000m;
            player.Routine = new Routine("libre");
            return session;
        }

        [Fact]
        public void Mudate_EsLaAppDeCasasDeArgentina_ConSuMarcaYSuNombre()
        {
            LifeSession session = Adult();
            HomeMarketView market = new LifePresenter(session).HomeMarket("comuna.caballito")!;

            Assert.Equal("mudate", market.Brand);
            Assert.Equal("Mudate", market.Name);
            Assert.NotEmpty(market.Listings);
            Assert.StartsWith("US$", market.Listings[0].PriceLabel);
        }

        [Fact]
        public void LosAvisos_VanEnDolares_PorMetroDeCadaBarrio_YFlorencioVarelaNoTieneVentas()
        {
            LifeSession session = Adult();
            World world = session.World;
            Character player = world.Player;

            SaleListing caballito = PurchaseRules.Listings(world, Content, player, "comuna.caballito").First(l => l.TypeId == "vivienda.dos_ambientes");
            Assert.InRange(caballito.UnitPrice, 122000m * 0.92m, 122000m * 1.08m);
            Assert.Empty(PurchaseRules.Listings(world, Content, player, "comuna.florencio_varela"));
            Assert.DoesNotContain(PurchaseRules.Communes(Content, player), c => c.Id == "comuna.florencio_varela");
        }

        [Fact]
        public void ElDolarDelJuego_SubeConLaInflacion()
        {
            LifeSession session = Adult();
            World world = session.World;
            decimal before = PurchaseRules.UnitValue(world, Content, world.Player);

            double index = world.EconomyOf("pais.argentina")!.PriceIndex;
            for (int week = 0; week < 2 * GameDate.WeeksPerYear && world.Player.IsAlive; week++)
            {
                session.Advance(1);
                while (session.Pending is PendingEvent pending)
                {
                    session.Choose(pending.AvailableOptions[0]);
                }
            }

            Assert.True(world.EconomyOf("pais.argentina")!.PriceIndex > index);
            Assert.True(PurchaseRules.UnitValue(world, Content, world.Player) > before);
        }

        [Fact]
        public void LaVisita_EsConLaInmobiliaria_YPasaEnLaPropiedad()
        {
            LifeSession session = Adult();
            World world = session.World;
            SaleListing listing = PurchaseRules.Listings(world, Content, world.Player, "comuna.caballito")[0];

            session.ScheduleHomeVisit(listing.Id);
            PendingEvent? visit = null;
            for (int i = 0; i < 3 && visit == null; i++)
            {
                session.Advance(1);
                while (session.Pending is PendingEvent pending)
                {
                    if (pending.EventId.StartsWith("evento.argentina.casa.visita", System.StringComparison.Ordinal))
                    {
                        visit = pending;
                        break;
                    }

                    session.Choose(pending.AvailableOptions[0]);
                }
            }

            Assert.NotNull(visit);
            Assert.Contains("inmobiliaria", session.Text(visit!.EventId));
        }

        [Fact]
        public void ConPlataDeSobra_LaPuedePagarAlContado_EnDolares()
        {
            LifeSession session = Adult();
            World world = session.World;
            SaleListing listing = PurchaseRules.Listings(world, Content, world.Player, "comuna.la_matanza")[0];
            world.Player.HomePurchase = new HomePurchase(listing.Id, listing.CommuneId, listing.TypeId, listing.UnitPrice, listing.BaseCommonFees, listing.Floor, world.Player.Id, world.Date)
            {
                Stage = HomePurchaseStage.Chosen,
            };

            HomePayView pay = new LifePresenter(session).HomePay(0.25, 20)!;

            Assert.Equal(3, pay.Banks.Count);
            Assert.True(pay.CanPayCash);
        }

        [Fact]
        public void VidasEnArgentina_VanAVerUnaPropiedad_ConYSinPareja()
        {
            var seen = CareerAreaLives.ArgentinaHomeVisitEvents(Content, lives: 8);

            Assert.Contains("evento.argentina.casa.visita", seen);
            Assert.Contains("evento.argentina.casa.visita.con_pareja", seen);
        }
    }
}
