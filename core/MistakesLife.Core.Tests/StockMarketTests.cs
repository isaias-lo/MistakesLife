using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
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
            double firstDay = (market.IndexDays[market.IndexDays.Count - StockMarket.DaysPerWeek] / before) - 1;

            // 16-03-2020: la bolsa de Santiago cayó más de 14 % en un día. Más o menos el ruido de un día.
            Assert.InRange(firstDay, -0.22, -0.07);

            // Se guardan los días de un mes de bolsa (para el gráfico del mes), no más.
            Assert.Equal(2 * StockMarket.DaysPerWeek, market.IndexDays.Count);
            for (int week = 0; week < 6; week++)
            {
                StockMarketRules.SimulateWeek(market, Chile, "economia.ciclo.normal", 0.03, random);
            }

            Assert.Equal(StockQuote.KeptDays, market.IndexDays.Count);
            Assert.All(market.Quotes.Values, q => Assert.Equal(StockQuote.KeptDays, q.DayCloses.Count));
            Assert.Equal(8, market.IndexWeeks.Count);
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

        // ─── Parte 2: lo que muestra la app en el celular ───

        /// <summary>El inversionista con celular y unas semanas de bolsa.</summary>
        private static LifeSession WithApp()
        {
            LifeSession session = Investor();
            Character player = session.World.Player;
            if (player.Phone == null)
            {
                PhoneRules.GivePhone(session.World, Content, player);
            }

            // Vitrina (parte 2): Mercado se baja; tu vida te la sugiere con cuenta y 18 años.
            Assert.Contains(AppStoreRules.Suggestions(session.World, Content, player), s => s.AppId == StockMarketRules.AppId);
            session.DownloadApp(StockMarketRules.AppId);
            Play(session, 3);
            player.Money = 5000000m;
            return session;
        }

        [Fact]
        public void Mercado_SeBajaDeVitrinaDesdeLos18()
        {
            LifeSession session = WithApp();
            var presenter = new LifePresenter(session);
            Assert.Contains(presenter.Phone().Apps, a => a.AppId == StockMarketRules.AppId);
            Assert.NotNull(presenter.Mercado());

            var young = new LifeSession(Content, 5, "pais.chile");
            new Simulation.WeekCycle().AdvanceWeeks(young.World, 16 * GameDate.WeeksPerYear, out _);
            PhoneRules.GivePhone(young.World, Content, young.World.Player);
            young.World.Player.Phone!.Install(StockMarketRules.AppId);
            Assert.DoesNotContain(new LifePresenter(young).Phone().Apps, a => a.AppId == StockMarketRules.AppId);
            Assert.Null(new LifePresenter(young).Mercado());
        }

        [Fact]
        public void Mercado_MuestraElIndiceConSemanaMesYAnio_YLosRubros_ConFlechaYPalabra()
        {
            LifeSession session = WithApp();
            MercadoView view = new LifePresenter(session).Mercado()!;

            Assert.EndsWith("puntos", view.IndexLabel);
            // Tres gráficos de línea para elegir: semana (el viernes pasado y los cinco días), mes y año.
            Assert.Equal(new[] { "Semana", "Mes", "Año" }, view.IndexCharts.Select(c => c.Name));
            Assert.Equal(1 + StockMarket.DaysPerWeek, view.IndexCharts[0].Values.Count);
            Assert.InRange(view.IndexCharts[1].Values.Count, 1 + StockMarket.DaysPerWeek, StockQuote.KeptDays);
            Assert.Equal(session.World.StockMarketOf("pais.chile")!.IndexWeeks.Count, view.IndexCharts[2].Values.Count);
            foreach (MercadoChartView chart in view.IndexCharts)
            {
                Assert.Matches("(sube|baja|igual)$", chart.Change.Label);
                Assert.StartsWith("Máx. ", chart.RangeLabel);
                Assert.Equal(chart.Values[chart.Values.Count - 1], session.World.StockMarketOf("pais.chile")!.Index, 6);
            }

            Assert.Equal(7, view.Sectors.Count);
            Assert.Equal(18, view.Sectors.Sum(s => s.Rows.Count));
            Assert.True(view.CanTrade);

            // Nunca solo el color: la flecha y la palabra van en el texto.
            foreach (MercadoRowView row in view.Sectors.SelectMany(s => s.Rows))
            {
                string word = row.Week.Sign > 0 ? "▲" : row.Week.Sign < 0 ? "▼" : "=";
                Assert.StartsWith(word, row.Week.Label);
                Assert.Matches("(sube|baja|igual)$", row.Week.Label);
                Assert.StartsWith("$", row.PriceLabel);
                Assert.DoesNotContain("ui.", row.Name + row.Sector);
            }

            Assert.All(view.Risers, r => Assert.True(r.Week.Sign > 0));
            Assert.All(view.Fallers, r => Assert.True(r.Week.Sign < 0));
            Assert.True(view.Risers.Count <= LifePresenter.MercadoMovers);
        }

        [Fact]
        public void LaFichaDeUnaEmpresa_MuestraASuGerente_YATuGenteQueTrabajaAhi_YSiEsTuPega()
        {
            LifeSession session = WithApp();
            World world = session.World;
            Character player = world.Player;
            Company bank = world.CompanyById(world.StockMarketOf("pais.chile")!.Quote(Nacional)!.CompanyId)!;
            Character mother = world.GetCharacter(player.MotherId!.Value);
            if (!mother.IsAlive)
            {
                return;
            }

            mother.Job = new Job(JobKind.Employee, 900000m, 1) { CompanyId = bank.Id };
            player.Job = new Job(JobKind.Employee, 900000m, 1) { CompanyId = bank.Id };
            var presenter = new LifePresenter(session);

            MercadoCardView card = presenter.MercadoCard(Nacional)!;
            Assert.Equal("Banco Nacional", card.Row.Name);
            Assert.True(card.Row.YourJob);
            Assert.NotNull(card.Manager);
            Assert.Matches("^Gerent[ea] general$", card.Manager!.Role);
            Assert.Equal(StockMarketRules.ManagerOf(world, bank)!.Id, card.Manager.PersonId);
            MercadoPersonView mom = Assert.Single(card.People);
            Assert.Equal(mother.Id, mom.PersonId);
            Assert.Equal("Mamá · trabaja aquí", mom.Role);
            Assert.Contains("%", card.DividendLabel);
            Assert.Contains("mayo", card.DividendLabel);
            Assert.StartsWith("Aquí trabaja gente de:", card.HiresLabel);
            Assert.True(card.MaxUnits > 0);
            Assert.Equal("acciones", card.UnitWord);

            // Un fondo no tiene gerente ni reparte.
            MercadoCardView fund = presenter.MercadoCard("fondo.chile.acciones_mundo")!;
            Assert.Null(fund.Manager);
            Assert.Equal(string.Empty, fund.DividendLabel);
            Assert.Equal("cuotas", fund.UnitWord);
        }

        [Fact]
        public void ComprarYVenderDesdeLaApp_MuestraElDetalleAntesDeConfirmar_YQuedaEnLoTuyo()
        {
            LifeSession session = WithApp();
            World world = session.World;
            Character player = world.Player;
            var presenter = new LifePresenter(session);

            MercadoQuoteView quote = presenter.MercadoQuote(Nacional, 1000, buying: true)!;
            Assert.True(quote.Possible);
            Assert.Contains("comisión de 0,5 % más IVA de 19 %", quote.FeesLabel);
            Assert.False(presenter.MercadoQuote(Nacional, 100000000, buying: true)!.Possible);
            Assert.Equal("No te alcanza con lo que tienes en tu cuenta.", presenter.MercadoQuote(Nacional, 100000000, buying: true)!.Problem);

            decimal before = player.Money;
            BankAnswerView bought = presenter.BuyStock(Nacional, 1000);
            Assert.True(bought.Opened);
            Assert.Equal("Compraste Banco Nacional", bought.Title);
            Assert.True(player.Money < before);

            MercadoView view = presenter.Mercado()!;
            MercadoHoldingView holding = Assert.Single(view.Holdings);
            Assert.Equal("1.000 acciones", holding.UnitsLabel);
            Assert.StartsWith("−", holding.GainLabel);
            Assert.Equal("Compraste Banco Nacional", view.Trades[0].Title);

            world.StockMarketOf("pais.chile")!.Quote(Nacional)!.Price *= 1.5m;
            MercadoQuoteView selling = presenter.MercadoQuote(Nacional, 1000, buying: false)!;
            Assert.StartsWith("Ganas $", selling.GainLabel);
            Assert.StartsWith("En la declaración de abril pagarás el 10 %", selling.TaxLabel);
            Assert.False(presenter.MercadoQuote(Nacional, 1001, buying: false)!.Possible);

            BankAnswerView sold = presenter.SellStock(Nacional, 1000);
            Assert.True(sold.Opened);
            view = presenter.Mercado()!;
            Assert.Empty(view.Holdings);
            Assert.StartsWith("Este año llevas $", view.TaxNote);
            Assert.Equal("Vendiste Banco Nacional", view.Trades[0].Title);
        }

        [Fact]
        public void SinCuentaEnElBanco_LaAppSeVe_PeroNoDejaComprar()
        {
            LifeSession session = WithApp();
            session.World.Player.Account = null;
            var presenter = new LifePresenter(session);

            MercadoView view = presenter.Mercado()!;
            Assert.False(view.CanTrade);
            Assert.StartsWith("Para comprar necesitas una cuenta en el banco", view.BlockedNote);
            Assert.False(presenter.BuyStock(Nacional, 1).Opened);
            Assert.Equal(0, presenter.MercadoCard(Nacional)!.MaxUnits);
        }

        [Fact]
        public void TodoLoQueSeTransaYCadaRubro_TieneUnIconoConSuImagen()
        {
            string icons = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(RepoPacks.Directory)!,
                "unity", "Assets", "MistakesLife", "Resources", "Iconos");
            var used = Chile.Instruments.Select(i => (i.Id, i.Icon)).Concat(Chile.Sectors.Select(r => (r.Id, r.Icon))).ToList();
            foreach ((string id, string? icon) in used)
            {
                Assert.False(string.IsNullOrEmpty(icon), id + " no tiene \"icono\".");
                var codes = new List<string>();
                for (int i = 0; i < icon!.Length; i += char.IsSurrogatePair(icon, i) ? 2 : 1)
                {
                    int code = char.ConvertToUtf32(icon, i);
                    if (code != 0xFE0F)
                    {
                        codes.Add(code.ToString("x"));
                    }
                }

                string file = string.Join("-", codes);
                Assert.True(System.IO.File.Exists(System.IO.Path.Combine(icons, file + ".png")), $"Falta la imagen Resources/Iconos/{file}.png del ícono de {id}.");
            }
        }

        [Fact]
        public void Mercado_DiceCuantasTienesYParaCuantasTeAlcanza_ConPalabras()
        {
            LifeSession session = WithApp();
            var presenter = new LifePresenter(session);

            MercadoCardView before = presenter.MercadoCard(Nacional)!;
            Assert.True(before.MaxUnits > 0);
            Assert.StartsWith("Te alcanza para ", before.MaxUnitsLabel);
            Assert.EndsWith(" acciones", before.MaxUnitsLabel);
            Assert.Equal(string.Empty, before.Row.UnitsLabel);

            Assert.Equal("1 acción", presenter.MercadoQuote(Nacional, 1, buying: true)!.UnitsLabel);
            Assert.Equal("2 acciones", presenter.MercadoQuote(Nacional, 2, buying: true)!.UnitsLabel);
            Assert.True(presenter.BuyStock(Nacional, 1200).Opened);

            Assert.Equal("Tienes 1.200 acciones", presenter.MercadoCard(Nacional)!.Row.UnitsLabel);
            MercadoQuoteView selling = presenter.MercadoQuote(Nacional, 1200, buying: false)!;
            Assert.True(selling.Possible);
            Assert.False(selling.Gains);
            Assert.StartsWith("Pierdes ", selling.GainLabel);
        }

        // ─── Parte 3a: órdenes con precio límite ───

        /// <summary>Cierra los cinco días de una semana de bolsa con esos precios.</summary>
        private static void Week(StockMarket market, string instrumentId, params decimal[] closes)
        {
            foreach (decimal close in closes)
            {
                market.Quote(instrumentId)!.Close(close);
            }
        }

        [Fact]
        public void OrdenDeCompraConPrecioLimite_SeCumpleElPrimerDiaQueElPrecioBaja_AlPrecioDeEseCierre_ConCorreo()
        {
            LifeSession session = Investor();
            World world = session.World;
            Character player = world.Player;
            StockMarket market = StockMarketRules.Ensure(world, Content, "pais.chile")!;
            decimal before = player.Money;

            Assert.Equal(StockMarketRules.Refusal.None, StockMarketRules.PlaceOrder(world, Content, player, StockTradeKind.Buy, Nacional, 100, 100m));
            Assert.Equal(before, player.Money);
            Assert.Single(player.Portfolio!.Orders);

            Week(market, Nacional, 104m, 101m, 99.5m, 98m, 103m);
            StockMarketRules.FillOrders(world, market, Chile);

            Assert.Empty(player.Portfolio.Orders);
            Assert.Equal(100, player.Portfolio.Holding(Nacional)!.Units);
            Assert.Equal(99.5m, player.Portfolio.Trades.Last().Price);
            decimal fees = StockMarketRules.Fees(Chile, 9950m);
            Assert.Equal(before - 9950m - fees, player.Money);
            Assert.Contains(StockMarketRules.OrderFilledJournal, world.Journal.Where(j => j.CharacterId == player.Id).Select(j => j.TextKey));
            MailSystem.Deliver(world, Content);
            Assert.Contains(player.Mail!.Messages, m => m.MailId == "correo.chile.bolsa.orden_cumplida");
        }

        [Fact]
        public void OrdenDeVentaConPrecioLimite_EsperaHastaQueSube_YNoSePuedeComprometerDosVecesLasMismasAcciones()
        {
            LifeSession session = Investor();
            World world = session.World;
            Character player = world.Player;
            StockMarket market = StockMarketRules.Ensure(world, Content, "pais.chile")!;
            StockMarketRules.Buy(world, Content, player, Nacional, 300);
            decimal price = market.Quote(Nacional)!.Price;
            decimal limit = StockMarketRules.LimitPrice(price, 10);

            Assert.Equal(StockMarketRules.Refusal.None, StockMarketRules.PlaceOrder(world, Content, player, StockTradeKind.Sell, Nacional, 200, limit));
            Assert.Equal(StockMarketRules.Refusal.NotEnough, StockMarketRules.PlaceOrder(world, Content, player, StockTradeKind.Sell, Nacional, 101, limit));

            Week(market, Nacional, price, price, price, price, price);
            StockMarketRules.FillOrders(world, market, Chile);
            Assert.Single(player.Portfolio!.Orders);
            Assert.Equal(300, player.Portfolio.Holding(Nacional)!.Units);

            Week(market, Nacional, price, limit + 1m, price, price, price);
            StockMarketRules.FillOrders(world, market, Chile);
            Assert.Empty(player.Portfolio.Orders);
            Assert.Equal(100, player.Portfolio.Holding(Nacional)!.Units);
            Assert.Equal(limit + 1m, player.Portfolio.Trades.Last().Price);
            Assert.Equal(StockTradeKind.Sell, player.Portfolio.Trades.Last().Kind);
        }

        [Fact]
        public void OrdenQueNoLlegaASuPrecio_VenceEnCuatroSemanas_SinCobrar_Y_SinPlataSeAnula()
        {
            LifeSession session = Investor();
            World world = session.World;
            Character player = world.Player;
            StockMarket market = StockMarketRules.Ensure(world, Content, "pais.chile")!;
            decimal price = market.Quote(Nacional)!.Price;
            StockMarketRules.PlaceOrder(world, Content, player, StockTradeKind.Buy, Nacional, 10, price / 2);
            StockMarketRules.PlaceOrder(world, Content, player, StockTradeKind.Buy, Nacional, 1000, price);
            player.Money = 100m;

            Week(market, Nacional, price, price, price, price, price);
            StockMarketRules.FillOrders(world, market, Chile);
            Assert.Single(player.Portfolio!.Orders);
            Assert.Equal(100m, player.Money);
            Assert.Contains(StockMarketRules.OrderVoidJournal, world.Journal.Where(j => j.CharacterId == player.Id).Select(j => j.TextKey));

            new Simulation.WeekCycle().AdvanceWeeks(world, Chile.OrderWeeks, out _);
            StockMarketRules.FillOrders(world, market, Chile);
            Assert.Empty(player.Portfolio.Orders);
            Assert.Null(player.Portfolio.Holding(Nacional));
            Assert.Contains(StockMarketRules.OrderExpiredJournal, world.Journal.Where(j => j.CharacterId == player.Id).Select(j => j.TextKey));
        }

        [Fact]
        public void LasOrdenesConPrecioLimite_SeGuardanYSeCargan()
        {
            LifeSession session = Investor();
            World world = session.World;
            StockMarketRules.Ensure(world, Content, "pais.chile");
            StockMarketRules.PlaceOrder(world, Content, world.Player, StockTradeKind.Buy, Nacional, 50, 90.5m);

            Character player = LifeSession.Load(Content, session.SaveToText()).World.Player;
            StockOrder order = Assert.Single(player.Portfolio!.Orders);
            Assert.Equal(StockTradeKind.Buy, order.Kind);
            Assert.Equal(Nacional, order.InstrumentId);
            Assert.Equal(50, order.Units);
            Assert.Equal(90.5m, order.LimitPrice);
            Assert.Equal(world.Date, order.Placed);
        }

        [Fact]
        public void DesdeLaApp_SeDejaUnaOrdenConPrecioLimite_SeVeEnLoTuyo_YSePuedeRetirar()
        {
            LifeSession session = WithApp();
            Character player = session.World.Player;
            var presenter = new LifePresenter(session);
            decimal price = session.World.StockMarketOf("pais.chile")!.Quote(Nacional)!.Price;

            MercadoQuoteView quote = presenter.MercadoQuote(Nacional, 100, buying: true, limitSteps: -5)!;
            Assert.True(quote.Limit);
            Assert.True(quote.Possible);
            Assert.Equal("5 % bajo el precio de hoy", quote.LimitLabel);
            Assert.StartsWith("Se compra solo si el precio baja a $", quote.LimitNote);
            Assert.False(presenter.MercadoQuote(Nacional, 100, buying: true)!.Limit);

            decimal before = player.Money;
            BankAnswerView placed = presenter.PlaceStockOrder(Nacional, 100, buying: true, limitSteps: -5);
            Assert.True(placed.Opened);
            Assert.Equal(before, player.Money);
            Assert.Equal(StockMarketRules.LimitPrice(price, -5), player.Portfolio!.Orders[0].LimitPrice);

            MercadoOrderView order = Assert.Single(presenter.Mercado()!.Orders);
            Assert.Equal("Comprar 100 acciones de Banco Nacional", order.Title);
            Assert.StartsWith("Si baja a $", order.Detail);
            Assert.StartsWith("Vence en ", order.Expires);
            Assert.Contains("si no llega en un mes", quote.LimitNote);

            Assert.True(presenter.CancelStockOrder(order.Index).Opened);
            Assert.Empty(presenter.Mercado()!.Orders);
        }

        // ─── Parte 3b: hechos de las empresas, con su marca en el gráfico ───

        /// <summary>Una bolsa de Chile suelta (sin partida), con sus precios iniciales.</summary>
        private static StockMarket LooseMarket()
        {
            var market = new StockMarket("pais.chile", 1000);
            foreach (StockInstrumentDefinition instrument in Chile.Instruments)
            {
                market.Add(new StockQuote(instrument.Id, instrument.InitialPrice));
            }

            return market;
        }

        [Fact]
        public void UnHecho_MueveElPrecioDeLaEmpresaEseDia_YQuedaAnotadoConLoQueCambio()
        {
            var sure = new StockMarketDefinition
            {
                Phases = Chile.Phases,
                Instruments = Chile.Instruments,
                Events = { new StockEventDefinition { Id = "bolsa.hecho.prueba", Probability = 1, MinEffect = 0.1, MaxEffect = 0.1 } },
            };
            StockMarket with = LooseMarket();
            StockMarket without = LooseMarket();
            GameDate date = new GameDate(30);

            // Los hechos se deciden una semana antes (y quienes trabajan ahí ya lo saben).
            StockMarketRules.SimulateWeek(with, sure, "economia.ciclo.normal", 0.03, new GameRandom(6), date.AddWeeks(-1));
            StockMarketRules.SimulateWeek(without, Chile, "economia.ciclo.normal", 0.03, new GameRandom(6));
            Assert.Empty(with.Events);
            Assert.Equal(Chile.Instruments.Count(i => i.IsShare), with.Upcoming.Count);
            Assert.All(with.Upcoming, u => Assert.Equal(date, u.Date));

            StockMarketRules.SimulateWeek(with, sure, "economia.ciclo.normal", 0.03, new GameRandom(7), date);
            StockMarketRules.SimulateWeek(without, Chile, "economia.ciclo.normal", 0.03, new GameRandom(7));

            Assert.Equal(Chile.Instruments.Count(i => i.IsShare), with.Events.Count);
            Assert.DoesNotContain(with.Events, e => !Chile.Instrument(e.InstrumentId)!.IsShare);
            StockMarketEvent first = with.Events[0];
            Assert.Equal(date, first.Date);
            double ratio = (double)(with.Quote(first.InstrumentId)!.Price / without.Quote(first.InstrumentId)!.Price);
            Assert.InRange(ratio, 1.09, 1.11);
            Assert.Equal((double)without.Quote("dolar.chile")!.Price, (double)with.Quote("dolar.chile")!.Price);
            Assert.Equal(10, with.DaysClosed);
        }

        [Fact]
        public void LosResultadosSalenSoloEnLasSemanasDeEntregarlosALaCmf_YEnUnAnoHayVariosHechos()
        {
            StockMarket market = LooseMarket();
            var random = new GameRandom(3);
            for (int week = 0; week < 2 * GameDate.WeeksPerYear; week++)
            {
                StockMarketRules.SimulateWeek(market, Chile, "economia.ciclo.normal", 0.03, random.Fork("semana." + week), new GameDate(week));
            }

            StockEventDefinition results = Chile.Events.First(e => e.Id == "bolsa.hecho.resultados_buenos");
            Assert.True(market.Events.Count >= 10, $"hubo {market.Events.Count} hechos en el último año");
            Assert.All(market.Events.Where(e => e.EventId.StartsWith("bolsa.hecho.resultados", System.StringComparison.Ordinal)),
                e => Assert.Contains(e.Date.WeekOfYear, results.Weeks));
            Assert.All(market.Events, e => Assert.True(market.DaysClosed - e.Day <= StockQuote.KeptWeeks * StockMarket.DaysPerWeek));
        }

        [Fact]
        public void AQuienTieneAcciones_LeEscribeLaCorredora_CuandoSuEmpresaInformaUnHecho()
        {
            LifeSession session = Investor();
            World world = session.World;
            Character player = world.Player;
            StockMarket market = StockMarketRules.Ensure(world, Content, "pais.chile")!;
            StockMarketRules.Buy(world, Content, player, Nacional, 100);

            market.AddEvent(new StockMarketEvent(world.Date, market.DaysClosed, "accion.chile.minera_atacama", "bolsa.hecho.huelga", -0.02));
            StockMarketRules.ReportEvents(world, market, world.Date);
            Assert.DoesNotContain(StockMarketRules.EventJournal, world.Journal.Where(j => j.CharacterId == player.Id).Select(j => j.TextKey));

            market.AddEvent(new StockMarketEvent(world.Date, market.DaysClosed, Nacional, "bolsa.hecho.resultados_buenos", 0.04));
            StockMarketRules.ReportEvents(world, market, world.Date);
            Assert.Contains(StockMarketRules.EventJournal, world.Journal.Where(j => j.CharacterId == player.Id).Select(j => j.TextKey));
            MailSystem.Deliver(world, Content);
            Assert.Contains(player.Mail!.Messages, m => m.MailId == "correo.chile.bolsa.hecho");
        }

        [Fact]
        public void ElDividendoYElCambioDeGerente_TambienQuedanMarcados()
        {
            LifeSession session = Investor();
            World world = session.World;
            StockMarket market = StockMarketRules.Ensure(world, Content, "pais.chile")!;
            StockMarketRules.SimulateWeek(market, Chile, "economia.ciclo.normal", 0.03, new GameRandom(1));

            StockMarketRules.PayDividends(world, market, Chile);
            StockMarketEvent dividend = market.Events.First(e => e.InstrumentId == Nacional && e.EventId == StockMarketRules.DividendEvent);
            Assert.InRange(dividend.Change, -0.06, -0.05);

            Company bank = world.CompanyById(market.Quote(Nacional)!.CompanyId)!;
            Character manager = StockMarketRules.ManagerFor(world, Content, bank)!;
            Assert.DoesNotContain(market.Events, e => e.EventId == StockMarketRules.ManagerEvent);
            manager.Job = null;
            StockMarketRules.EnsureManagers(world, Content, market, Chile);
            Assert.Contains(market.Events, e => e.InstrumentId == Nacional && e.EventId == StockMarketRules.ManagerEvent);
        }

        [Fact]
        public void LaFicha_MarcaLosHechosEnElGrafico_YLosCuentaConPalabrasYNumero()
        {
            LifeSession session = WithApp();
            World world = session.World;
            var presenter = new LifePresenter(session);
            StockMarket market = world.StockMarketOf("pais.chile")!;
            market.AddEvent(new StockMarketEvent(world.Date, market.DaysClosed - 3, Nacional, "bolsa.hecho.huelga", -0.025));

            MercadoCardView card = presenter.MercadoCard(Nacional)!;
            MercadoChartView week = card.Charts[0];
            MercadoChartMarkView mark = Assert.Single(week.Marks);
            Assert.Equal(week.Values.Count - 3, mark.Index);
            Assert.Equal("1", mark.Label);
            MercadoEventView told = Assert.Single(week.Events);
            Assert.Equal("Huelga", told.Title);
            Assert.StartsWith("El sindicato de Banco Nacional votó la huelga", told.News);
            Assert.StartsWith("▼ 2,5 % baja", told.Change.Label);
            Assert.Single(card.Charts[2].Events);
            Assert.All(presenter.Mercado()!.IndexCharts, c => Assert.Empty(c.Marks));
        }

        [Fact]
        public void LosHechosDeLaBolsa_SeGuardanYSeCargan()
        {
            LifeSession session = Investor();
            World world = session.World;
            StockMarket market = StockMarketRules.Ensure(world, Content, "pais.chile")!;
            StockMarketRules.SimulateWeek(market, Chile, "economia.ciclo.normal", 0.03, new GameRandom(1));
            market.AddEvent(new StockMarketEvent(world.Date, market.DaysClosed - 1, Nacional, "bolsa.hecho.contrato", 0.031));

            StockMarket after = LifeSession.Load(Content, session.SaveToText()).World.StockMarketOf("pais.chile")!;
            Assert.Equal(market.DaysClosed, after.DaysClosed);
            StockMarketEvent loaded = Assert.Single(after.Events);
            Assert.Equal("bolsa.hecho.contrato", loaded.EventId);
            Assert.Equal(Nacional, loaded.InstrumentId);
            Assert.Equal(0.031, loaded.Change);
            Assert.Equal(market.DaysClosed - 1, loaded.Day);
            Assert.Equal(world.Date, loaded.Date);
        }

        // ─── Parte 3c: el desplome de la bolsa como momento ───

        [Fact]
        public void AlEntrarEnCrisis_LaBolsaSeDesploma_YQuedaMarcadoEnElIndice()
        {
            StockMarket market = LooseMarket();
            StockMarketRules.SimulateWeek(market, Chile, "economia.ciclo.normal", 0.03, new GameRandom(2), new GameDate(10));
            Assert.DoesNotContain(market.Events, e => e.EventId == StockMarketRules.CrashEvent);

            StockMarketRules.SimulateWeek(market, Chile, "economia.ciclo.crisis", 0.03, new GameRandom(3), new GameDate(11));

            StockMarketEvent crash = Assert.Single(market.Events, e => e.EventId == StockMarketRules.CrashEvent);
            Assert.Equal(StockMarketRules.IndexId, crash.InstrumentId);
            Assert.True(crash.Change < -0.1, $"cayó {crash.Change:P1}");
        }

        /// <summary>El inversionista con algo en la bolsa, el mes en que se desploma.</summary>
        private static (LifeSession Session, StockMarket Market) Crash()
        {
            LifeSession session = Investor();
            World world = session.World;
            StockMarket market = StockMarketRules.Ensure(world, Content, "pais.chile")!;
            StockMarketRules.Buy(world, Content, world.Player, Nacional, 1000);
            market.AddEvent(new StockMarketEvent(world.Date, market.DaysClosed, StockMarketRules.IndexId, StockMarketRules.CrashEvent, -0.14));
            return (session, market);
        }

        [Fact]
        public void ElDesplome_DetieneElTiempoEnTuPieza_SoloSiTienesAlgoEnLaBolsa()
        {
            (LifeSession session, _) = Crash();
            World world = session.World;
            Assert.True(StockMarketRules.CrashedNow(world, world.Player));
            EventDefinition moment = Content.Events.Single(e => e.OnStockCrash);
            Assert.Equal("lugar.pieza", moment.Place);
            Assert.True(moment.KeyDay);

            StockMarketRules.Sell(world, Content, world.Player, Nacional, 1000);
            Assert.False(StockMarketRules.CrashedNow(world, world.Player));
        }

        [Fact]
        public void EnElDesplome_VenderLoVendeTodo_ComprarUsaLaDecimaParteDeTuPlata_YTuParejaTeEscribe()
        {
            (LifeSession session, _) = Crash();
            World world = session.World;
            Character player = world.Player;

            StockMarketRules.ReactToCrash(world, Content, player, StockMarketRules.CrashBuy);
            StockHolding fund = player.Portfolio!.Holding(Chile.IndexFund!)!;
            Assert.True(fund.Cost <= 5000000m * 0.1m && fund.Cost > 5000000m * 0.09m, $"puso {fund.Cost}");
            Assert.Contains("diario.bolsa.desplome.compre", world.Journal.Where(j => j.CharacterId == player.Id).Select(j => j.TextKey));

            StockMarketRules.ReactToCrash(world, Content, player, StockMarketRules.CrashSell);
            Assert.Empty(player.Portfolio.Holdings);
            Assert.Contains("diario.bolsa.desplome.vendi", world.Journal.Where(j => j.CharacterId == player.Id).Select(j => j.TextKey));

            Assert.All(StockMarketRules.CrashJournals, j => Assert.Contains(Content.ChatsForJournal(j), c => c.From == "pareja"));
        }

        [Fact]
        public void SiElPaisEntraEnCrisis_ElMomentoDelDesplomeLlegaEseMes()
        {
            LifeSession session = Investor();
            World world = session.World;
            StockMarket market = StockMarketRules.Ensure(world, Content, "pais.chile")!;
            StockMarketRules.Buy(world, Content, world.Player, Nacional, 1000);
            Play(session, 1);
            while (session.Pending != null)
            {
                session.Choose(session.Pending.AvailableOptions[0]);
            }

            world.EconomyOf("pais.chile")!.PhaseId = "economia.ciclo.crisis";
            session.Advance(1);

            Assert.Contains(market.Events, e => e.EventId == StockMarketRules.CrashEvent);
            Assert.Contains(world.PendingEvents, p => p.CharacterId == world.PlayerId && p.EventId == "evento.chile.bolsa.desplome");
        }
    }
}
