using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Mercado, parte 1: la bolsa de Chile. Sus empresas son empresas del mundo (con gente
    /// trabajando y un gerente general que es persona), se mueve cinco días por semana según
    /// la economía, se compra y vende con comisión más IVA, la ganancia paga el impuesto único
    /// al declarar y los dividendos llegan a la cuenta con correo.
    /// </summary>
    public class StockMarketTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private static StockMarketDefinition Chile => Content.GetCountry("pais.chile").Economy!.StockMarket!;

        private const string Nacional = "accion.chile.banco_nacional";

        /// <summary>Una vida en Chile a los 26 años, con cuenta en el Banco Pacífico, correo y plata.</summary>
        private static LifeSession Investor(decimal money = 5000000m)
        {
            var session = new LifeSession(Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new Simulation.WeekCycle().AdvanceWeeks(world, (26 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Character player = world.Player;
            decimal net = PayrollCalculator.ToToday(850000m, world.EconomyOf("pais.chile")!.PriceIndex);
            player.Job = new Job(JobKind.Employee, net, 1) { MonthsInJob = 12 };
            player.LastPayslip = new Payslip(world.Date, JobKind.Employee, net, new List<PayslipLine>(), net);
            foreach (Debt debt in player.Debts.ToList())
            {
                player.RemoveDebt(debt);
            }

            player.Delinquent = false;
            Effect.Parse("jugador.abrir_cuenta('banco.chile.pacifico')").Apply(new EventScope(world, Content, player, null, readOnly: false));
            PhoneRules.CreateMail(world, player);
            player.Money = money;
            return session;
        }

        private static void Play(LifeSession session, int weeks)
        {
            int target = session.World.Date.TotalWeeks + weeks;
            while (session.World.Player.IsAlive && session.World.Date.TotalWeeks < target)
            {
                if (session.Pending != null)
                {
                    session.Choose(session.Pending.AvailableOptions[0]);
                    continue;
                }

                session.Advance(target - session.World.Date.TotalWeeks);
            }
        }

        [Fact]
        public void LasEmpresasDeLaBolsa_SonEmpresasDelMundo_ConUnGerenteGeneralQueEsUnaPersonaAlConocerla()
        {
            var session = new LifeSession(Content, 3, "pais.chile");
            Play(session, 4);
            World world = session.World;

            StockMarket market = world.StockMarketOf("pais.chile")!;
            List<StockQuote> shares = market.Quotes.Values.Where(q => Chile.Instrument(q.InstrumentId)!.IsShare).ToList();
            Assert.Equal(15, shares.Count);
            Assert.Equal(6, shares.Select(q => Chile.Instrument(q.InstrumentId)!.SectorId).Distinct().Count());
            foreach (StockQuote quote in shares)
            {
                Company company = world.CompanyById(quote.CompanyId)!;
                Assert.Equal(Chile.Instrument(quote.InstrumentId)!.CompanyNameId, company.NameId);
                Assert.Equal("empresa.tamano.grande", company.SizeId);

                Assert.Null(StockMarketRules.ManagerOf(world, company));
                Character manager = StockMarketRules.ManagerFor(world, Content, company)!;
                Assert.Same(manager, StockMarketRules.ManagerFor(world, Content, company));
                Assert.True(manager.IsAlive);
                Assert.Equal(company.Id, manager.Job!.CompanyId);
                Assert.InRange(manager.AgeInYears(world.Date), StockMarketRules.ManagerMinAge, StockMarketRules.ManagerMaxAge + 1);
            }

            // El Banco Nacional de la bolsa es el mismo banco donde se abre una cuenta.
            Assert.Equal("banco.chile.nacional", world.CompanyById(market.Quote(Nacional)!.CompanyId)!.NameId);
        }

        [Fact]
        public void ElGerenteGeneral_QueDejaLaEmpresa_EsReemplazadoPorOtraPersona()
        {
            var session = new LifeSession(Content, 3, "pais.chile");
            Play(session, 2);
            World world = session.World;
            StockMarket market = world.StockMarketOf("pais.chile")!;
            Company company = world.CompanyById(market.Quote(Nacional)!.CompanyId)!;
            Character before = StockMarketRules.ManagerFor(world, Content, company)!;

            before.Job = null;
            StockMarketRules.EnsureManagers(world, Content, market, Chile);

            Character after = StockMarketRules.ManagerOf(world, company)!;
            Assert.NotEqual(before.Id, after.Id);
            Assert.Equal(company.Id, after.Job!.CompanyId);
        }

        [Fact]
        public void ElGerenteGeneral_SeJubilaALos65_YLlegaOtro()
        {
            var session = new LifeSession(Content, 3, "pais.chile");
            Play(session, 2);
            World world = session.World;
            StockMarket market = world.StockMarketOf("pais.chile")!;
            Company company = world.CompanyById(market.Quote(Nacional)!.CompanyId)!;
            Character before = StockMarketRules.ManagerFor(world, Content, company)!;
            Assert.True(StockMarketRules.IsManager(world, before));

            new Simulation.WeekCycle().AdvanceWeeks(world, (StockMarketRules.ManagerRetirementAge - before.AgeInYears(world.Date)) * GameDate.WeeksPerYear, out _);
            StockMarketRules.EnsureManagers(world, Content, market, Chile);

            Assert.Equal(WorkStatus.Retired, before.WorkStatus);
            Assert.Null(before.Job);
            Assert.NotEqual(before.Id, StockMarketRules.ManagerOf(world, company)!.Id);
        }

        [Fact]
        public void LaBolsa_SeMueveCincoDiasPorSemana_YCae14PorCientoElPrimerDiaDeUnaCrisis()
        {
            var market = new StockMarket("pais.chile", 1000);
            var random = new GameRandom(7);
            StockMarketRules.SimulateWeek(market, Chile, "economia.ciclo.normal", 0.03, random);
            Assert.Equal(StockMarket.DaysPerWeek, market.IndexDays.Count);

            double before = market.Index;
            StockMarketRules.SimulateWeek(market, Chile, "economia.ciclo.crisis", 0.03, random);
            double firstDay = (market.IndexDays[0] / before) - 1;

            // 16-03-2020: la bolsa de Santiago cayó más de 14 % en un día. Más o menos el ruido de un día.
            Assert.InRange(firstDay, -0.22, -0.07);
            Assert.Equal(StockMarket.DaysPerWeek, market.IndexDays.Count);
            Assert.Equal(2, market.IndexWeeks.Count);
        }

        [Fact]
        public void EnAnosNormales_LaBolsaGanaSobreLaInflacion_YElDolarSigueLaInflacionDeChileMenosLaDeAfuera()
        {
            var market = new StockMarket("pais.chile", 1000);
            var world = new World(11);
            foreach (StockInstrumentDefinition instrument in Chile.Instruments)
            {
                market.Add(new StockQuote(instrument.Id, instrument.InitialPrice));
            }

            var random = new GameRandom(99);
            int weeks = 30 * GameDate.WeeksPerYear;
            for (int week = 0; week < weeks; week++)
            {
                StockMarketRules.SimulateWeek(market, Chile, "economia.ciclo.normal", 0.03, random);
            }

            // 30 años normales al 6 % real más 3 % de inflación: el índice sube cerca de 9 % al año.
            double yearly = System.Math.Pow(market.Index / 1000, 1.0 / 30) - 1;
            Assert.InRange(yearly, 0.05, 0.13);

            double dollar = System.Math.Pow((double)(market.Quote("dolar.chile")!.Price / 950m), 1.0 / 30) - 1;
            Assert.InRange(dollar, -0.04, 0.06);
        }

        [Fact]
        public void Comprar_PagaLasAccionesMasComisionConIva_DesdeLaCuentaDelBanco()
        {
            LifeSession session = Investor();
            World world = session.World;
            Character player = world.Player;
            decimal before = player.Money;

            Assert.Equal(StockMarketRules.Refusal.None, StockMarketRules.Buy(world, Content, player, Nacional, 1000));

            decimal price = world.StockMarketOf("pais.chile")!.Quote(Nacional)!.Price;
            decimal fees = System.Math.Round(1000 * price * 0.005m * 1.19m, System.MidpointRounding.AwayFromZero);
            Assert.Equal(before - (1000 * price) - fees, player.Money);
            Assert.Equal(1000, player.Portfolio!.Holding(Nacional)!.Units);
            Assert.Equal((1000 * price) + fees, player.Portfolio.Holding(Nacional)!.Cost);
            Assert.Equal(StockMarketRules.BuyMovement, player.Account!.Movements.Last().Id);
            Assert.Equal(1000 * price, StockMarketRules.Value(world, player));
        }

        [Fact]
        public void SinCuentaDelBanco_SinPlataOMenorDeEdad_NoPuedeComprar()
        {
            LifeSession session = Investor(money: 1000m);
            World world = session.World;
            Character player = world.Player;
            Assert.Equal(StockMarketRules.Refusal.NoMoney, StockMarketRules.Buy(world, Content, player, "accion.chile.litio_salar_grande", 1));

            player.Account = null;
            Assert.Equal(StockMarketRules.Refusal.NoAccount, StockMarketRules.Buy(world, Content, player, Nacional, 1));

            var young = new LifeSession(Content, 5, "pais.chile");
            new Simulation.WeekCycle().AdvanceWeeks(young.World, 16 * GameDate.WeeksPerYear, out _);
            Assert.Equal(StockMarketRules.Refusal.Age, StockMarketRules.Buy(young.World, Content, young.World.Player, Nacional, 1));
        }

        [Fact]
        public void Vender_ConGanancia_QuedaEnLaDeclaracionDeAbril_YPagaElImpuestoUnicoDel10PorCiento()
        {
            LifeSession session = Investor();
            World world = session.World;
            Character player = world.Player;
            Assert.Equal(StockMarketRules.Refusal.None, StockMarketRules.Buy(world, Content, player, Nacional, 10000));
            decimal cost = player.Portfolio!.Holding(Nacional)!.Cost;

            StockQuote quote = world.StockMarketOf("pais.chile")!.Quote(Nacional)!;
            quote.Price *= 1.2m;
            decimal before = player.Money;
            Assert.Equal(StockMarketRules.Refusal.None, StockMarketRules.Sell(world, Content, player, Nacional, 10000));

            decimal amount = 10000 * quote.Price;
            decimal fees = StockMarketRules.Fees(Chile, amount);
            Assert.Equal(before + amount - fees, player.Money);
            Assert.Null(player.Portfolio.Holding(Nacional));
            decimal gain = amount - fees - cost;
            Assert.Equal(gain, player.IncomeOf(world.Date.Year)!.StockGains);
            Assert.Equal(gain, player.Portfolio.Trades.Last().Gain);

            // Sin otros ingresos, la declaración cobra solo el 10 % de lo ganado (Ley 21.420).
            AnnualTaxDefinition rules = Content.GetCountry("pais.chile").Economy!.AnnualTax!;
            var income = new AnnualIncome(world.Date.Year) { StockGains = gain };
            TaxReturn result = TaxReturnCalculator.Compute(income, rules, 1);
            Assert.Equal(System.Math.Round(gain * 0.1m, System.MidpointRounding.AwayFromZero), result.Tax);
        }

        [Fact]
        public void VenderUnaParte_RestaSuParteDelCosto_YNoSePuedeVenderMasDeLoQueTienes()
        {
            LifeSession session = Investor();
            World world = session.World;
            Character player = world.Player;
            StockMarketRules.Buy(world, Content, player, Nacional, 300);
            decimal cost = player.Portfolio!.Holding(Nacional)!.Cost;

            Assert.Equal(StockMarketRules.Refusal.NotEnough, StockMarketRules.Sell(world, Content, player, Nacional, 301));
            Assert.Equal(StockMarketRules.Refusal.None, StockMarketRules.Sell(world, Content, player, Nacional, 100));
            Assert.Equal(200, player.Portfolio.Holding(Nacional)!.Units);
            Assert.Equal(cost - System.Math.Round(cost / 3, 2, System.MidpointRounding.AwayFromZero), player.Portfolio.Holding(Nacional)!.Cost);
        }

        [Fact]
        public void ElDividendo_LlegaALaCuentaDelBanco_ConCorreoDeLaCorredora_YElPrecioBajaEnLoMismo()
        {
            LifeSession session = Investor();
            World world = session.World;
            Character player = world.Player;
            StockMarketRules.Buy(world, Content, player, Nacional, 2000);
            StockMarket market = world.StockMarketOf("pais.chile")!;
            decimal price = market.Quote(Nacional)!.Price;
            decimal before = player.Money;

            StockMarketRules.PayDividends(world, market, Chile);

            decimal dividend = System.Math.Round(price * 0.055m, 2, System.MidpointRounding.AwayFromZero);
            Assert.Equal(before + System.Math.Round(2000 * dividend, System.MidpointRounding.AwayFromZero), player.Money);
            Assert.Equal(price - dividend, market.Quote(Nacional)!.Price);
            Assert.Equal(StockMarketRules.DividendMovement, player.Account!.Movements.Last().Id);
            Assert.Equal(StockTradeKind.Dividend, player.Portfolio!.Trades.Last().Kind);

            MailSystem.Deliver(world, Content);
            Assert.Contains(player.Mail!.Messages, m => m.MailId == "correo.chile.bolsa.dividendo");
        }

        [Fact]
        public void LasEmpresasDeLaBolsa_ContratanGenteDeVariasCarreras_YAparecenEnLosAvisos()
        {
            LifeSession session = Investor();
            World world = session.World;
            Character player = world.Player;
            CareerDefinition software = Content.GetCareer("carrera.software");

            // El Banco Nacional contrata contadores y también gente de software: es una sola empresa.
            Assert.Contains("banco.chile.nacional", StockMarketRules.EmployerNames(Content, "pais.chile", software));
            Company bank = CompanyRules.Hire(world, Content, player, software, nameId: "banco.chile.nacional")!;
            Assert.Equal(world.StockMarketOf("pais.chile")!.Quote(Nacional)!.CompanyId, bank.Id);
            Assert.Equal(1, world.Companies.Count(c => c.NameId == "banco.chile.nacional"));

            // Quien entra a una empresa grande a veces llega a una de la bolsa.
            int listed = 0;
            for (int i = 0; i < 40; i++)
            {
                new Simulation.WeekCycle().AdvanceWeeks(world, 1, out _);
                Company company = CompanyRules.Hire(world, Content, player, software, sizeId: null)!;
                listed += StockMarketRules.ListedOf(Content, company) != null ? 1 : 0;
            }

            Assert.InRange(listed, 1, 30);
        }

        [Fact]
        public void LasEmpresasDeLaBolsa_NoQuiebranComoLasDemas()
        {
            LifeSession session = Investor();
            World world = session.World;
            StockMarket market = StockMarketRules.Ensure(world, Content, "pais.chile")!;
            Company company = world.CompanyById(market.Quote(Nacional)!.CompanyId)!;
            world.Player.Job = new Job(JobKind.Employee, 1000000m, 1) { CompanyId = company.Id };

            new Simulation.WeekCycle().Register(new CompanySystem(Content)).AdvanceWeeks(world, 40 * GameDate.WeeksPerYear, out _);

            Assert.True(company.IsOpen);
            Assert.Equal("empresa.tamano.grande", company.SizeId);
        }

        [Fact]
        public void LaBolsaYLaCuentaEnLaCorredora_SeGuardanYSeCargan()
        {
            LifeSession session = Investor();
            World world = session.World;
            StockMarketRules.Buy(world, Content, world.Player, Nacional, 500);
            StockMarketRules.Sell(world, Content, world.Player, Nacional, 100);
            StockMarket market = world.StockMarketOf("pais.chile")!;
            StockMarketRules.SimulateWeek(market, Chile, "economia.ciclo.normal", 0.03, new GameRandom(1));
            StockMarketRules.ManagerFor(world, Content, world.CompanyById(market.Quote(Nacional)!.CompanyId)!);

            LifeSession loaded = LifeSession.Load(Content, session.SaveToText());
            StockMarket after = loaded.World.StockMarketOf("pais.chile")!;
            Assert.Equal(market.Index, after.Index);
            Assert.Equal(market.IndexWeeks, after.IndexWeeks);
            Assert.Equal(market.IndexDays, after.IndexDays);
            Assert.Equal(market.Quote(Nacional)!.DayCloses, after.Quote(Nacional)!.DayCloses);
            Assert.Equal(market.Quote(Nacional)!.WeekCloses, after.Quote(Nacional)!.WeekCloses);
            Assert.Equal(market.Quote(Nacional)!.GeneralManagerId, after.Quote(Nacional)!.GeneralManagerId);
            Character player = loaded.World.Player;
            Assert.Equal(400, player.Portfolio!.Holding(Nacional)!.Units);
            Assert.Equal(world.Player.Portfolio!.Holding(Nacional)!.Cost, player.Portfolio.Holding(Nacional)!.Cost);
            Assert.Equal(world.Player.Portfolio.Trades.Select(t => t.Kind), player.Portfolio.Trades.Select(t => t.Kind));
            Assert.Equal(world.Player.IncomeOf(world.Date.Year)!.StockGains, player.IncomeOf(world.Date.Year)!.StockGains);
        }
    }
}
