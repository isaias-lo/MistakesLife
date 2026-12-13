using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// La sección Casa (D7b-3a): cuánto vale tu casa con los años (un rango que sigue el índice de precios
    /// de vivienda del país), cuánto es tuyo y cuánto del banco, y los impuestos del dueño: contribuciones
    /// en Chile, ABL o Inmobiliario en Buenos Aires.
    /// </summary>
    public class OwnedHomeTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private static PurchaseTermsDefinition Terms(string country) => Content.GetCountry(country).Economy!.Housing!.Purchase!;

        /// <summary>Una vida de 30 años en ese país, dueña de esa casa (comprada hoy a ese precio) y viviendo ahí.</summary>
        private static LifeSession Owner(string country, string commune, string type, decimal unitPrice, int age = 30, bool livesThere = true)
        {
            var session = new LifeSession(Content, 11, country);
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new Simulation.WeekCycle().AdvanceWeeks(world, (age * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Character player = world.Player;
            player.Money = 50000000m;
            ListingRules.MoveTo(world, Content, player, commune);
            var purchase = new HomePurchase("venta.prueba", commune, type, unitPrice, 0, 0, 0, world.Date);
            player.Home = new OwnedHome(purchase, world.Date) { LivesThere = livesThere };
            return session;
        }

        private static void Years(LifeSession session, int years) =>
            new Simulation.WeekCycle().AdvanceWeeks(session.World, years * GameDate.WeeksPerYear, out _);

        /// <summary>La primera semana de ese mes, en el año del juego de hoy.</summary>
        private static GameDate FirstWeekOf(World world, int month)
        {
            int start = (world.Date.Year - 1) * GameDate.WeeksPerYear;
            return Enumerable.Range(start, GameDate.WeeksPerYear).Select(w => new GameDate(w)).First(d => d.Month == month && d.IsFirstWeekOfMonth);
        }

        [Fact]
        public void ElValor_SigueElIndiceDelPais_ConUnAnoMejorOPeorQueOtro()
        {
            LifeSession session = Owner("pais.chile", "comuna.maipu", "vivienda.casa_pareada", 3230);
            HomeValueDefinition value = Terms("pais.chile").HomeValue!;
            Years(session, 5);

            decimal units = HomeValueRules.Units(session.World, Content, session.World.Player)!.Value;

            double low = 3230 * Math.Pow(1 + value.AnnualRise - value.AnnualSpread, 5.1) - 10;
            double high = 3230 * Math.Pow(1 + value.AnnualRise + value.AnnualSpread, 5.1) + 10;
            Assert.InRange((double)units, low, high);
            Assert.Equal(0, units % 10);
        }

        [Fact]
        public void ElAlzaDeUnAno_EsLaMismaParaTodasLasCasasDelPais_YCambiaDeUnAnoAOtro()
        {
            LifeSession session = Owner("pais.chile", "comuna.maipu", "vivienda.casa_pareada", 3230);
            HomeValueDefinition value = Terms("pais.chile").HomeValue!;
            List<double> changes = Enumerable.Range(1, 10).Select(y => HomeValueRules.YearChange(session.World, "pais.chile", value, y)).ToList();

            Assert.Equal(changes[3], HomeValueRules.YearChange(session.World, "pais.chile", value, 4));
            Assert.True(changes.Distinct().Count() > 5);
            Assert.All(changes, c => Assert.InRange(c, value.AnnualRise - value.AnnualSpread, value.AnnualRise + value.AnnualSpread));
        }

        [Fact]
        public void ElRango_EsCincoPorCientoMasOMenos()
        {
            LifeSession session = Owner("pais.chile", "comuna.maipu", "vivienda.casa_pareada", 3230);
            (decimal low, decimal high) = HomeValueRules.Range(session.World, Content, session.World.Player);

            Assert.Equal(3070, low);
            Assert.Equal(3390, high);
        }

        [Fact]
        public void LoTuyo_EsLoQueValeMenosLoQueDebesAlBanco()
        {
            LifeSession session = Owner("pais.chile", "comuna.maipu", "vivienda.casa_pareada", 3230);
            World world = session.World;
            Character player = world.Player;
            decimal value = HomeValueRules.Money(world, Content, player);
            player.AddDebt(new Debt("deuda.chile.hipotecario", Math.Round(value * 0.8m), 300, 1) { AnnualRate = 0.043 });

            Assert.Equal(value - Math.Round(value * 0.8m), HomeValueRules.Equity(world, Content, player));
            Assert.InRange(HomeValueRules.EquityShare(world, Content, player), 0.199, 0.201);
        }

        [Fact]
        public void Contribuciones_UnaCasaDeMaipu_QuedaExenta()
        {
            LifeSession session = Owner("pais.chile", "comuna.maipu", "vivienda.casa_pareada", 3230);
            Character player = session.World.Player;
            PropertyTaxDefinition tax = PropertyTaxRules.Definition(Content, player)!;

            Assert.Equal("impuesto.chile.contribuciones", tax.Id);
            Assert.Equal(PropertyTaxRules.Exemption.BelowExempt, PropertyTaxRules.ExemptionOf(session.World, Content, player, tax));
            Assert.Equal(0, PropertyTaxRules.Yearly(session.World, Content, player, tax));
        }

        [Fact]
        public void Contribuciones_UnaCasaDeLasCondes_PagaLaTasaDeCadaTramoSobreLoQuePasaElExento()
        {
            LifeSession session = Owner("pais.chile", "comuna.las_condes", "vivienda.casa_piscina", 28000);
            World world = session.World;
            Character player = world.Player;
            PropertyTaxDefinition tax = PropertyTaxRules.Definition(Content, player)!;
            double index = world.EconomyOf("pais.chile")!.PriceIndex;

            decimal appraisal = PropertyTaxRules.Appraisal(world, Content, player, tax);
            decimal taxable = appraisal - PayrollCalculator.ToToday(61711570m, index);
            decimal first = PayrollCalculator.ToToday(173880633m, index);
            decimal expected = Math.Round((first * 0.00893m) + ((taxable - first) * 0.01042m), 0, MidpointRounding.AwayFromZero);

            Assert.Equal(Math.Round(HomeValueRules.Money(world, Content, player) * 0.45m, 0, MidpointRounding.AwayFromZero), appraisal);
            Assert.Equal(expected, PropertyTaxRules.Yearly(world, Content, player, tax));
            Assert.Equal(Math.Round(expected / 4, 0, MidpointRounding.AwayFromZero), PropertyTaxRules.Installment(world, Content, player, tax));
        }

        [Fact]
        public void Contribuciones_SeCobranEnAbrilJunioSeptiembreYNoviembre_YEnAbrilLlegaElAviso()
        {
            LifeSession session = Owner("pais.chile", "comuna.las_condes", "vivienda.casa_piscina", 28000);
            World world = session.World;
            Character player = world.Player;
            PropertyTaxDefinition tax = PropertyTaxRules.Definition(Content, player)!;
            decimal cuota = PropertyTaxRules.Installment(world, Content, player, tax);
            decimal before = player.Money;

            var charged = new List<int>();
            for (int month = 1; month <= 12; month++)
            {
                var lines = new List<PayslipLine>();
                PropertyTaxRules.Charge(world, Content, player, FirstWeekOf(world, month), lines);
                if (lines.Any(l => l.Id == tax.Id))
                {
                    charged.Add(month);
                }
            }

            Assert.Equal(new[] { 4, 6, 9, 11 }, charged);
            Assert.Equal(before - (4 * cuota), player.Money);
            Assert.Single(world.Journal, j => j.TextKey == "diario.impuesto.chile.contribuciones.paga");
        }

        [Fact]
        public void Contribuciones_Desde65_LaCasaDondeVives_NoPaga_YSiNoVivesAhi_Paga()
        {
            LifeSession session = Owner("pais.chile", "comuna.las_condes", "vivienda.casa_piscina", 28000, age: 66);
            Character player = session.World.Player;
            PropertyTaxDefinition tax = PropertyTaxRules.Definition(Content, player)!;

            Assert.Equal(PropertyTaxRules.Exemption.Age, PropertyTaxRules.ExemptionOf(session.World, Content, player, tax));
            Assert.Equal(0, PropertyTaxRules.Yearly(session.World, Content, player, tax));

            player.Home!.LivesThere = false;
            Assert.True(PropertyTaxRules.Yearly(session.World, Content, player, tax) > 0);
        }

        [Fact]
        public void Argentina_EnCaballitoPagasABLTodosLosMeses_YEnLaMatanzaElInmobiliario()
        {
            LifeSession caba = Owner("pais.argentina", "comuna.caballito", "vivienda.ph", 124000);
            PropertyTaxDefinition abl = PropertyTaxRules.Definition(Content, caba.World.Player)!;
            LifeSession provincia = Owner("pais.argentina", "comuna.la_matanza", "vivienda.casa_de_barrio", 60000);
            PropertyTaxDefinition arba = PropertyTaxRules.Definition(Content, provincia.World.Player)!;

            Assert.Equal("impuesto.argentina.abl", abl.Id);
            Assert.Equal("impuesto.argentina.inmobiliario", arba.Id);
            Assert.Equal(12, abl.Months.Count);
            decimal yearly = PropertyTaxRules.Yearly(caba.World, Content, caba.World.Player, abl);
            Assert.Equal(Math.Round(HomeValueRules.Money(caba.World, Content, caba.World.Player) * 0.001m, 0, MidpointRounding.AwayFromZero), yearly);
        }

        [Fact]
        public void Argentina_ElJubiladoQueViveEnSuCasa_NoPagaABL()
        {
            LifeSession session = Owner("pais.argentina", "comuna.caballito", "vivienda.ph", 124000, age: 66);
            Character player = session.World.Player;
            player.Pension = 500000m;
            PropertyTaxDefinition abl = PropertyTaxRules.Definition(Content, player)!;

            Assert.Equal(PropertyTaxRules.Exemption.Retired, PropertyTaxRules.ExemptionOf(session.World, Content, player, abl));
        }

        [Fact]
        public void TuCasa_SeMuestraConSuValorLoTuyoYSusImpuestos()
        {
            LifeSession session = Owner("pais.chile", "comuna.maipu", "vivienda.depto_dos_dormitorios", 2370);
            Years(session, 2);
            var presenter = new LifePresenter(session);

            OwnedHomeView view = presenter.OwnedHome()!;

            // Chile: pesos grandes y la UF chica al lado (decisión de Isaias del 10-12-2026).
            Assert.StartsWith("$", view.ValueLabel);
            Assert.StartsWith("UF ", view.ValueSmall);
            Assert.Contains("$", view.RangeLabel);
            Assert.Equal(1f, view.EquityShare);
            Assert.Contains(view.Rows, r => r.Id == "impuesto" && r.Value == "Exenta");
            Assert.Contains(view.Rows, r => r.Id == "avaluo");
            Assert.Contains(view.Rows, r => r.Id == "mercado");
            Assert.DoesNotContain(view.Rows.SelectMany(r => new[] { r.Label, r.Value, r.Detail }), t => t.Contains("ui.") || t.Contains("{"));
        }

        [Fact]
        public void SinCasaPropia_NoHaySeccionCasa()
        {
            var session = new LifeSession(Content, 11, "pais.chile");
            Assert.Null(new LifePresenter(session).OwnedHome());
        }
    }
}
