using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>Comprar casa, parte 1a (D7b): los avisos de venta de Mi Techo, el dividendo y lo que piden los bancos.</summary>
    public class PurchaseTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>
        /// Una vida en Chile a los 30 años, con celular, un trabajo con contrato de ese tiempo, ese
        /// sueldo líquido y esa plata en la cuenta.
        /// </summary>
        private static LifeSession Adult(decimal net = 2500000m, int monthsInJob = 24, decimal money = 30000000m, string country = "pais.chile", ulong seed = 7)
        {
            var session = new LifeSession(Content, seed, country);
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new Simulation.WeekCycle().AdvanceWeeks(world, (30 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Character player = world.Player;
            Run(world, "jugador.dar_celular()");
            session.DownloadApp("app.mi_techo");
            player.Money = money;
            player.Job = new Job(JobKind.Employee, net, 1) { MonthsInJob = monthsInJob };
            player.LastPayslip = new Payslip(world.Date, JobKind.Employee, net, new List<PayslipLine>(), net);
            return session;
        }

        private static void Run(World world, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(world, Content, world.Player, null, readOnly: false));

        private static PurchaseTermsDefinition Chile => Content.GetCountry("pais.chile").Economy!.Housing!.Purchase!;

        [Fact]
        public void Avisos_SonLosMismosEnElMes_YCambianElMesSiguiente()
        {
            LifeSession session = Adult();
            World world = session.World;
            Character player = world.Player;

            IReadOnlyList<SaleListing> first = PurchaseRules.Listings(world, Content, player, "comuna.maipu");
            IReadOnlyList<SaleListing> again = PurchaseRules.Listings(world, Content, player, "comuna.maipu");
            new Simulation.WeekCycle().AdvanceWeeks(world, 5, out _);
            IReadOnlyList<SaleListing> next = PurchaseRules.Listings(world, Content, player, "comuna.maipu");

            Assert.Equal(3 * Chile.ListingsPerType, first.Count);
            Assert.Equal(first.Select(l => l.Id + l.UnitPrice), again.Select(l => l.Id + l.UnitPrice));
            Assert.DoesNotContain(next, l => first.Any(f => f.Id == l.Id));
        }

        [Fact]
        public void CadaAviso_TienePrecioCercaDelTipicoDeLaComuna_EnUFRedondas()
        {
            LifeSession session = Adult();
            Character player = session.World.Player;
            foreach (CommuneDefinition commune in PurchaseRules.Communes(Content, player))
            {
                foreach (SaleListing listing in PurchaseRules.Listings(session.World, Content, player, commune.Id))
                {
                    decimal typical = commune.SalePriceOf(listing.TypeId)!.Value;
                    Assert.InRange(listing.UnitPrice, typical * (decimal)(1 - Chile.PriceSpread) - 10, typical * (decimal)(1 + Chile.PriceSpread) + 10);
                    Assert.Equal(0, listing.UnitPrice % 10);
                }
            }
        }

        [Fact]
        public void LasCuatroComunasDeSantiago_VendenSusViviendas_MenosLaPieza()
        {
            CountryDefinition chile = Content.GetCountry("pais.chile");
            HousingDefinition housing = chile.Economy!.Housing!;
            foreach (CommuneDefinition commune in chile.Cities.SelectMany(c => c.Communes).Where(c => c.Class != null))
            {
                foreach (string typeId in commune.Rents.Keys.Where(k => housing.Type(k)!.Listed))
                {
                    bool room = housing.Type(typeId)!.FormId == "vivienda.pieza";
                    Assert.True(room == (commune.SalePriceOf(typeId) == null), $"{commune.Id} {typeId}");
                }
            }
        }

        [Fact]
        public void Dividendo_DeUnDeptoDe2800UF_ConPieDe20PorCientoA25Anos_EsCercaDe12_9UF()
        {
            // El ejemplo de los bocetos: UF 2.800, pie 20 %, se prestan UF 2.240 al 4,1 % a 25 años:
            // la cuota es cerca de UF 11,95, más unos UF 0,9 de seguros.
            LifeSession session = Adult();
            var listing = new SaleListing("venta.prueba", "comuna.maipu", "vivienda.depto_dos_dormitorios", 2800, 0, 4);

            PurchaseQuote quote = PurchaseRules.Quote(session.World, Content, session.World.Player, listing, 0.2, 25);

            Assert.Equal(560m, quote.UnitDownPayment);
            Assert.Equal(2240m, quote.UnitLoan);
            Assert.InRange(quote.UnitPayment, 12.7m, 13.0m);
            Assert.Equal(Math.Round(quote.UnitPayment * quote.UnitValue), quote.Payment);
        }

        [Fact]
        public void MasPieOMasAnos_BajanElDividendo()
        {
            LifeSession session = Adult();
            var listing = new SaleListing("venta.prueba", "comuna.maipu", "vivienda.depto_dos_dormitorios", 2800, 0, 4);
            Character player = session.World.Player;

            decimal basePayment = PurchaseRules.Quote(session.World, Content, player, listing, 0.2, 25).Payment;

            Assert.True(PurchaseRules.Quote(session.World, Content, player, listing, 0.3, 25).Payment < basePayment);
            Assert.True(PurchaseRules.Quote(session.World, Content, player, listing, 0.2, 30).Payment < basePayment);
            Assert.Throws<ArgumentOutOfRangeException>(() => PurchaseRules.Quote(session.World, Content, player, listing, 0.1, 25));
            Assert.Throws<ArgumentException>(() => PurchaseRules.Quote(session.World, Content, player, listing, 0.2, 7));
        }

        [Fact]
        public void LaUF_SubeConLaInflacion_YElPrecioEnUFSeQueda()
        {
            LifeSession session = Adult();
            World world = session.World;
            Character player = world.Player;
            double index = world.EconomyOf("pais.chile")!.PriceIndex;

            Assert.Equal(PayrollCalculator.ToToday(Chile.UnitValue, index), PurchaseRules.UnitValue(world, Content, player));

            var listing = new SaleListing("venta.prueba", "comuna.maipu", "vivienda.depto_dos_dormitorios", 2800, 0, 4);
            decimal before = PurchaseRules.ListingQuote(world, Content, player, listing).Price;
            new Simulation.WeekCycle().Register(new EconomySystem(Content)).AdvanceWeeks(world, 2 * GameDate.WeeksPerYear, out _);
            PurchaseQuote after = PurchaseRules.ListingQuote(world, Content, player, listing);

            Assert.Equal(2800m, after.UnitPrice);
            Assert.True(after.Price > before);
        }

        [Fact]
        public void ConPieSueldoYAntiguedad_CumpleTodo()
        {
            LifeSession session = Adult(net: 2500000m, monthsInJob: 24, money: 30000000m);
            var listing = new SaleListing("venta.prueba", "comuna.maipu", "vivienda.depto_dos_dormitorios", 2400, 0, 4);
            Character player = session.World.Player;

            PurchaseQuote quote = PurchaseRules.ListingQuote(session.World, Content, player, listing);

            Assert.All(PurchaseRules.Check(Content, player, quote), c => Assert.True(c.Value, c.Key.ToString()));
        }

        [Fact]
        public void SinPie_ConPocoSueldo_OConPocoTiempoEnLaPega_NoCumple()
        {
            var listing = new SaleListing("venta.prueba", "comuna.maipu", "vivienda.depto_dos_dormitorios", 2400, 0, 4);

            LifeSession poor = Adult(money: 1000000m);
            // Sin el sistema de economía el índice de precios no avanza: el dividendo es en dinero de ese año.
            LifeSession lowPay = Adult(net: 300000m);
            LifeSession newJob = Adult(monthsInJob: 7);

            Assert.False(Met(poor, listing, PurchaseRules.Requirement.DownPayment));
            Assert.False(Met(lowPay, listing, PurchaseRules.Requirement.Income));
            Assert.False(Met(newJob, listing, PurchaseRules.Requirement.Seniority));
            Assert.True(Met(newJob, listing, PurchaseRules.Requirement.Income));
        }

        [Fact]
        public void ElPie_CuentaLoQueLlevasEnTusMetasDeAhorro()
        {
            LifeSession session = Adult(money: 0m);
            World world = session.World;
            Character player = world.Player;
            Run(world, "jugador.abrir_cuenta('banco.chile.nacional')");
            player.Money = 5000000m;
            Assert.Equal(SavingsRules.Refusal.None, SavingsRules.Open(world, Content, player, "meta.pie_casa", "ahorro.chile.cuenta", 0, out SavingsGoal? goal));
            Assert.Equal(SavingsRules.Refusal.None, SavingsRules.Deposit(world, Content, player, goal!.Id, 3000000m));

            Assert.Equal(2000000m, player.Money);
            Assert.Equal(5000000m, PurchaseRules.Savings(player));
        }

        [Fact]
        public void TrabajoInformal_NoCuentaComoAntiguedadParaElBanco()
        {
            LifeSession session = Adult();
            Character player = session.World.Player;
            player.Job = new Job(JobKind.Informal, 2500000m, 1) { MonthsInJob = 60 };

            Assert.False(PurchaseRules.HasSeniority(Content, player));
        }

        [Fact]
        public void MiTecho_SeBajaDesdeLos18_ConLosAvisosDeTuComuna()
        {
            LifeSession session = Adult();
            var presenter = new LifePresenter(session);

            Assert.Contains(presenter.Phone().Apps, a => a.AppId == "app.mi_techo" && a.Name == "Mi Techo");
            HomeMarketView market = presenter.HomeMarket()!;
            Assert.Equal("Mi Techo", market.Name);
            Assert.Equal(4, market.Communes.Count);
            Assert.NotEmpty(market.Listings);
            Assert.All(market.Listings, l => Assert.StartsWith("UF ", l.PriceLabel));
            Assert.All(market.Listings, l => Assert.True(l.FitLabel.StartsWith("✓", StringComparison.Ordinal) || l.FitLabel.StartsWith("✗", StringComparison.Ordinal)));

            HomeMarketView lasCondes = presenter.HomeMarket("comuna.las_condes")!;
            Assert.Equal("comuna.las_condes", lasCondes.CommuneId);
            Assert.Single(lasCondes.Communes, c => c.Chosen);
        }

        [Fact]
        public void MiTecho_NoEstaSinCelular_NiAntesDeLos18()
        {
            var session = new LifeSession(Content, 7, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new Simulation.WeekCycle().AdvanceWeeks(world, (16 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Run(world, "jugador.dar_celular()");

            Assert.Null(new LifePresenter(session).HomeMarket());
            Assert.DoesNotContain(new LifePresenter(session).Phone().Apps, a => a.AppId == "app.mi_techo");
        }

        [Fact]
        public void AvisoAbierto_MuestraLasCuentasYLoQuePiden()
        {
            LifeSession session = Adult();
            var presenter = new LifePresenter(session);
            HomeSaleRowView row = presenter.HomeMarket("comuna.maipu")!.Listings[0];

            HomeSaleDetailView detail = presenter.HomeSale(row.Id)!;

            Assert.Equal(row.PriceLabel, detail.PriceLabel);
            Assert.Equal(5, detail.Lines.Count);
            Assert.Equal(3, detail.Requirements.Count);
            Assert.Contains("Maipú", detail.Title, StringComparison.Ordinal);
            Assert.Null(presenter.HomeSale("venta.no_existe"));
        }

        [Fact]
        public void Argentina_VendeCasasEnMudate_EnDolares()
        {
            LifeSession session = Adult(country: "pais.argentina");

            HomeMarketView? market = new LifePresenter(session).HomeMarket();
            Assert.NotNull(market);
            Assert.Equal("mudate", market!.Brand);
        }

        [Fact]
        public void Ventas_DeUnaViviendaQueNoSeArriendaEnLaComuna_EsUnError()
        {
            HousingDefinition housing = Content.GetCountry("pais.chile").Economy!.Housing!;
            CommuneDefinition maipu = Content.GetCountry("pais.chile").Cities.SelectMany(c => c.Communes).First(c => c.Id == "comuna.maipu");

            Assert.NotNull(housing.Purchase);
            Assert.Null(maipu.SalePriceOf("vivienda.casa_piscina"));
            Assert.Null(maipu.SalePriceOf("vivienda.pieza"));
        }

        private static bool Met(LifeSession session, SaleListing listing, PurchaseRules.Requirement requirement)
        {
            Character player = session.World.Player;
            PurchaseQuote quote = PurchaseRules.ListingQuote(session.World, Content, player, listing);
            return PurchaseRules.Check(Content, player, quote).First(c => c.Key == requirement).Value;
        }
    }
}
