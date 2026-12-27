using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Si dejas de pagar tu casa en Argentina (D7b-3d-4): la cuota UVA y tu sueldo, la carta documento, el banco
    /// que reclama toda la deuda, la subasta con base de dos tercios (rebajada un cuarto, y después sin base),
    /// refinanciar con tope de plazo, pagar la cuota con tu pareja y vender antes.
    /// </summary>
    public class ArgentinaForeclosureTests
    {
        private const string MortgageId = "deuda.argentina.hipotecario_uva";

        // Paquetes propios: algunas pruebas cambian la probabilidad de la subasta desierta.
        private static readonly Lazy<ContentDatabase> Own = new Lazy<ContentDatabase>(() => PackLoader.LoadAll(RepoPacks.Directory));

        private static ContentDatabase Content => Own.Value;

        /// <summary>Una vida de 30 años en Caballito, dueña de un departamento de US$ 80.000 con crédito UVA, sin plata.</summary>
        private static LifeSession Owner(decimal balance = 60000000m, int installments = 240)
        {
            var session = new LifeSession(Content, 21, "pais.argentina");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (30 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Character player = world.Player;
            ListingRules.MoveTo(world, Content, player, "comuna.caballito");
            string type = PurchaseRules.Listings(world, Content, player, "comuna.caballito")[0].TypeId;
            var purchase = new HomePurchase("remate.argentina", "comuna.caballito", type, 80000, 0, 0, 0, world.Date);
            player.Home = new OwnedHome(purchase, world.Date) { LivesThere = true };
            player.SetFlag(HousingRules.LivesOnOwnFlag);
            double priceIndex = world.EconomyOf("pais.argentina")?.PriceIndex ?? 1;
            player.AddDebt(new Debt(MortgageId, balance, installments, priceIndex) { AnnualRate = 0.067 });
            player.Money = 0;
            return session;
        }

        private static void Weeks(World world, int weeks)
        {
            var debts = new DebtSystem(Content);
            var system = new HomeForeclosureSystem(Content);
            for (int i = 0; i < weeks; i++)
            {
                new WeekCycle().AdvanceWeeks(world, 1, out _);
                var context = new WeekContext(world.Date, new GameRandom((ulong)world.Date.TotalWeeks));
                debts.Tick(world, context);
                system.Tick(world, context);
            }
        }

        private static void Until(World world, Func<bool> done)
        {
            for (int i = 0; i < 6 * GameDate.WeeksPerYear && !done(); i++)
            {
                Weeks(world, 1);
            }

            Assert.True(done());
        }

        private static HomeForeclosureDefinition Definition(Character player) => HomeForeclosureRules.Definition(Content, player)!;

        private static bool Wrote(World world, string key) => world.Journal.Any(e => e.TextKey == key);

        /// <summary>Una pareja con quien vive, que trabaja y la quiere (o no).</summary>
        private static Character MoveInPartner(World world, int affection, int trust)
        {
            Character player = world.Player;
            var partner = new Character(world.NextCharacterId(), "Lucía", "Sosa", Sex.Female, player.BirthDate, new Personality(50, 50, 50, 50, 50), new Stats(80, 80, 50))
            {
                Residence = player.Residence,
                WorkStatus = WorkStatus.Working,
            };
            world.AddCharacter(partner);
            if (player.PartnerId is int old && world.TryGetCharacter(old, out Character? before))
            {
                before!.PartnerId = null;
            }

            player.PartnerId = partner.Id;
            partner.PartnerId = player.Id;
            player.CoupleStage = CoupleStage.LivingTogether;
            partner.CoupleStage = CoupleStage.LivingTogether;
            Relationship feelings = RelationshipRules.Edit(world, partner, player);
            feelings.Affection = affection;
            feelings.Trust = trust;
            Assert.True(CoupleRules.LivesWithPartner(world, player));
            return partner;
        }

        [Fact]
        public void DosCuotasSinPagar_CartaDocumento_ConPersonaYMomento()
        {
            LifeSession session = Owner();
            World world = session.World;
            Until(world, () => HomeForeclosureRules.Due(world, world.Player) == HomeForeclosureRules.CollectionStep);
            Assert.Equal(2, HomeKeysRules.Mortgage(Content, world.Player)!.MonthsLate);
            Assert.NotNull(HomeForeclosureRules.Collector(world, world.Player));
            Assert.True(Wrote(world, HomeForeclosureRules.CollectionJournal));
        }

        [Fact]
        public void ConDemanda_ElBancoReclamaTodaLaDeuda_YPagarlaLaCancela()
        {
            LifeSession session = Owner();
            World world = session.World;
            Character player = world.Player;
            Until(world, () => player.Home!.Foreclosure?.Sued == true);
            Assert.Equal(4, player.Home!.Foreclosure!.MonthsOwed);
            Weeks(world, 10);
            HomeForeclosure lawsuit = player.Home.Foreclosure!;
            decimal balance = HomeKeysRules.Mortgage(Content, player)!.Balance;
            Assert.True(lawsuit.Penalty > 0);
            Assert.Equal(balance + lawsuit.Penalty + lawsuit.Costs, HomeForeclosureRules.ToCatchUp(Content, player));

            player.Money = HomeForeclosureRules.ToCatchUp(Content, player) + 5;
            Assert.True(HomeForeclosureRules.CatchUp(world, Content, player));
            Assert.Equal(5, player.Money);
            Assert.Null(HomeKeysRules.Mortgage(Content, player));
            Assert.Null(player.Home.Foreclosure);
            Assert.NotNull(player.Home);
        }

        [Fact]
        public void Subasta_LaBaseSonDosTerciosDelValor_YElPrecioNoBajaDeAhi()
        {
            LifeSession session = Owner(balance: 20000000m);
            World world = session.World;
            Character player = world.Player;
            HomeForeclosureDefinition definition = Definition(player);
            double before = definition.DesertedChance;
            definition.DesertedChance = 0;
            try
            {
                Until(world, () => player.Home?.Foreclosure?.NoticeSent == true);
                decimal minimum = player.Home!.Foreclosure!.Minimum;
                decimal value = HomeValueRules.Money(world, Content, player);
                Assert.InRange(minimum / value, 0.66m, 0.675m);
                Until(world, () => player.ForeclosedHome != null);
                Assert.True(player.ForeclosedHome!.Price >= minimum);
                Assert.True(player.ForeclosedHome.Surplus > 0);
            }
            finally
            {
                definition.DesertedChance = before;
            }
        }

        [Fact]
        public void SubastasDesiertas_BajaLaBaseUnCuarto_YLaTerceraEsSinBase()
        {
            LifeSession session = Owner();
            World world = session.World;
            Character player = world.Player;
            HomeForeclosureDefinition definition = Definition(player);
            double before = definition.DesertedChance;
            Until(world, () => player.Home?.Foreclosure?.NoticeSent == true);
            decimal first = player.Home!.Foreclosure!.Minimum;
            definition.DesertedChance = 1;
            try
            {
                Until(world, () => player.Home!.Foreclosure!.Deserted == 1);
                decimal second = player.Home!.Foreclosure!.Minimum;
                Assert.InRange(second / first, 0.749m, 0.751m);
                Until(world, () => player.Home!.Foreclosure!.NoticeSent);
                Assert.Equal(second, player.Home!.Foreclosure!.Minimum);
                Until(world, () => player.ForeclosedHome != null);
                Assert.Equal(2, player.Home!.Foreclosure!.Deserted);
                Assert.False(player.ForeclosedHome!.ToBank);
                Assert.True(player.ForeclosedHome.Price <= second);
            }
            finally
            {
                definition.DesertedChance = before;
            }
        }

        [Fact]
        public void Refinanciar_SoloAlargaHastaUnCuartoDelPlazo()
        {
            World world = Owner(installments: 360).World;
            Assert.Equal(new[] { 0, 3, 7 }, MortgageRescheduleRules.Options(world, Content, world.Player));
            world = Owner(installments: 240).World;
            Assert.Equal(new[] { 0, 3 }, MortgageRescheduleRules.Options(world, Content, world.Player));
            world = Owner(installments: 120).World;
            Assert.Equal(new[] { 0 }, MortgageRescheduleRules.Options(world, Content, world.Player));
        }

        [Fact]
        public void Pareja_SiTeQuiere_PoneSuParteAntesDeLaCuota()
        {
            LifeSession session = Owner(balance: 20000000m);
            World world = session.World;
            Character player = world.Player;
            Character partner = MoveInPartner(world, 90, 90);
            Assert.True(HomePartnerPayRules.Ask(world, Content, player));
            Assert.Equal(partner.Id, player.Home!.PartnerPaysId);
            Assert.True(Wrote(world, HomePartnerPayRules.PaysJournal));

            decimal quota = HomeKeysRules.Dividend(world, Content, player);
            decimal share = HomePartnerPayRules.Share(world, Content, player, quota);
            Assert.InRange(share, 1, Math.Ceiling(quota / 2));
            player.Money = (quota - share) * 1.1m;
            Weeks(world, 5);
            Assert.Equal(0, HomeKeysRules.Mortgage(Content, player)!.MonthsLate);

            // Y se guarda.
            LifeSession loaded = LifeSession.Load(Content, session.SaveToText());
            Assert.Equal(partner.Id, loaded.World.Player.Home!.PartnerPaysId);
        }

        [Fact]
        public void Pareja_SiNoAlcanzaNiEntreLosDos_NoPoneNada()
        {
            World world = Owner().World;
            Character player = world.Player;
            MoveInPartner(world, 90, 90);
            Assert.True(HomePartnerPayRules.Ask(world, Content, player));
            Weeks(world, 5);
            Assert.Equal(0, player.Money);
            Assert.True(HomeKeysRules.Mortgage(Content, player)!.MonthsLate > 0);
        }

        [Fact]
        public void Pareja_SinConfianza_DiceQueNo_YHayQueEsperar()
        {
            World world = Owner().World;
            Character player = world.Player;
            MoveInPartner(world, 90, 10);
            Assert.False(HomePartnerPayRules.Ask(world, Content, player));
            Assert.Null(player.Home!.PartnerPaysId);
            Assert.Equal(HomePartnerPayRules.Refusal.AskedRecently, HomePartnerPayRules.WhyNot(world, Content, player));
        }

        [Fact]
        public void Pareja_SiDejanDeVivirJuntos_VuelvesAPagarlaCompleta_YElBancoTeAvisa()
        {
            World world = Owner().World;
            Character player = world.Player;
            MoveInPartner(world, 90, 90);
            Assert.True(HomePartnerPayRules.Ask(world, Content, player));
            player.CoupleStage = CoupleStage.Dating;
            Weeks(world, 5);
            Assert.Null(player.Home!.PartnerPaysId);
            Assert.True(Wrote(world, HomePartnerPayRules.StopsJournal));
        }

        [Fact]
        public void VenderEnJuicio_ElPrecioTambienPagaMoraYCostas()
        {
            World world = Owner(balance: 20000000m).World;
            Character player = world.Player;
            Until(world, () => player.Home!.Foreclosure?.Sued == true);
            HomeForeclosure lawsuit = player.Home!.Foreclosure!;
            HomeSaleRecord record = HomeSaleRules.Settlement(world, Content, player, 80000, byBroker: true);
            Assert.Equal(HomeKeysRules.Mortgage(Content, player)!.Balance + lawsuit.Penalty + lawsuit.Costs, record.Mortgage);
        }

        [Fact]
        public void Pantalla_TuCuotaUva_MuestraLoQueSeLlevaDeTuSueldo()
        {
            LifeSession session = Owner();
            HomeQuotaView view = new LifePresenter(session).HomeQuota()!;
            Assert.StartsWith("Tu cuota de este mes, en pesos", view.Title);
            Assert.Contains("UVA", view.Note);
            Assert.Equal(0.25, view.Limit);
            Assert.Equal("25 %", view.LimitLabel);
            Assert.True(view.Over == (view.Share == null || view.Share > 0.25));
            Assert.DoesNotContain("ui.", view.ShareNote + view.ShareTitle + view.DoorFact);
        }

        [Fact]
        public void Pantalla_Atrasado_CaminoHastaLaEntrega_YSalidasArgentinas()
        {
            LifeSession session = Owner();
            World world = session.World;
            MoveInPartner(world, 90, 90);
            Until(world, () => world.Player.Home!.Foreclosure?.CollectorId != null);
            var presenter = new LifePresenter(session);
            HomeForeclosureView view = presenter.HomeForeclosure()!;
            Assert.Equal(new[] { "Cuota sin pagar", "Carta documento", "Demanda", "Edicto", "Subasta", "Entrega" }, view.Steps.Select(s => s.Title));
            Assert.Equal("ATRASADA", view.Stamp);
            HomeExitsView exits = presenter.HomeExits()!;
            Assert.True(exits.ShowReschedule);
            Assert.True(exits.ShowPartner);
            Assert.True(exits.ShowSell);
            Assert.True(exits.ShowPeople);
            Assert.False(exits.ShowInsurance);
            string all = string.Join(" ", exits.RescheduleTitle, exits.RescheduleNote, exits.PartnerTitle, exits.PartnerLine, exits.PartnerGain, exits.PartnerLoss,
                exits.PartnerButton, exits.SellTitle, exits.SellNote, exits.SellNet, exits.SellButton, exits.PeopleNote, view.OwedNote, view.CountdownNote, view.DoorFact);
            Assert.DoesNotContain("ui.", all);
            Assert.DoesNotContain("dividendo", all.ToLowerInvariant());
            Assert.DoesNotContain("remate", all.ToLowerInvariant());

            Until(world, () => world.Player.Home!.Foreclosure!.Sued);
            view = new LifePresenter(session).HomeForeclosure()!;
            Assert.Contains("toda la deuda", view.OwedNote);
        }

        [Fact]
        public void Chile_NoMuestraLaCuotaUvaNiLaPareja()
        {
            var session = new LifeSession(Content, 21, "pais.chile");
            Assert.Null(new LifePresenter(session).HomeQuota());
            Assert.Equal(0, Content.GetCountry("pais.chile").Economy!.Housing!.Purchase!.Foreclosure!.PartnerShare);
        }

        [Fact]
        public void EnUnaVidaCompleta_PasanLosCuatroMomentos()
        {
            HashSet<string> seen = CareerAreaLives.ArgentinaForeclosureEvents(Content, lives: 1);
            Assert.Contains("evento.argentina.remate.carta", seen);
            Assert.Contains("evento.argentina.remate.oficial", seen);
            Assert.Contains("evento.argentina.remate.edicto", seen);
            Assert.Contains("evento.argentina.remate.subasta", seen);
        }
    }
}
