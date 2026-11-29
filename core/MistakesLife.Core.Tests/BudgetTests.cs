using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// D6-3b: tu presupuesto (forma A, elegida por Isaias el 28-11-2026). En qué se va tu sueldo,
    /// por grupos, y cada gasto con sus opciones y lo que ganas y lo que pierdes con cada una.
    /// </summary>
    public class BudgetTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una vida en Chile a los 26 años, viviendo sola en un departamento, con sueldo, cuentas, micro y prepago.</summary>
        private static LifePresenter Adult(decimal net = 850000m)
        {
            var session = new LifeSession(Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new Simulation.WeekCycle().AdvanceWeeks(world, (26 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Character player = world.Player;
            player.SetFlag(HousingRules.LivesOnOwnFlag);
            player.SetFlag("trabajando");
            net = PayrollCalculator.ToToday(net, world.EconomyOf("pais.chile")!.PriceIndex);
            player.Job = new Job(JobKind.Employee, net, 1) { MonthsInJob = 12 };
            player.LastPayslip = new Payslip(world.Date, JobKind.Employee, net, new List<PayslipLine>(), net);
            player.Lease = new Lease("vivienda.departamento", player.Residence!.CommuneId, 380000m, world.EconomyOf("pais.chile")!.PriceIndex, 12, 0);
            player.Services.Clear();
            player.Services["servicio.cuentas"] = "servicio.cuentas.cuidando";
            player.Services["servicio.transporte"] = "servicio.transporte.bus";
            player.GroceryBasketId = "compra.basica";
            return new LifePresenter(session);
        }

        private static BudgetItemView Item(BudgetView budget, string id) => budget.Groups.SelectMany(g => g.Items).Single(i => i.Id == id);

        [Fact]
        public void Presupuesto_MuestraTusGastosPorGrupo_ConLoQuePagasHoy()
        {
            LifePresenter presenter = Adult();

            BudgetView budget = presenter.Budget()!;

            Assert.Equal(new[] { "Casa", "Comida", "Moverte", "Tú" }, budget.Groups.Take(4).Select(g => g.Title));
            BudgetItemView rent = Item(budget, "vivienda.departamento");
            Assert.Empty(rent.Options);
            Assert.Contains("Dónde vives", rent.Note);
            BudgetItemView bills = Item(budget, "servicio.cuentas");
            Assert.Equal("Luz, agua y gas", bills.Label);
            Assert.Equal("servicio.cuentas.cuidando", Assert.Single(bills.Options, o => o.Selected).Id);
            Assert.Equal("Cuidando", bills.Options[0].Label);
            Assert.StartsWith("sueldo $", budget.IncomeLabel);
            Assert.InRange(budget.SpentPercent, 1, 100);
        }

        [Fact]
        public void CadaOpcion_DiceCuantoAhorrasOPagasDeMas_YLoQueGanasYPierdes()
        {
            BudgetItemView bills = Item(Adult().Budget()!, "servicio.cuentas");

            BudgetOptionView cuidando = bills.Options.Single(o => o.Id == "servicio.cuentas.cuidando");
            BudgetOptionView normal = bills.Options.Single(o => o.Id == "servicio.cuentas.normal");
            Assert.Contains(cuidando.Losses, l => l.Contains("frío"));
            // Comparada con lo que pagas hoy (cuidando), la normal cuesta más al mes (en el paquete,
            // $44.620 más, llevados a los precios del año en que vive).
            Assert.Contains(normal.Losses, l => l.StartsWith("$", System.StringComparison.Ordinal) && l.EndsWith("más al mes", System.StringComparison.Ordinal));
            Assert.DoesNotContain(cuidando.Losses, l => l.EndsWith("más al mes", System.StringComparison.Ordinal));
            Assert.Contains(normal.Gains, g => g.Contains("templada"));

            BudgetItemView transport = Item(Adult().Budget()!, "servicio.transporte");
            BudgetOptionView walking = transport.Options.Single(o => o.Id == "servicio.transporte.caminando");
            Assert.Contains(walking.Gains, g => g.StartsWith("Ahorras $", System.StringComparison.Ordinal));
            Assert.Contains(walking.Losses, l => l.Contains("tarde"));
        }

        [Fact]
        public void ElegirOtraOpcion_CambiaElServicioOLaCompra()
        {
            LifePresenter presenter = Adult();

            presenter.SetBudgetOption("servicio.transporte.bus_y_metro");
            presenter.SetBudgetOption("compra.justa");

            Character player = presenter.Session.World.Player;
            Assert.Equal("servicio.transporte.bus_y_metro", player.Services["servicio.transporte"]);
            Assert.Equal("compra.justa", player.GroceryBasketId);
            Assert.True(Item(presenter.Budget()!, LifePresenter.GroceryItemId).Options.Single(o => o.Id == "compra.justa").Selected);
        }

        [Fact]
        public void ElegirAlgoQueNoEstaEnTuPresupuesto_EsUnError()
        {
            LifePresenter presenter = Adult();

            Assert.Throws<System.ArgumentException>(() => presenter.SetBudgetOption("servicio.colegio_hijos.particular"));
        }

        [Fact]
        public void LoQueApartasDelSueldo_SeVeEnAhorro_YSeRestaDeLoQueTeQueda()
        {
            LifePresenter presenter = Adult();
            World world = presenter.Session.World;
            Character player = world.Player;
            Scripting.Effect.Parse("jugador.abrir_cuenta('banco.chile.pacifico')").Apply(new Events.EventScope(world, Content, player, null, readOnly: false));
            BudgetView before = presenter.Budget()!;
            Assert.DoesNotContain(before.Groups.SelectMany(g => g.Items), i => i.Id == LifePresenter.AsideItemId);

            Assert.Equal(SavingsRules.Refusal.None, SavingsRules.SetAside(Content, player, 0.1));
            BudgetView after = presenter.Budget()!;

            BudgetGroupView savings = after.Groups.Last();
            Assert.Equal("Ahorro", savings.Title);
            BudgetItemView aside = Assert.Single(savings.Items);
            Assert.Equal(LifePresenter.AsideItemId, aside.Id);
            Assert.Equal("Apartas el 10 % del sueldo", aside.Label);
            Assert.Contains("Tu ahorro", aside.Note);
            Assert.Empty(aside.Options);
            decimal tenth = System.Math.Round(player.LastPayslip!.Net / 10, System.MidpointRounding.AwayFromZero);
            Assert.Equal(tenth, Amount(aside.AmountLabel));
            Assert.Equal(Amount(before.LeftLabel) - tenth, Amount(after.LeftLabel));
            // Apartar no es gastar: el porcentaje de lo que gastas no cambia.
            Assert.Equal(before.SpentPercent, after.SpentPercent);
        }

        /// <summary>"$143.276" a 143276 (los montos del presupuesto no llevan decimales).</summary>
        private static decimal Amount(string label) => decimal.Parse(new string(label.Where(char.IsDigit).ToArray()));

        [Fact]
        public void SinSueldo_ElPresupuestoNoDaPorcentaje_YAntesDeLaEdadNoHayPresupuesto()
        {
            LifePresenter presenter = Adult();
            presenter.Session.World.Player.Job = null;
            Assert.Equal(-1, presenter.Budget()!.SpentPercent);
            Assert.True(presenter.Budget()!.Short);

            var child = new LifePresenter(new LifeSession(Content, 5, "pais.chile"));
            Assert.Null(child.Budget());
        }

        [Fact]
        public void Paquetes_CadaOpcionDelPresupuesto_TieneSuNombreCortoYLoQueGanasYPierdes()
        {
            foreach (string countryId in new[] { "pais.chile", "pais.argentina" })
            {
                EconomyDefinition economy = Content.GetCountry(countryId).Economy!;
                string language = Content.LanguageFor(countryId, ContentDatabase.BaseLanguage);
                var ids = economy.Services.Where(s => s.BudgetGroup != null).SelectMany(s => s.Options.Select(o => o.Id))
                    .Concat(economy.Groceries!.Baskets.Select(b => b.Id));
                foreach (string id in ids)
                {
                    Assert.True(Content.HasText(id + ".corto", language), $"{id} no tiene nombre corto.");
                    Assert.True(Content.HasText(id + ".ganas", language) || Content.HasText(id + ".pierdes", language), $"{id} no dice qué ganas ni qué pierdes.");
                }

                foreach (ServiceDefinition service in economy.Services.Where(s => s.BudgetGroup != null))
                {
                    Assert.NotEqual(service.Id, Content.Text(service.Id, language));
                }
            }
        }
    }
}
