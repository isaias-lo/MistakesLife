using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Si dejas de pagar el dividendo de tu casa (D7b-3d): la llamada de cobranza, la demanda con el receptor,
    /// la mora y las costas, el aviso, el remate por videollamada (desierto, adjudicado o para el banco), el
    /// sobrante o el saldo, la entrega, y ponerse al día antes del remate (idea 5).
    /// </summary>
    public class HomeForeclosureTests
    {
        private const string MortgageId = "deuda.chile.hipotecario";

        // Paquetes propios: algunas pruebas cambian la probabilidad del remate desierto y no deben tocar las de otras clases.
        private static readonly System.Lazy<ContentDatabase> Own = new System.Lazy<ContentDatabase>(() => PackLoader.LoadAll(RepoPacks.Directory));

        private static ContentDatabase Content => Own.Value;

        /// <summary>Una vida de 30 años en Maipú, dueña de una casa de 3.000 UF con un crédito de 60 millones, sin plata.</summary>
        private static LifeSession Owner(decimal balance = 60000000m, bool livesThere = true)
        {
            var session = new LifeSession(Content, 21, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (30 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Character player = world.Player;
            ListingRules.MoveTo(world, Content, player, "comuna.maipu");
            var purchase = new HomePurchase("remate.prueba", "comuna.maipu", "vivienda.casa_pareada", 3000, 0, 0, 0, world.Date);
            player.Home = new OwnedHome(purchase, world.Date) { LivesThere = livesThere };
            if (livesThere)
            {
                player.SetFlag(HousingRules.LivesOnOwnFlag);
            }

            double priceIndex = world.EconomyOf("pais.chile")?.PriceIndex ?? 1;
            player.AddDebt(new Debt(MortgageId, balance, 240, priceIndex) { AnnualRate = 0.045 });
            player.Money = 0;
            return session;
        }

        /// <summary>Avanza semanas cobrando el dividendo y siguiendo la cobranza y el juicio (sin sueldo ni gastos).</summary>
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

        /// <summary>Avanza hasta que se cumple la condición (o falla pasados unos años).</summary>
        private static void Until(World world, System.Func<bool> done)
        {
            for (int i = 0; i < 5 * GameDate.WeeksPerYear && !done(); i++)
            {
                Weeks(world, 1);
            }

            Assert.True(done());
        }

        private static bool Wrote(World world, string key) =>
            world.Journal.Any(e => e.CharacterId == world.Player.Id && e.TextKey == key);

        private static HomeForeclosureDefinition Definition(Character player) => HomeForeclosureRules.Definition(Content, player)!;

        [Fact]
        public void DosDividendosSinPagar_TeLlamaCobranza_ConCaraYMomento()
        {
            LifeSession session = Owner();
            World world = session.World;
            Character player = world.Player;
            Until(world, () => player.Home!.Foreclosure?.CollectorId != null);

            Debt mortgage = HomeKeysRules.Mortgage(Content, player)!;
            Assert.Equal(Definition(player).CollectionMonths, mortgage.MonthsLate);
            Assert.Equal(HomeForeclosureRules.CollectionStep, HomeForeclosureRules.Due(world, player));
            Assert.False(player.Home!.Foreclosure!.Sued);
            Assert.True(Wrote(world, HomeForeclosureRules.CollectionJournal));
            Assert.NotNull(HomeForeclosureRules.Collector(world, player));
            Assert.Contains(Content.Events, e => e.OnForeclosureStep && e.Conditions != null && e.Conditions.Contains("'cobranza'"));
        }

        [Fact]
        public void AlSextoDividendo_ElBancoDemanda_ConReceptorPapelYFechaDeRemate()
        {
            LifeSession session = Owner();
            World world = session.World;
            Character player = world.Player;
            Until(world, () => player.Home!.Foreclosure?.Sued == true);

            HomeForeclosure lawsuit = player.Home!.Foreclosure!;
            HomeForeclosureDefinition definition = Definition(player);
            Assert.Equal(definition.LawsuitMonths, lawsuit.MonthsOwed);
            Assert.True(lawsuit.Owed > 0);
            Assert.True(lawsuit.Costs > 0);
            Assert.NotNull(HomeForeclosureRules.Receptor(world, player));
            Assert.Equal(HomeForeclosureRules.ReceptorStep, HomeForeclosureRules.Due(world, player));
            Assert.Equal(PaperRules.MortgageLawsuit, player.Papers.Last().Kind);
            Assert.True(Wrote(world, HomeForeclosureRules.LawsuitJournal));

            int months = HomeForeclosureRules.MonthsToAuction(world, player)!.Value;
            Assert.InRange(months, definition.AuctionMonths[0], definition.AuctionMonths[1]);
        }

        [Fact]
        public void EnElJuicio_SeSumanLosDividendosYLaMora()
        {
            LifeSession session = Owner();
            World world = session.World;
            Character player = world.Player;
            Until(world, () => player.Home!.Foreclosure?.Sued == true);
            HomeForeclosure lawsuit = player.Home!.Foreclosure!;
            decimal owed = lawsuit.Owed;
            int months = lawsuit.MonthsOwed;

            Weeks(world, HomeRentalRules.Weeks(2));
            Assert.True(lawsuit.MonthsOwed >= months + 1);
            Assert.True(lawsuit.Owed > owed);
            Assert.True(lawsuit.Penalty > 0);
        }

        [Fact]
        public void AntesDeLaDemanda_PagarLoAtrasado_TerminaLaCobranza()
        {
            LifeSession session = Owner();
            World world = session.World;
            Character player = world.Player;
            Until(world, () => player.Home!.Foreclosure?.CollectorId != null);
            Debt mortgage = HomeKeysRules.Mortgage(Content, player)!;
            decimal balance = mortgage.Balance;
            decimal amount = HomeForeclosureRules.ToCatchUp(Content, player);
            Assert.False(HomeForeclosureRules.CanCatchUp(Content, player));

            player.Money = amount + 1000;
            Assert.True(HomeForeclosureRules.CatchUp(world, Content, player));
            Assert.Equal(0, mortgage.MonthsLate);
            Assert.Equal(1000, player.Money);
            Assert.True(mortgage.Balance < balance);
            Assert.Null(player.Home!.Foreclosure);
        }

        [Fact]
        public void DespuesDeLaDemanda_PagarTodo_TerminaElJuicio_YNoHayRemate()
        {
            LifeSession session = Owner();
            World world = session.World;
            Character player = world.Player;
            Until(world, () => player.Home!.Foreclosure?.Sued == true);
            HomeForeclosure lawsuit = player.Home!.Foreclosure!;
            decimal amount = HomeForeclosureRules.ToCatchUp(Content, player);
            Assert.Equal(lawsuit.Owed + lawsuit.Penalty + lawsuit.Costs, amount);

            player.Money = amount;
            Assert.True(HomeForeclosureRules.CatchUp(world, Content, player));
            Assert.Null(player.Home!.Foreclosure);
            Assert.True(Wrote(world, HomeForeclosureRules.PaidJournal));
            Assert.Equal(0, player.Money);
        }

        [Fact]
        public void SinPagar_SaleElAviso_SeRemata_YEntregasLaCasa()
        {
            LifeSession session = Owner();
            World world = session.World;
            Character player = world.Player;
            Until(world, () => player.Home?.Foreclosure?.NoticeSent == true);
            Assert.True(Wrote(world, HomeForeclosureRules.NoticeJournal));
            HomeForeclosure lawsuit = player.Home!.Foreclosure!;
            Assert.True(lawsuit.Minimum >= HomeKeysRules.Mortgage(Content, player)!.Balance);

            Until(world, () => player.ForeclosedHome != null);
            HomeForeclosureRecord record = player.ForeclosedHome!;
            Assert.True(record.Price >= record.Mortgage || record.Leftover > 0);
            Assert.True(Wrote(world, HomeForeclosureRules.AuctionedJournal));
            Assert.Equal(HomeSaleRules.Refusal.Auctioned, HomeSaleRules.WhyNotList(Content, player));

            Until(world, () => player.Home == null);
            Assert.True(Wrote(world, HomeForeclosureRules.HandoverJournal));
            Assert.False(player.HasFlag(HousingRules.LivesOnOwnFlag));
        }

        [Fact]
        public void ConCasaQueValeMasQueLaDeuda_ElSobranteVaATuCuenta()
        {
            LifeSession session = Owner(balance: 20000000m);
            World world = session.World;
            Character player = world.Player;
            Until(world, () => player.Home?.Foreclosure?.Sued == true);
            player.Home!.Foreclosure!.Deserted = 0;
            HomeForeclosureDefinition definition = Definition(player);
            definition.DesertedChance = 0;
            try
            {
                Until(world, () => player.ForeclosedHome != null);
            }
            finally
            {
                definition.DesertedChance = 0.25;
            }

            HomeForeclosureRecord record = player.ForeclosedHome!;
            Assert.False(record.ToBank);
            Assert.True(record.Surplus > 0);
            Assert.Equal(record.Price - record.Mortgage - record.Penalty - record.Costs, record.Surplus);
            Assert.Equal(record.Surplus, player.Money);
            Assert.Null(HomeKeysRules.Mortgage(Content, player));
        }

        [Fact]
        public void RematesDesiertos_BajaElMinimo_YConDosElBancoSeQuedaConLaCasa()
        {
            LifeSession session = Owner();
            World world = session.World;
            Character player = world.Player;
            HomeForeclosureDefinition definition = Definition(player);
            Until(world, () => player.Home?.Foreclosure?.NoticeSent == true);
            decimal minimum = player.Home!.Foreclosure!.Minimum;
            definition.DesertedChance = 1;
            try
            {
                Until(world, () => player.Home!.Foreclosure!.Deserted == 1);
                Assert.True(player.Home!.Foreclosure!.Minimum < minimum);
                Assert.True(Wrote(world, HomeForeclosureRules.DesertedJournal));
                Until(world, () => player.ForeclosedHome != null);
            }
            finally
            {
                definition.DesertedChance = 0.25;
            }

            Assert.True(player.ForeclosedHome!.ToBank);
            Assert.Equal(definition.DesertedToBank, player.Home!.Foreclosure!.Deserted);
        }

        [Fact]
        public void CasaRematada_NoSePuedeVenderNiArrendar()
        {
            LifeSession session = Owner(livesThere: false);
            World world = session.World;
            Character player = world.Player;
            Until(world, () => player.ForeclosedHome != null);
            Assert.Equal(HomeSaleRules.Refusal.Auctioned, HomeSaleRules.WhyNotList(Content, player));
            Assert.Equal(HomeRentalRules.Refusal.Auctioned, HomeRentalRules.WhyNotList(Content, player));
        }

        [Fact]
        public void Remate_SeGuarda()
        {
            LifeSession session = Owner();
            World world = session.World;
            Character player = world.Player;
            Until(world, () => player.Home?.Foreclosure?.Sued == true);
            LifeSession loaded = LifeSession.Load(Content, session.SaveToText());
            HomeForeclosure saved = loaded.World.Player.Home!.Foreclosure!;
            Assert.Equal(player.Home!.Foreclosure!.Owed, saved.Owed);
            Assert.Equal(player.Home.Foreclosure.AuctionWeek, saved.AuctionWeek);
            Assert.Equal(player.Home.Foreclosure.ReceptorId, saved.ReceptorId);
            Assert.Equal(player.Home.Foreclosure.Step, saved.Step);

            Until(world, () => player.ForeclosedHome != null);
            LifeSession auctioned = LifeSession.Load(Content, session.SaveToText());
            Assert.Equal(player.ForeclosedHome!.Price, auctioned.World.Player.ForeclosedHome!.Price);
            Assert.Equal(player.ForeclosedHome.AuctionedOn, auctioned.World.Player.ForeclosedHome.AuctionedOn);
        }

        [Fact]
        public void EnUnaVidaCompleta_PasanLosCuatroMomentos()
        {
            System.Collections.Generic.HashSet<string> seen = CareerAreaLives.ForeclosureEvents(Content, lives: 1);
            Assert.Contains("evento.chile.remate.cobranza", seen);
            Assert.Contains("evento.chile.remate.receptor", seen);
            Assert.Contains("evento.chile.remate.aviso", seen);
            Assert.Contains("evento.chile.remate.videollamada", seen);
        }

        [Fact]
        public void PagandoAlDia_NuncaHayCobranza()
        {
            LifeSession session = Owner();
            World world = session.World;
            Character player = world.Player;
            player.Money = 900000000m;
            Weeks(world, GameDate.WeeksPerYear);
            Assert.Null(player.Home!.Foreclosure);
            Assert.False(Wrote(world, HomeForeclosureRules.CollectionJournal));
        }
    }
}
