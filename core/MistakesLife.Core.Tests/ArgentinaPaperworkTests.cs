using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Los papeles de la casa en Argentina (D7b-2b): la reserva en dólares, los certificados que pueden
    /// mostrar al vendedor inhibido, la escritura y la hipoteca el mismo día en la escribanía, los sellos
    /// (en la Ciudad, exenta la vivienda única hasta un precio) y la multa por dejar el alquiler antes.
    /// </summary>
    public class ArgentinaPaperworkTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una vida en Argentina a los 30 que eligió una propiedad de esa comuna con su inmobiliaria y la paga al contado.</summary>
        private static LifeSession WithCash(string communeId = "comuna.la_matanza")
        {
            var session = new LifeSession(Content, 7, "pais.argentina");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (30 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            while (session.Pending is PendingEvent pending)
            {
                session.Choose(pending.AvailableOptions[0]);
            }

            Character player = world.Player;
            var scope = new EventScope(world, Content, player, null, readOnly: false);
            Effect.Parse("jugador.dar_celular()").Apply(scope);
            Effect.Parse("jugador.instalar_app('app.mensajito')").Apply(scope);
            player.Chats ??= new ChatInbox(world.Journal.Count);
            player.Routine = new Life.Routine("libre");
            SaleListing listing = PurchaseRules.Listings(world, Content, player, communeId).OrderBy(l => l.UnitPrice).First();
            var agent = new Character(world.NextCharacterId(), "Martín", "Prueba", Sex.Male, player.BirthDate.AddWeeks(-10 * GameDate.WeeksPerYear),
                new Personality(50, 50, 50, 50, 50), new Stats(80, 80, 50)) { Residence = player.Residence };
            world.AddCharacter(agent);
            agent.SetFlag(HomeVisitRules.AgentFlag(player, listing.CommuneId));
            player.HomePurchase = new HomePurchase(listing.Id, listing.CommuneId, listing.TypeId, listing.UnitPrice, listing.BaseCommonFees, listing.Floor, agent.Id, world.Date)
            {
                Stage = HomePurchaseStage.Chosen,
            };
            player.Money = MortgageRules.CashPrice(world, Content, player) * 2;
            MortgageRules.PayCash(world, Content, player);
            return session;
        }

        private static void SignReservaNow(LifeSession session)
        {
            HomePaperwork papers = session.World.Player.HomePurchase!.Paperwork!;
            papers.PendingSince = session.World.Date;
            PaperworkRules.SignPromise(session.World, Content, session.World.Player);
        }

        [Fact]
        public void LosPlazosDelPaquete_ReemplazanLosDeFabrica_NoSeSumanALaLista()
        {
            LifeSession session = WithCash();
            PaperworkDefinition definition = PaperworkRules.Definition(Content, session.World.Player)!;

            Assert.Equal(new[] { 1, 2 }, definition.TitleWeeks);
            Assert.Equal(new[] { 0 }, definition.RegistryWeeks);
            Assert.Equal(new[] { 0 }, definition.KeysWeeks);
        }

        [Fact]
        public void LaReserva_EsUnMontoFijoEnDolares_NoUnaParteDelPrecio()
        {
            LifeSession session = WithCash();
            Character player = session.World.Player;
            decimal dollar = PurchaseRules.UnitValue(session.World, Content, player);

            Assert.Equal(2000m, PaperworkRules.DepositUnits(Content, player));
            Assert.Equal(System.Math.Round(2000m * dollar), PaperworkRules.DepositAmount(session.World, Content, player));

            decimal before = player.Money;
            SignReservaNow(session);
            Assert.Equal(before - PaperworkRules.DepositAmount(session.World, Content, player), player.Money);
        }

        [Fact]
        public void ConElVendedorInhibido_NoSePuedeSeguirIgualNiAlContado_YSiSeVaLeDevuelvenLaReserva()
        {
            LifeSession session = WithCash();
            Character player = session.World.Player;
            SignReservaNow(session);
            HomePaperwork papers = player.HomePurchase!.Paperwork!;
            papers.TitleProblem = PaperworkRules.InhibitionProblem;
            papers.Pending = PaperworkRules.TitlesStep;
            papers.PendingSince = session.World.Date;

            // Al contado, una ampliación se puede comprar igual; un vendedor inhibido no puede vender.
            Assert.False(PaperworkRules.WithLoan(player));
            Assert.False(PaperworkRules.CanGoOnAnyway(session.World, player));

            decimal before = player.Money;
            PaperworkRules.Desist(session.World, Content, player);
            Assert.Equal(before + papers.Deposit, player.Money);
            Assert.Contains(session.World.Journal, j => j.TextKey == PaperworkRules.DesistedJournal);
        }

        [Fact]
        public void LosSellos_EnLaCiudadSoloSobreLoQuePasaLaExencion_YEnLaProvinciaSobreTodo()
        {
            LifeSession city = WithCash("comuna.caballito");
            Character cityPlayer = city.World.Player;
            decimal dollar = PurchaseRules.UnitValue(city.World, Content, cityPlayer);
            double priceIndex = city.World.EconomyOf(cityPlayer.Residence!.CountryId)?.PriceIndex ?? 1;
            decimal exemptUnits = PayrollCalculator.ToToday(226100000m, priceIndex) / dollar;
            HomePurchase purchase = cityPlayer.HomePurchase!;
            purchase.AgreedUnitPrice = System.Math.Round(exemptUnits) + 10000;

            var costs = SigningRules.Costs(city.World, Content, cityPlayer).ToDictionary(c => c.Key, c => c.Value);
            Assert.True(costs.ContainsKey("escribano"));
            Assert.False(costs.ContainsKey("sellos_provincia"));
            // Tu mitad del 3,5 % sobre lo que pasa la exención, no sobre todo el precio.
            decimal expected = (purchase.AgreedUnitPrice - exemptUnits) * 0.0175m * dollar;
            Assert.InRange(costs["sellos"], expected - 2, expected + 2);

            // Bajo la exención, la vivienda no paga sellos en la Ciudad.
            purchase.AgreedUnitPrice = System.Math.Floor(exemptUnits) - 1000;
            Assert.DoesNotContain(SigningRules.Costs(city.World, Content, cityPlayer), c => c.Key == "sellos");

            LifeSession province = WithCash("comuna.la_matanza");
            var provinceCosts = SigningRules.Costs(province.World, Content, province.World.Player).ToDictionary(c => c.Key, c => c.Value);
            Assert.True(provinceCosts.ContainsKey("sellos_provincia"));
            Assert.False(provinceCosts.ContainsKey("sellos"));
        }

        [Fact]
        public void DejarElAlquilerAntes_NoPideAviso_CobraElDiezPorCientoDeLoQueFalta()
        {
            LifeSession session = WithCash();
            World world = session.World;
            Character player = world.Player;
            HousingRules.Leave(world.Date, player);
            HousingRules.Sign(world, Content, player, "vivienda.departamento");

            player.Lease!.MonthsLeft = 20;
            double priceIndex = world.EconomyOf(player.Residence!.CountryId)?.PriceIndex ?? 1;
            decimal rent = ExpenseSystem.RentShare(world, Content, player, priceIndex);

            Assert.False(HomeKeysRules.HasNoticeMonths(Content, player));
            Assert.Equal(System.Math.Round(0.1m * 20 * rent), HomeKeysRules.NoticeCost(world, Content, player));
        }

        [Fact]
        public void AlFirmarLaEscritura_LaPropiedadQuedaInscritaYLasLlavesSeEntreganEnSeguida()
        {
            LifeSession session = WithCash();
            World world = session.World;
            Character player = world.Player;
            HomePurchase purchase = player.HomePurchase!;
            HomePaperwork papers = purchase.Paperwork!;
            SignReservaNow(session);
            papers.TitlesDone = true;
            papers.Pending = null;
            papers.PendingSince = null;
            purchase.Stage = HomePurchaseStage.ReadyToSign;
            SigningRules.Schedule(world, Content, player);
            papers.PendingSince = world.Date;
            papers.SigningDate = world.Date;

            SigningRules.Sign(world, Content, player);
            Assert.Equal(world.Date.TotalWeeks, papers.RegistryDate!.Value.TotalWeeks);

            SigningRules.Advance(world, Content, player);
            Assert.True(papers.Registered);
            // La posesión se da el día de la escritura: las llaves no esperan semanas.
            Assert.Equal(HomeKeysRules.KeysStep, papers.Pending);
            Assert.Equal(world.Date.TotalWeeks, papers.PendingSince!.Value.TotalWeeks);
        }

        [Fact]
        public void ElInformeDeDominio_CuestaUnosDolares_YConUnFalsoDuenoSeDenunciaSinPerderLaReserva()
        {
            LifeSession session = WithCash();
            World world = session.World;
            Character player = world.Player;
            HomePaperwork papers = player.HomePurchase!.Paperwork!;
            papers.PendingSince = world.Date;
            papers.FakeSeller = true;
            decimal dollar = PurchaseRules.UnitValue(world, Content, player);

            Assert.True(PaperworkRules.CanCheckDeed(world, Content, player));
            Assert.Equal(System.Math.Round(15m * dollar), PaperworkRules.DeedCost(world, Content, player));
            decimal before = player.Money;
            PaperworkRules.CheckDeed(world, Content, player);
            Assert.Equal(before - PaperworkRules.DeedCost(world, Content, player), player.Money);

            papers.PendingSince = world.Date;
            Assert.Equal(PaperworkRules.DeedMismatch, PaperworkRules.DeedResult(world, player));
            decimal afterDeed = player.Money;
            PaperworkRules.ReportFakeSeller(world, Content, player);
            Assert.Null(player.HomePurchase);
            Assert.Equal(afterDeed, player.Money);
        }

        [Fact]
        public void EnArgentina_LaPropiedadPuedeEsconderHumedadORuido_PeroNoDeudaDeExpensas()
        {
            LifeSession session = WithCash();
            PaperworkDefinition definition = PaperworkRules.Definition(Content, session.World.Player)!;

            Assert.Equal(new[] { HomeVisitRules.Damp, HomeVisitRules.Noise }, definition.Secrets.Keys.OrderBy(k => k));
            Assert.Equal(0.05, definition.FakeSeller);
        }

        [Fact]
        public void LasLineasNuevas_LleganPorCorreoOMensajito()
        {
            foreach (string key in new[] { PaperworkRules.TitlesJournal(PaperworkRules.InhibitionProblem) })
            {
                Assert.True(Content.MailsForJournal(key).Count > 0 || Content.ChatsForJournal(key).Count > 0, key + " no llega a ningún correo ni mensaje");
            }
        }

        [Fact]
        [Trait(TestKinds.Name, TestKinds.ManyLives)]
        public void VidasEnArgentina_SiguenLosPapeles_YVenLaReservaLaTasacionLaInhibicionLaEscrituraYLasLlaves()
        {
            HashSet<string> seen = CareerAreaLives.ArgentinaHomePaperworkEvents(Content, lives: 30);

            Assert.Contains("evento.argentina.casa.reserva", seen);
            Assert.Contains("evento.argentina.casa.tasacion_baja", seen);
            Assert.Contains("evento.argentina.casa.titulos", seen);
            Assert.Contains("evento.argentina.casa.firma", seen);
            Assert.Contains("evento.argentina.casa.llaves", seen);

            // Los retos de Argentina (D7b-2b-2): el vecino y el informe de dominio con el falso dueño.
            Assert.Contains("evento.argentina.casa.vecino.nada", seen);
            Assert.Contains("evento.argentina.casa.vecino.humedad", seen);
            Assert.Contains("evento.argentina.casa.vecino.ruido", seen);
            Assert.Contains("evento.argentina.casa.reserva.dominio_ok", seen);
            Assert.Contains("evento.argentina.casa.dominio_no_calza", seen);
        }
    }
}
