using System.Collections.Generic;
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
    /// <summary>Comprar casa, parte 1b (D7b): ir a ver la casa con el corredor y ofrecer menos.</summary>
    public class HomeVisitTests
    {
        private const string Visit = "evento.chile.casa.visita";

        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una vida en Chile a los 30 años, con celular, tardes libres y plata en la cuenta.</summary>
        private static LifeSession Adult(ulong seed = 7)
        {
            var session = new LifeSession(Content, seed, "pais.chile");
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
            player.Money = 30000000m;
            player.Routine = new Routine("libre");
            return session;
        }

        private static SaleListing FirstListing(LifeSession session) =>
            PurchaseRules.Listings(session.World, Content, session.World.Player, "comuna.maipu")[0];

        /// <summary>Avanza semana a semana eligiendo la primera opción hasta que llega la visita.</summary>
        private static PendingEvent? AdvanceUntilVisit(LifeSession session, int weeks)
        {
            for (int i = 0; i < weeks; i++)
            {
                session.Advance(1);
                while (session.Pending is PendingEvent pending)
                {
                    if (pending.EventId.StartsWith(Visit, System.StringComparison.Ordinal))
                    {
                        return pending;
                    }

                    session.Choose(pending.AvailableOptions[0]);
                }
            }

            return null;
        }

        private static void Choose(LifeSession session, string optionText) =>
            session.Choose(session.Pending!.AvailableOptions.First(i => Content.GetEvent(session.Pending.EventId).Options[i].TextKey.EndsWith(optionText, System.StringComparison.Ordinal)));

        [Fact]
        public void PedirVisita_GastaUnaTarde_ConoceAlCorredor_YQuedaParaLaSemanaSiguiente()
        {
            LifeSession session = Adult();
            World world = session.World;
            Character player = world.Player;
            SaleListing listing = FirstListing(session);
            int left = FreeTimeRules.Left(world, Content, player);

            session.ScheduleHomeVisit(listing.Id);

            HomePurchase purchase = player.HomePurchase!;
            Assert.Equal(left - 1, FreeTimeRules.Left(world, Content, player));
            Assert.Equal(listing.Id, purchase.ListingId);
            Assert.Equal(listing.UnitPrice, purchase.UnitPrice);
            Assert.Equal(HomePurchaseStage.VisitScheduled, purchase.Stage);
            Assert.Equal(world.Date.AddWeeks(1), purchase.VisitDate);
            Character agent = world.GetCharacter(purchase.AgentId);
            Assert.True(agent.IsAlive);
            Assert.True(HomeVisitRules.IsAgent(agent));
            Assert.Contains(world.Journal, j => j.CharacterId == player.Id && j.TextKey == HomeVisitRules.ScheduledJournal);
        }

        [Fact]
        public void ConUnaVisitaPedida_NoSePuedePedirOtra()
        {
            LifeSession session = Adult();
            session.ScheduleHomeVisit(FirstListing(session).Id);

            Assert.False(HomeVisitRules.CanSchedule(session.World, Content, session.World.Player));
            Assert.Throws<System.InvalidOperationException>(() => session.ScheduleHomeVisit(FirstListing(session).Id));
        }

        [Fact]
        public void LaMismaComuna_TeMuestraElMismoCorredor()
        {
            LifeSession session = Adult();
            Character player = session.World.Player;
            session.ScheduleHomeVisit(FirstListing(session).Id);
            int agent = player.HomePurchase!.AgentId;
            session.KeepLookingForHome();

            session.ScheduleHomeVisit(PurchaseRules.Listings(session.World, Content, player, "comuna.maipu")[1].Id);

            Assert.Equal(agent, player.HomePurchase!.AgentId);
        }

        [Fact]
        public void ElCorredor_TeEscribePorMensajito_ParaConfirmarLaVisita()
        {
            Assert.NotEmpty(Content.ChatsForJournal(HomeVisitRules.ScheduledJournal));
            Assert.NotEmpty(Content.ChatsForJournal(HomeVisitRules.OfferAcceptedJournal));
            Assert.NotEmpty(Content.ChatsForJournal(HomeVisitRules.OfferRejectedJournal));

            LifeSession session = Adult();
            Character player = session.World.Player;
            session.ScheduleHomeVisit(FirstListing(session).Id);
            int agent = player.HomePurchase!.AgentId;

            Assert.Equal(agent, Assert.Single(ChatSystem.PeopleAs(session.World, player, "corredor", minAge: 0)).Id);
            session.Advance(1);

            Chat? chat = player.Chats!.With(agent);
            Assert.NotNull(chat);
            Assert.Contains(chat!.Messages, m => m.TextKey == "chat.corredor.visita_agendada");
        }

        [Fact]
        public void DiaDeLaVisita_LlegaElMomentoDentroDeLaCasa_ConElCorredor()
        {
            LifeSession session = Adult();
            Character player = session.World.Player;
            SaleListing listing = FirstListing(session);
            session.ScheduleHomeVisit(listing.Id);
            int agent = player.HomePurchase!.AgentId;

            PendingEvent? visit = AdvanceUntilVisit(session, 3);

            Assert.NotNull(visit);
            Assert.Equal(agent, visit!.PersonId);
            Assert.Equal(player.PartnerId == null ? Visit : Visit + ".con_pareja", visit.EventId);
            MomentSceneView scene = new LifePresenter(session).MomentScene()!;
            Assert.Equal(MomentSceneView.Visit, scene.Scene);
            Assert.Equal(listing.TypeId, scene.VisitHome!.DwellingId);
            Assert.Contains(scene.VisitHome.Members, m => m.Id == agent);
            Assert.Contains(scene.VisitHome.Members, m => m.IsPlayer);
            Assert.Equal(agent, scene.PersonId);
        }

        [Fact]
        public void EnLaVisita_MeLaQuedo_LaDejaElegida()
        {
            LifeSession session = Adult();
            Character player = session.World.Player;
            session.ScheduleHomeVisit(FirstListing(session).Id);
            Assert.NotNull(AdvanceUntilVisit(session, 3));

            Choose(session, ".quedarsela");

            Assert.Equal(HomePurchaseStage.Chosen, player.HomePurchase!.Stage);
            Assert.Equal(player.HomePurchase.UnitPrice, player.HomePurchase.AgreedUnitPrice);
        }

        [Fact]
        public void EnLaVisita_LoPienso_YDespuesSeDecideDesdeLaApp()
        {
            LifeSession session = Adult();
            Character player = session.World.Player;
            session.ScheduleHomeVisit(FirstListing(session).Id);
            Assert.NotNull(AdvanceUntilVisit(session, 3));

            Choose(session, ".pensarlo");

            HomeVisitView view = new LifePresenter(session).HomeVisit()!;
            Assert.Equal("vista", view.Stage);
            Assert.True(view.CanChoose);
            Assert.True(view.CanOffer);
            Assert.True(HomeVisitRules.CanSchedule(session.World, Content, player));
        }

        [Fact]
        public void EnLaVisita_SigoBuscando_DejaLaCasa()
        {
            LifeSession session = Adult();
            session.ScheduleHomeVisit(FirstListing(session).Id);
            Assert.NotNull(AdvanceUntilVisit(session, 3));

            Choose(session, ".seguir_buscando");

            Assert.Null(session.World.Player.HomePurchase);
        }

        [Fact]
        public void OfrecerMenos_EsCincoPorCientoMenosEnUFRedondas_YElDuenoContestaEnUnaODosSemanas()
        {
            LifeSession session = Adult();
            World world = session.World;
            Character player = world.Player;
            session.ScheduleHomeVisit(FirstListing(session).Id);
            HomePurchase purchase = player.HomePurchase!;
            purchase.Stage = HomePurchaseStage.Visited;
            GameDate offered = world.Date;

            session.OfferForHome();

            Assert.Equal(HomePurchaseStage.OfferSent, purchase.Stage);
            Assert.Equal(0, purchase.OfferUnitPrice!.Value % 10);
            Assert.InRange(purchase.OfferUnitPrice.Value, (purchase.UnitPrice * 0.95m) - 10, (purchase.UnitPrice * 0.95m) + 10);
            Assert.InRange(purchase.AnswerDate!.Value.WeeksSince(offered), 1, 2);

            for (int i = 0; i < 3 && purchase.Stage == HomePurchaseStage.OfferSent; i++)
            {
                session.Advance(1);
                while (session.Pending is PendingEvent pending)
                {
                    session.Choose(pending.AvailableOptions[0]);
                }
            }

            Assert.NotEqual(HomePurchaseStage.OfferSent, player.HomePurchase?.Stage ?? HomePurchaseStage.Visited);
            Assert.Contains(world.Journal, j => j.TextKey == HomeVisitRules.OfferAcceptedJournal || j.TextKey == HomeVisitRules.OfferRejectedJournal);
        }

        [Fact]
        public void OfertaAceptada_QuedaElegidaAlPrecioOfrecido_YRechazada_NoSePuedeOfrecerOtraVez()
        {
            var seen = new HashSet<bool>();
            for (ulong seed = 1; seed <= 40 && seen.Count < 2; seed++)
            {
                LifeSession session = Adult(seed);
                World world = session.World;
                Character player = world.Player;
                session.ScheduleHomeVisit(FirstListing(session).Id);
                player.HomePurchase!.Stage = HomePurchaseStage.Visited;
                session.OfferForHome();
                HomePurchase purchase = player.HomePurchase;
                new WeekCycle().AdvanceWeeks(world, purchase.AnswerDate!.Value.WeeksSince(world.Date), out _);
                bool? accepted = HomeVisitRules.Answer(world, Content, player);

                Assert.NotNull(accepted);
                seen.Add(accepted!.Value);
                if (accepted.Value)
                {
                    Assert.Equal(HomePurchaseStage.Chosen, purchase.Stage);
                    Assert.Equal(purchase.OfferUnitPrice, purchase.AgreedUnitPrice);
                }
                else
                {
                    Assert.Equal(HomePurchaseStage.Visited, purchase.Stage);
                    Assert.Equal(purchase.UnitPrice, purchase.AgreedUnitPrice);
                    Assert.False(HomeVisitRules.CanOffer(player));
                    Assert.True(HomeVisitRules.CanChoose(player));
                }
            }

            Assert.Equal(2, seen.Count);
        }

        [Fact]
        public void ElDueno_AceptaMasSiPideCaro_QueSiPideBarato()
        {
            LifeSession session = Adult();
            Character player = session.World.Player;
            SaleListing listing = FirstListing(session);
            decimal typical = ListingRules.Commune(Content, player, listing.CommuneId)!.SalePriceOf(listing.TypeId)!.Value;

            player.HomePurchase = new HomePurchase(listing.Id, listing.CommuneId, listing.TypeId, typical * 1.08m, 0, 0, player.Id, session.World.Date);
            double expensive = HomeVisitRules.AcceptChance(Content, player);
            player.HomePurchase = new HomePurchase(listing.Id, listing.CommuneId, listing.TypeId, typical * 0.92m, 0, 0, player.Id, session.World.Date);
            double cheap = HomeVisitRules.AcceptChance(Content, player);

            Assert.True(expensive > cheap);
            Assert.InRange(cheap, 0.05, 0.95);
            Assert.InRange(expensive, 0.05, 0.95);
        }

        [Fact]
        public void VisitaQueNoAlcanzoAPasar_SePierde()
        {
            LifeSession session = Adult();
            Character player = session.World.Player;
            SaleListing listing = FirstListing(session);
            player.HomePurchase = new HomePurchase(listing.Id, listing.CommuneId, listing.TypeId, listing.UnitPrice, 0, 0, player.Id,
                session.World.Date.AddWeeks(-(HomeVisitRules.MissedWeeks + 1)));

            session.Advance(1);

            Assert.Null(player.HomePurchase);
        }

        [Fact]
        public void MiTecho_MuestraLaCasaQueEstasViendo_YElBotonDeVisita()
        {
            LifeSession session = Adult();
            var presenter = new LifePresenter(session);
            SaleListing listing = FirstListing(session);

            HomeSaleDetailView before = presenter.HomeSale(listing.Id)!;
            Assert.True(before.CanSchedule);
            Assert.Null(before.Visit);

            presenter.ScheduleHomeVisit(listing.Id);

            HomeSaleDetailView after = presenter.HomeSale(listing.Id)!;
            Assert.False(after.CanSchedule);
            Assert.Equal("visita", after.Visit!.Stage);
            Assert.False(after.Visit.CanChoose);
            Assert.Equal("visita", presenter.HomeMarket("comuna.maipu")!.Visit!.Stage);
            Assert.False(presenter.HomeSale(PurchaseRules.Listings(session.World, Content, session.World.Player, "comuna.maipu")[1].Id)!.CanSchedule);
        }

        [Fact]
        public void LaCasaQueEstasViendo_SeGuardaYSeCarga()
        {
            LifeSession session = Adult();
            Character player = session.World.Player;
            session.ScheduleHomeVisit(FirstListing(session).Id);
            player.HomePurchase!.Stage = HomePurchaseStage.Visited;
            session.OfferForHome();
            HomePurchase purchase = player.HomePurchase;

            LifeSession loaded = LifeSession.Load(Content, session.SaveToText());

            HomePurchase again = loaded.World.Player.HomePurchase!;
            Assert.Equal(purchase.ListingId, again.ListingId);
            Assert.Equal(purchase.CommuneId, again.CommuneId);
            Assert.Equal(purchase.TypeId, again.TypeId);
            Assert.Equal(purchase.UnitPrice, again.UnitPrice);
            Assert.Equal(purchase.BaseCommonFees, again.BaseCommonFees);
            Assert.Equal(purchase.Floor, again.Floor);
            Assert.Equal(purchase.AgentId, again.AgentId);
            Assert.Equal(purchase.VisitDate, again.VisitDate);
            Assert.Equal(HomePurchaseStage.OfferSent, again.Stage);
            Assert.Equal(purchase.OfferUnitPrice, again.OfferUnitPrice);
            Assert.Equal(purchase.AnswerDate, again.AnswerDate);
            Assert.Equal(purchase.AgreedUnitPrice, again.AgreedUnitPrice);
        }
    }
}
