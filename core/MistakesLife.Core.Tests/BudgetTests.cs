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
        public void CambiarUnGasto_RigeDesdeElMesSiguiente_YHastaEntoncesSiguesConLoQueTenias()
        {
            LifePresenter presenter = Adult();
            Character player = presenter.Session.World.Player;

            BudgetReceiptView receipt = presenter.SetBudgetOption("servicio.transporte.bus_y_metro")!;
            presenter.SetBudgetOption("compra.justa");

            // Este mes nada cambia: sigues con la micro y con la compra de antes.
            Assert.Equal("servicio.transporte.bus", player.Services["servicio.transporte"]);
            Assert.Equal("compra.basica", player.GroceryBasketId);
            BudgetItemView transport = Item(presenter.Budget()!, "servicio.transporte");
            Assert.True(transport.Options.Single(o => o.Id == "servicio.transporte.bus").Selected);
            Assert.True(transport.Options.Single(o => o.Id == "servicio.transporte.bus_y_metro").Pending);
            Assert.StartsWith("Desde ", transport.PendingLabel);
            Assert.StartsWith("Rige desde ", receipt.FromNote);
            Assert.Equal("Decidido", receipt.StampLabel);
            Assert.StartsWith("-$", receipt.DifferenceLabel);
            Assert.False(receipt.Cheaper);

            // Al empezar el mes siguiente, antes de cobrar, el cambio rige.
            StartNextMonth(presenter.Session);

            Assert.Equal("servicio.transporte.bus_y_metro", player.Services["servicio.transporte"]);
            Assert.Equal("compra.justa", player.GroceryBasketId);
            Assert.Empty(player.PendingBudget);
            Assert.Equal("Elegido este mes", Item(presenter.Budget()!, "servicio.transporte").SinceLabel);
        }

        [Fact]
        public void CadaGasto_SeCambiaUnaSolaVezAlMes()
        {
            LifePresenter presenter = Adult();

            presenter.SetBudgetOption("servicio.transporte.bus_y_metro");

            BudgetItemView transport = Item(presenter.Budget()!, "servicio.transporte");
            Assert.False(transport.CanChange);
            Assert.StartsWith("Ya lo cambiaste este mes", transport.LockNote);
            Assert.Throws<System.InvalidOperationException>(() => presenter.SetBudgetOption("servicio.transporte.caminando"));
            // Los otros gastos siguen libres.
            Assert.True(Item(presenter.Budget()!, "servicio.cuentas").CanChange);

            StartNextMonth(presenter.Session);

            Assert.True(Item(presenter.Budget()!, "servicio.transporte").CanChange);
            Assert.NotNull(presenter.SetBudgetOption("servicio.transporte.caminando"));
        }

        [Fact]
        public void ElegirLoQueYaTienes_NoCambiaNada_YLaPrimeraVezRigeAlTiro()
        {
            LifePresenter presenter = Adult();
            Character player = presenter.Session.World.Player;

            Assert.Null(presenter.SetBudgetOption("servicio.transporte.bus"));
            Assert.True(Item(presenter.Budget()!, "servicio.transporte").CanChange);

            // No tenía celular elegido: no hay nada que cambiar, así que rige desde ya.
            BudgetReceiptView first = presenter.SetBudgetOption("servicio.celular.prepago")!;
            Assert.Equal("servicio.celular.prepago", player.Services["servicio.celular"]);
            Assert.Equal("Rige desde ya.", first.FromNote);
            Assert.Empty(first.LeaveLabel);
        }

        [Fact]
        public void CambiarElPlanDelCelular_QuedaEnTuDiario_YLaCompaniaTeConfirmaPorCorreo()
        {
            LifePresenter presenter = Adult();
            World world = presenter.Session.World;
            Scripting.Effect.Parse("jugador.crear_correo()").Apply(new Events.EventScope(world, Content, world.Player, null, readOnly: false));
            world.Player.Services["servicio.celular"] = "servicio.celular.plan";

            BudgetReceiptView receipt = presenter.SetBudgetOption("servicio.celular.plan_ilimitado")!;
            Devices.MailSystem.Deliver(world, Content);

            Assert.Equal("Contratado", receipt.StampLabel);
            Assert.Contains("celular", receipt.JournalNote);
            Assert.Contains(world.Journal, e => e.TextKey == "diario.presupuesto.celular");
            Assert.Contains(world.Player.Mail!.Messages, m => m.MailId == "correo.servicio.celular_cambio");
        }

        [Fact]
        public void VerElComprobanteAntesDeConfirmar_NoCambiaNada()
        {
            LifePresenter presenter = Adult();

            BudgetReceiptView preview = presenter.PreviewBudgetOption("servicio.transporte.caminando")!;

            Assert.True(preview.Cheaper);
            Assert.StartsWith("+$", preview.DifferenceLabel);
            Assert.Empty(presenter.Session.World.Player.PendingBudget);
            Assert.True(Item(presenter.Budget()!, "servicio.transporte").CanChange);
            Assert.DoesNotContain(presenter.Session.World.Journal, e => e.TextKey == "diario.presupuesto.transporte");
        }

        [Fact]
        public void CadaGastoQueSeCambia_TieneSuIconoConSuImagen()
        {
            string icons = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(RepoPacks.Directory)!,
                "unity", "Assets", "MistakesLife", "Resources", "Iconos");
            foreach (string country in new[] { "pais.chile", "pais.argentina" })
            {
                EconomyDefinition economy = Content.GetCountry(country).Economy!;
                var used = economy.Services.Where(s => s.BudgetGroup != null).Select(s => (s.Id, s.Icon)).ToList();
                used.Add(("supermercado", economy.Groceries!.Icon));
                foreach ((string id, string? icon) in used)
                {
                    Assert.False(string.IsNullOrEmpty(icon), $"{country}: {id} no tiene \"icono\".");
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

            Assert.Equal("\U0001F68C", Item(Adult().Budget()!, "servicio.transporte").Icon);
        }

        [Fact]
        public void ElAnilloDelSueldo_ReparteTuSueldoEntreLoQueGastasYLoQueTeQueda()
        {
            BudgetView budget = Adult().Budget()!;

            Assert.Contains(budget.Slices, s => s.Id == "casa");
            Assert.Contains(budget.Slices, s => s.Id == BudgetSliceView.LeftId && s.Label.StartsWith("Te queda ", System.StringComparison.Ordinal));
            Assert.Equal(1.0, budget.Slices.Sum(s => s.Share), 3);
            Assert.InRange(budget.LeftPercent, 1, 99);
            Assert.StartsWith("$", budget.Groups.First(g => g.Id == "casa").AmountLabel);
        }

        [Fact]
        public void CadaFila_DiceLoQueTienes_LoQueTeDaYTeQuita_YCadaOpcionCuantoCambiaAlAno()
        {
            BudgetItemView bills = Item(Adult().Budget()!, "servicio.cuentas");

            Assert.Equal("Cuidando", bills.CurrentLabel);
            Assert.Contains(bills.Losses, l => l.Contains("frío"));
            Assert.EndsWith("de tu sueldo", bills.ShareLabel);
            Assert.EndsWith("al año", bills.Options.Single(o => o.Id == "servicio.cuentas.normal").YearLabel);
            Assert.Empty(bills.Options.Single(o => o.Selected).YearLabel);
        }

        [Fact]
        public void UnCambioPedido_SobreviveAlGuardarYCargar()
        {
            LifePresenter presenter = Adult();
            presenter.SetBudgetOption("servicio.transporte.bus_y_metro");
            presenter.Session.World.Player.BudgetSince["servicio.cuentas"] = 100;

            LifeSession loaded = LifeSession.Load(Content, presenter.Session.SaveToText());

            Assert.Equal("servicio.transporte.bus_y_metro", loaded.World.Player.PendingBudget["servicio.transporte"]);
            Assert.Equal(100, loaded.World.Player.BudgetSince["servicio.cuentas"]);
        }

        [Fact]
        public void AlCobrarLosGastosDelMes_LosCambiosPedidosEmpiezanARegir()
        {
            LifePresenter presenter = Adult();
            LifeSession session = presenter.Session;
            presenter.SetBudgetOption("servicio.transporte.bus_y_metro");

            int month = session.World.Date.Month;
            int guard = 0;
            while ((session.World.Date.Month == month || session.World.Date.IsFirstWeekOfMonth) && guard++ < 12)
            {
                if (session.Pending != null)
                {
                    session.Choose(session.Pending.AvailableOptions[0]);
                    continue;
                }

                session.Advance(1);
            }

            Assert.Empty(session.World.Player.PendingBudget);
        }

        /// <summary>Empieza el mes: lo pedido pasa a regir, como hace el cobro de los gastos (ExpenseSystem).</summary>
        private static void StartNextMonth(LifeSession session) =>
            BudgetRules.ApplyPending(session.World, Content, session.World.Player);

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
