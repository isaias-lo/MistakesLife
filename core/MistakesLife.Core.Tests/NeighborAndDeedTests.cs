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
    /// Preguntarle a un vecino antes de la promesa (D7b-2a-4, idea 10) y pedir el certificado de dominio
    /// antes de firmarla (idea 9): lo que la casa esconde aparece al vivir ahí, y un falso dueño se descubre
    /// con el certificado o en el estudio de títulos.
    /// </summary>
    public class NeighborAndDeedTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una vida en Chile a los 30 que ya vio una casa de Maipú (sin decidir) con su corredor.</summary>
        private static LifeSession Visited(string? secret, bool withFees = false)
        {
            var session = new LifeSession(Content, 7, "pais.chile");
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
            player.Money = 30000000m;
            player.Routine = new Life.Routine("libre");
            SaleListing listing = PurchaseRules.Listings(world, Content, player, "comuna.maipu").First(l => !withFees || l.BaseCommonFees > 0);
            var agent = new Character(world.NextCharacterId(), "Rodrigo", "Prueba", Sex.Male, player.BirthDate.AddWeeks(-10 * GameDate.WeeksPerYear),
                new Personality(50, 50, 50, 50, 50), new Stats(80, 80, 50)) { Residence = player.Residence };
            world.AddCharacter(agent);
            agent.SetFlag(HomeVisitRules.AgentFlag(player, listing.CommuneId));
            player.HomePurchase = new HomePurchase(listing.Id, listing.CommuneId, listing.TypeId, listing.UnitPrice, listing.BaseCommonFees, listing.Floor, agent.Id, world.Date)
            {
                Stage = HomePurchaseStage.Visited,
                Secret = secret,
            };
            return session;
        }

        private static bool Is(LifeSession session, string condition) =>
            Scripting.Expression.Parse(condition).IsTrue(new EventScope(session.World, Content, session.World.Player, null, readOnly: true));

        /// <summary>Lleva la compra del vecino hasta el día de las llaves, con la casa ya inscrita.</summary>
        private static void ToKeys(LifeSession session, HomePurchase purchase)
        {
            World world = session.World;
            Character player = world.Player;
            player.HomePurchase = purchase;
            purchase.Stage = HomePurchaseStage.Registered;
            purchase.AgreedUnitPrice = purchase.UnitPrice;
            purchase.PaidWith = MortgageRules.Cash;
            purchase.Paperwork = new HomePaperwork(world.Date)
            {
                PromiseSigned = true, TitlesDone = true, Signed = true, Registered = true, KeysDate = world.Date,
                Pending = HomeKeysRules.KeysStep, PendingSince = world.Date,
            };
        }

        [Fact]
        public void LoQueEscondeLaCasa_SaleSiempreIgualDelAviso_YSinGastosComunesNoHayDeuda()
        {
            LifeSession session = Visited(null);
            World world = session.World;
            Character player = world.Player;
            List<SaleListing> listings = PurchaseRules.Listings(world, Content, player, "comuna.maipu").ToList();

            foreach (SaleListing listing in listings)
            {
                string? secret = HomeVisitRules.SecretOf(world, Content, player, listing);
                Assert.Equal(secret, HomeVisitRules.SecretOf(world, Content, player, listing));
                if (listing.BaseCommonFees <= 0)
                {
                    Assert.NotEqual(HomeVisitRules.CommonFeesDebt, secret);
                }
            }
        }

        [Fact]
        public void PreguntarleAlVecino_GastaUnaTarde_YLaSemanaSiguienteVuelvesAlBarrioConUnVecinoDeEsaComuna()
        {
            LifeSession session = Visited(HomeVisitRules.Damp);
            World world = session.World;
            Character player = world.Player;
            int afternoons = Life.FreeTimeRules.Left(world, Content, player);
            Assert.True(Is(session, "jugador.puede_preguntar_vecino"));

            HomeVisitRules.AskNeighbor(world, Content, player);

            Assert.Equal(afternoons - 1, Life.FreeTimeRules.Left(world, Content, player));
            Character neighbor = Assert.IsType<Character>(HomeVisitRules.HouseNeighbor(world, player));
            Assert.Equal("comuna.maipu", neighbor.Residence!.CommuneId);
            Assert.True(Is(session, "jugador.visita_vecino && jugador.vecino_conto == 'humedad'"));
            Assert.False(Is(session, "jugador.puede_preguntar_vecino"));

            PendingEvent? moment = null;
            for (int week = 0; week < 3 && moment == null; week++)
            {
                session.Advance(1);
                while (session.Pending is PendingEvent pending)
                {
                    if (pending.EventId == "evento.chile.casa.vecino.humedad")
                    {
                        moment = pending;
                        break;
                    }

                    session.Choose(pending.AvailableOptions[0]);
                }
            }

            Assert.NotNull(moment);
            Assert.Equal(neighbor.Id, moment!.PersonId);
        }

        [Fact]
        public void SiNoAlcanzaAVolverAlBarrio_LaCasaSigueVista()
        {
            LifeSession session = Visited(null);
            World world = session.World;
            HomeVisitRules.AskNeighbor(world, Content, world.Player);

            world.Player.HomePurchase!.VisitDate = world.Date.AddWeeks(-(HomeVisitRules.MissedWeeks + 1));
            session.Advance(1);

            HomePurchase purchase = Assert.IsType<HomePurchase>(world.Player.HomePurchase);
            Assert.Equal(HomePurchaseStage.Visited, purchase.Stage);
            Assert.False(purchase.NeighborVisit);
            Assert.True(purchase.NeighborAsked);
        }

        [Fact]
        public void LaDeudaDeGastosComunes_SeCobraEnLasLlaves_SoloSiNoLePreguntasteAlVecino()
        {
            foreach (bool asked in new[] { false, true })
            {
                LifeSession session = Visited(HomeVisitRules.CommonFeesDebt, withFees: true);
                World world = session.World;
                Character player = world.Player;
                HomePurchase purchase = player.HomePurchase!;
                purchase.NeighborAsked = asked;
                ToKeys(session, purchase);
                decimal before = player.Money;

                HomeKeysRules.TakeKeys(world, Content, player, moveNow: false);

                bool charged = world.Journal.Any(j => j.TextKey == HomeKeysRules.CommonFeesDebtJournal);
                Assert.Equal(!asked, charged);
                Assert.Equal(!asked, player.Money < before);
            }
        }

        [Fact]
        public void AlMudarse_LaHumedadSePagaYElRuidoQuitaAlegria()
        {
            LifeSession damp = Visited(HomeVisitRules.Damp);
            Character player = damp.World.Player;
            ToKeys(damp, player.HomePurchase!);
            HousingRules.Leave(damp.World.Date, player);
            decimal before = player.Money;
            HomeKeysRules.TakeKeys(damp.World, Content, player, moveNow: true);
            decimal repair = 10 * PurchaseRules.UnitValue(damp.World, Content, player);
            Assert.Contains(damp.World.Journal, j => j.TextKey == HomeKeysRules.DampJournal);
            Assert.True(before - player.Money >= repair - 1);

            LifeSession noise = Visited(HomeVisitRules.Noise);
            Character other = noise.World.Player;
            ToKeys(noise, other.HomePurchase!);
            HousingRules.Leave(noise.World.Date, other);
            other.Stats.Happiness = 70;
            HomeKeysRules.TakeKeys(noise.World, Content, other, moveNow: true);
            Assert.Contains(noise.World.Journal, j => j.TextKey == HomeKeysRules.NoiseJournal);
            Assert.True(other.Stats.Happiness < 70);
        }

        [Fact]
        public void ElVecinoAlQueLePreguntaste_EsTuVecinoAlMudarte()
        {
            LifeSession session = Visited(null);
            World world = session.World;
            Character player = world.Player;
            HomeVisitRules.AskNeighbor(world, Content, player);
            Character neighbor = HomeVisitRules.HouseNeighbor(world, player)!;
            HomePurchase purchase = player.HomePurchase!;
            ToKeys(session, purchase);
            HousingRules.Leave(world.Date, player);

            HomeKeysRules.TakeKeys(world, Content, player, moveNow: true);

            IReadOnlyList<Character> neighbors = NeighborRules.Neighbors(world, player);
            Assert.Contains(neighbor, neighbors);
            Assert.Equal(NeighborRules.Count, neighbors.Count);
            Assert.Null(HomeVisitRules.HouseNeighbor(world, player));
        }

        [Fact]
        public void ElCertificadoDeDominio_SePagaYLlegaLaSemanaSiguiente_ConLaPromesaDeNuevo()
        {
            LifeSession session = PaperworkTests.WithLoan();
            World world = session.World;
            Character player = world.Player;
            HomePaperwork papers = player.HomePurchase!.Paperwork!;
            papers.FakeSeller = false;
            papers.PendingSince = world.Date;
            decimal before = player.Money;
            Assert.True(Is(session, "jugador.puede_revisar_dominio && jugador.dominio_casa == ''"));

            PaperworkRules.CheckDeed(world, Content, player);

            Assert.Equal(before - PaperworkRules.DeedCost(world, Content, player), player.Money);
            Assert.Equal(PaperworkRules.DeedAsked, PaperworkRules.DeedResult(world, player));
            Assert.Null(PaperworkRules.Due(world, player));
            papers.PendingSince = world.Date;
            Assert.Equal(PaperworkRules.Promise, PaperworkRules.Due(world, player));
            Assert.True(Is(session, "jugador.dominio_casa == 'ok' && !jugador.puede_revisar_dominio"));
        }

        [Fact]
        public void SiElCertificadoNoCalza_DenunciasSinPerderNada()
        {
            LifeSession session = PaperworkTests.WithLoan();
            World world = session.World;
            Character player = world.Player;
            HomePaperwork papers = player.HomePurchase!.Paperwork!;
            papers.FakeSeller = true;
            papers.PendingSince = world.Date;
            PaperworkRules.CheckDeed(world, Content, player);
            papers.PendingSince = world.Date;
            Assert.True(Is(session, "jugador.tramite_casa == 'promesa' && jugador.dominio_casa == 'no_calza'"));
            decimal before = player.Money;

            PaperworkRules.ReportFakeSeller(world, Content, player);

            Assert.Null(player.HomePurchase);
            Assert.Equal(before, player.Money);
            Assert.Contains(world.Journal, j => j.TextKey == PaperworkRules.ReportedJournal);
            Assert.DoesNotContain(world.Journal, j => j.TextKey == PaperworkRules.DesistedJournal);
        }

        [Fact]
        public void SinRevisarElDominio_ElFalsoDuenoAparaceEnLosTitulos_YLaGarantiaSePierde()
        {
            LifeSession session = PaperworkTests.WithLoan();
            World world = session.World;
            Character player = world.Player;
            HomePaperwork papers = player.HomePurchase!.Paperwork!;
            papers.FakeSeller = true;
            PaperworkTests.SignNow(session);
            decimal afterDeposit = player.Money;
            papers.AppraisalUnit = player.HomePurchase!.AgreedUnitPrice;
            papers.TitlesDate = world.Date;

            PaperworkRules.Advance(world, Content, player);

            Assert.Null(player.HomePurchase);
            Assert.Equal(afterDeposit, player.Money);
            Assert.Contains(world.Journal, j => j.TextKey == PaperworkRules.ScammedJournal);
        }

        [Fact]
        public void ElVecinoYElCertificado_SeGuardan()
        {
            LifeSession session = PaperworkTests.WithLoan();
            HomePurchase purchase = session.World.Player.HomePurchase!;
            purchase.Secret = HomeVisitRules.Noise;
            purchase.NeighborAsked = true;
            purchase.NeighborVisit = true;
            purchase.Paperwork!.DeedChecked = true;
            purchase.Paperwork.FakeSeller = true;

            HomePurchase again = LifeSession.Load(Content, session.SaveToText()).World.Player.HomePurchase!;

            Assert.Equal(HomeVisitRules.Noise, again.Secret);
            Assert.True(again.NeighborAsked);
            Assert.True(again.NeighborVisit);
            Assert.True(again.Paperwork!.DeedChecked);
            Assert.True(again.Paperwork.FakeSeller);
        }
    }
}
