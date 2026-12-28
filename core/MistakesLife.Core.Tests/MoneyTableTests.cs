using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>"Tu mesa" (Tu dinero con vida, 27-12-2026): lo que hay en la mesa, tu mes, una propuesta y qué hacer.</summary>
    public class MoneyTableTests
    {
        /// <summary>Una vida en Chile de esa edad, que vive sola, con cuenta y sin pega.</summary>
        private static LifePresenter Life(int age = 26, decimal net = 0, decimal money = 0, bool account = true)
        {
            var session = new LifeSession(RepoPacks.Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new Simulation.WeekCycle().AdvanceWeeks(world, (age * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Character player = world.Player;
            double index = world.EconomyOf("pais.chile")!.PriceIndex;
            player.Account = account ? new BankAccount("banco.chile.nacional", world.Date) : null;
            player.Money = PayrollCalculator.ToToday(money, index);
            if (age >= 26)
            {
                player.SetFlag(HousingRules.LivesOnOwnFlag);
                player.Lease = new Lease("vivienda.departamento", player.Residence!.CommuneId, 380000m, index, 12, 0);
                player.Services.Clear();
                player.Services["servicio.cuentas"] = "servicio.cuentas.sin_cuidar";
                player.Services["servicio.transporte"] = "servicio.transporte.bus";
                player.GroceryBasketId = "compra.basica";
                player.LastExpenses = new List<PayslipLine> { new PayslipLine("vivienda.departamento", PayrollCalculator.ToToday(380000m, index)) };
            }

            if (net > 0)
            {
                net = PayrollCalculator.ToToday(net, index);
                player.SetFlag("trabajando");
                player.Job = new Job(JobKind.Employee, net, 1) { MonthsInJob = 12 };
                player.LastPayslip = new Payslip(world.Date, JobKind.Employee, net, new List<PayslipLine>(), net);
            }

            return new LifePresenter(session);
        }

        private static MoneyThingView Thing(MoneyTableView table, string id) => table.Things.Single(t => t.Id == id);

        [Fact]
        public void Mesa_ConSueldoYCuentasAlDia_TieneElSobreLasCuentasYElChanchito()
        {
            MoneyTableView table = Life(net: 1200000m, money: 500000m).MoneyTable();

            Assert.Equal(new[] { MoneyThingView.Salary, MoneyThingView.Bills, MoneyThingView.Piggy }, table.Things.Select(t => t.Id));
            Assert.Equal("Pagadas ✓", Thing(table, MoneyThingView.Bills).Value);
            Assert.Equal("Vacío", Thing(table, MoneyThingView.Piggy).Value);
            Assert.StartsWith("Al mes te quedan $", table.Month.Title);
            Assert.InRange(table.Month.GoneShare, 0.01, 0.99);
            Assert.NotEmpty(table.PaymentKey);
            Assert.Equal(0, table.Overdue);
        }

        [Fact]
        public void Mesa_ConCuentasYCuotasAtrasadas_LasBoletasTapanLaMesa()
        {
            LifePresenter presenter = Life(net: 700000m, money: 1000m);
            Character player = presenter.Session.World.Player;
            player.UnpaidBills = 90000m;
            player.AddDebt(new Debt("deuda.chile.consumo", 900000m, 24, 1) { MonthsLate = 2 });

            MoneyTableView table = presenter.MoneyTable();

            Assert.Equal(2, table.Overdue);
            Assert.Equal(MoneyTableView.MaxBills, table.Bills);
            Assert.True(Thing(table, MoneyThingView.Bills).Bad);
            Assert.StartsWith("Debes $", Thing(table, MoneyThingView.Card).Value);
            Assert.Equal("atrasadas", table.Proposal!.Id);
            Assert.Equal(MoneyDoorView.Spend, table.Proposal.Door.Target);
        }

        [Fact]
        public void Mes_IncluyeLasCuotasDeTusDeudas()
        {
            LifePresenter presenter = Life(net: 1200000m, money: 500000m);
            double before = presenter.MoneyTable().Month.GoneShare;
            presenter.Session.World.Player.AddDebt(new Debt("deuda.chile.consumo", 3000000m, 24, 1));

            Assert.True(presenter.MoneyTable().Month.GoneShare > before);
        }

        [Fact]
        public void ElChanchito_CreceConLoQueGuardas()
        {
            LifePresenter presenter = Life(net: 1200000m, money: 9000000m);
            Assert.Equal(0, presenter.MoneyTable().PiggyLevel);

            string kind = presenter.Savings()!.NewGoals.First(g => g.Id == "meta.emergencia").Id;
            presenter.OpenSavingsGoal(kind, presenter.Savings()!.NewGoals.First(g => g.Id == kind).ProductId);
            SavingsGoalView goal = presenter.Savings()!.Goals.Single();
            presenter.SaveInGoal(goal.Id, goal.Deposits.First().Amount);

            MoneyTableView table = presenter.MoneyTable();
            Assert.InRange(table.PiggyLevel, 0.0001, 1);
            Assert.Contains(" %", Thing(table, MoneyThingView.Piggy).Value);
            Assert.Single(table.Goals);
        }

        [Fact]
        public void Propuesta_ConMuchaPlataQuieta_InvitaAGuardar()
        {
            MoneyProposalView proposal = Life(net: 1200000m, money: 12000000m).MoneyTable().Proposal!;

            Assert.Equal("quieta", proposal.Id);
            Assert.Equal(MoneyDoorView.Savings, proposal.Door.Target);
            Assert.Contains("$", proposal.Title);
        }

        [Fact]
        public void Propuesta_DeGastarMenos_DiceLoQueAhorrasYAbreEseGasto()
        {
            LifePresenter presenter = Life(net: 500000m, money: 100000m);
            MoneyTableView table = presenter.MoneyTable();

            Assert.True(table.Month.Short);
            Assert.Equal("falta", table.Proposal!.Id);
            Assert.Contains("ahorras $", table.Proposal.Detail);
            Assert.Contains(presenter.Budget()!.Groups.SelectMany(g => g.Items), i => i.Id == table.Proposal.BudgetItemId && i.CanChange);
        }

        [Fact]
        public void ALos18_SinCuentaNiSueldo_LaTarjetaDiceQuePide()
        {
            MoneyTableView table = Life(age: 18, money: 45000m, account: false).MoneyTable();

            Assert.Equal("Todavía no tienes sueldo", table.Month.Title);
            Assert.True(table.Month.GoneShare < 0);
            Assert.Equal(string.Empty, table.PaymentKey);
            Assert.Contains("cuenta", table.Doors.Single(d => d.Target == MoneyDoorView.Cards).Locked);
            Assert.StartsWith("$", Thing(table, MoneyThingView.Cash).Value);
            Assert.Equal("Vacío", Thing(table, MoneyThingView.Piggy).Value);
            Assert.Contains("primera pega", (table.Proposal?.Door.Label ?? string.Empty) + string.Concat(table.Doors.Select(d => d.Label)));
        }

        [Theory]
        [InlineData(18, 0, false)]
        [InlineData(26, 0, true)]
        [InlineData(26, 500000, true)]
        [InlineData(26, 1200000, true)]
        public void LoQueOfreceLaPropuesta_NoSeRepiteAbajo(int age, int net, bool account)
        {
            MoneyTableView table = Life(age, net, 100000m, account).MoneyTable();

            Assert.DoesNotContain(table.Doors, d => d.Target == table.Proposal?.Door.Target);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1200000)]
        public void Mesa_NuncaCuentaDiasNiMuestraPorcentajesNegativos(int net)
        {
            LifePresenter presenter = Life(net: net, money: 300000m);
            MoneyTableView table = presenter.MoneyTable();
            MoneyView money = presenter.Money();
            var texts = table.Things.Select(t => t.Value).Concat(table.Doors.Select(d => d.Label + d.Locked))
                .Concat(money.Lines.Select(l => l.Note)).Append(table.Month.Title).Append(table.Month.Note)
                .Append(table.Proposal?.Title + table.Proposal?.Detail).Append(money.BudgetNote).Append(money.ShareLabel);

            Assert.All(texts, t =>
            {
                Assert.DoesNotContain("día", t);
                Assert.DoesNotContain("-1 %", t);
                Assert.DoesNotContain("ui.", t);
            });
            Assert.InRange(table.Doors.Count, 1, 3);
        }
    }
}
