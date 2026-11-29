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
    /// <summary>
    /// D6-3c: el ahorro en el banco. Abres metas (por si pasa algo, el pie de la casa, un viaje),
    /// eliges dónde guardar (cuenta de ahorro, depósito a plazo, fondo de renta fija) y cuánto del
    /// sueldo se aparta apenas llega. Cada producto gana lo suyo sobre la inflación.
    /// </summary>
    public class SavingsTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private const string Account = "ahorro.chile.cuenta";
        private const string Deposit = "ahorro.chile.deposito";
        private const string Fund = "ahorro.chile.fondo";

        /// <summary>Una vida en Chile a los 26 años con cuenta en el Banco Pacífico, un trabajo con contrato y plata en la cuenta.</summary>
        private static LifeSession Worker(decimal money = 2000000m)
        {
            var session = new LifeSession(Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new Simulation.WeekCycle().AdvanceWeeks(world, (26 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Character player = world.Player;
            foreach (Debt debt in player.Debts.ToList())
            {
                player.RemoveDebt(debt);
            }

            player.Delinquent = false;
            decimal net = PayrollCalculator.ToToday(850000m, world.EconomyOf("pais.chile")!.PriceIndex);
            player.Job = new Job(JobKind.Employee, net, 1) { MonthsInJob = 12 };
            player.LastPayslip = new Payslip(world.Date, JobKind.Employee, net, new List<PayslipLine>(), net);
            Effect.Parse("jugador.abrir_cuenta('banco.chile.pacifico')").Apply(new EventScope(world, Content, player, null, readOnly: false));
            player.Money = money;
            return session;
        }

        private static SavingsGoal Open(LifeSession session, string kind, string product, int days = 0)
        {
            Assert.Equal(SavingsRules.Refusal.None, SavingsRules.Open(session.World, Content, session.World.Player, kind, product, days, out SavingsGoal? goal));
            return goal!;
        }

        [Fact]
        public void Guardar_SaleDelSaldo_YQuedaEnLaMeta_ConSuLineaEnLaCartola()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            SavingsGoal goal = Open(session, "meta.emergencia", Account);

            Assert.Equal(SavingsRules.Refusal.None, SavingsRules.Deposit(session.World, Content, player, goal.Id, 500000m));

            Assert.Equal(1500000m, player.Money);
            Assert.Equal(500000m, goal.Balance);
            Assert.Equal(500000m, player.Account!.Saved);
            BankMovement last = player.Account.Movements.Last();
            Assert.Equal(SavingsRules.DepositMovement, last.Id);
            Assert.Equal(-500000m, last.Amount);
            // La meta "por si pasa algo" son tres sueldos líquidos.
            Assert.Equal(player.LastPayslip!.Net * 3, SavingsRules.TargetToday(session.World, player, goal), 0);
        }

        [Fact]
        public void NoSeGuarda_LoQueNoTienes_NiSeAbreDosVecesLaMismaMeta()
        {
            LifeSession session = Worker(money: 100000m);
            Character player = session.World.Player;
            SavingsGoal goal = Open(session, "meta.viaje", Fund);

            Assert.Equal(SavingsRules.Refusal.NoMoney, SavingsRules.Deposit(session.World, Content, player, goal.Id, 200000m));
            Assert.Equal(SavingsRules.Refusal.AlreadyHas, SavingsRules.Open(session.World, Content, player, "meta.viaje", Account, 0, out _));
            Assert.Equal(SavingsRules.Refusal.NotOffered, SavingsRules.Open(session.World, Content, player, "meta.pie_casa", Deposit, 45, out _));
            Assert.Equal(100000m, player.Money);
        }

        [Fact]
        public void Deposito_NoSeSacaAntesDeVencer_YLlegaConIntereses_ElDiaQueVence()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            SavingsGoal goal = Open(session, "meta.pie_casa", Deposit, 30);
            SavingsRules.Deposit(session.World, Content, player, goal.Id, 1000000m);
            GameDate due = goal.Maturity!.Value;
            Assert.Equal(SavingsRules.TermWeeks(30), due.WeeksSince(session.World.Date));

            Assert.Equal(SavingsRules.Refusal.Locked, SavingsRules.Withdraw(session.World, Content, player, goal.Id, 0));
            Assert.True(goal.WithdrawAtMaturity);
            Assert.Equal(1000000m, goal.Balance);

            while (session.World.Date <= due)
            {
                Step(session);
            }

            Assert.Equal(0m, goal.Balance);
            BankMovement paid = player.Account!.Movements.Single(m => m.Id == SavingsRules.MaturityMovement);
            Assert.True(paid.Amount > 1000000m, $"El depósito pagó {paid.Amount}.");
            Assert.True(paid.Amount < 1010000m, $"El depósito pagó {paid.Amount}: demasiado para un mes.");
            Assert.Contains(session.World.Journal, j => j.TextKey == "diario.ahorro.deposito_vencido");
        }

        [Fact]
        public void Deposito_SinPedirQueLoSaquen_SeRenuevaSolo()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            SavingsGoal goal = Open(session, "meta.pie_casa", Deposit, 30);
            SavingsRules.Deposit(session.World, Content, player, goal.Id, 1000000m);
            GameDate due = goal.Maturity!.Value;

            while (session.World.Date <= due)
            {
                Step(session);
            }

            Assert.True(goal.Balance > 1000000m);
            Assert.True(goal.Maturity!.Value > due);
            Assert.DoesNotContain(player.Account!.Movements, m => m.Id == SavingsRules.MaturityMovement);
        }

        [Fact]
        public void EnUnAno_ElDepositoGanaMasQueLaCuenta_YLaCuentaNoPierdeContraLaInflacion()
        {
            LifeSession session = Worker(money: 3000000m);
            World world = session.World;
            Character player = world.Player;
            SavingsGoal account = Open(session, "meta.emergencia", Account);
            SavingsGoal deposit = Open(session, "meta.pie_casa", Deposit, 365);
            SavingsRules.Deposit(world, Content, player, account.Id, 1000000m);
            SavingsRules.Deposit(world, Content, player, deposit.Id, 1000000m);
            double startIndex = world.EconomyOf("pais.chile")!.PriceIndex;
            GameDate end = world.Date.AddWeeks(GameDate.WeeksPerYear);

            while (world.Date < end)
            {
                Step(session);
            }

            double inflation = (world.EconomyOf("pais.chile")!.PriceIndex / startIndex) - 1;
            Assert.True(deposit.Balance > account.Balance, $"Depósito {deposit.Balance}, cuenta {account.Balance}.");
            // La cuenta sigue a la inflación (un poco menos de un mes, porque el último mes no ha llegado).
            Assert.True((double)account.Balance >= 1000000 * (1 + (inflation * 0.85)), $"Cuenta {account.Balance} con inflación {inflation:P1}.");
            Assert.True(account.Balance < 1100000m, $"La cuenta ganó demasiado: {account.Balance}.");
        }

        [Fact]
        public void Apartar_SacaParteDelSueldoApenasLlega_YLoGuardaEnUnaMeta()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            Assert.Equal(SavingsRules.Refusal.None, SavingsRules.SetAside(Content, player, 0.1));
            Assert.Equal(SavingsRules.Refusal.NotOffered, SavingsRules.SetAside(Content, player, 0.15));

            AdvanceToNextMonth(session);

            BankMovement salary = player.Account!.Movements.Last(m => m.Id == PayrollSystem.SalaryMovement);
            BankMovement aside = player.Account.Movements.Last(m => m.Id == SavingsRules.AsideMovement);
            Assert.Equal(salary.Date, aside.Date);
            Assert.Equal(-System.Math.Round(salary.Amount * 0.1m, System.MidpointRounding.AwayFromZero), aside.Amount);
            // Sin metas, va a un ahorro sin monto en la cuenta de ahorro (con lo que ganó desde entonces).
            SavingsGoal goal = Assert.Single(player.Account.Goals);
            Assert.Equal("meta.libre", goal.KindId);
            decimal asides = -player.Account.Movements.Where(m => m.Id == SavingsRules.AsideMovement).Sum(m => m.Amount);
            Assert.InRange(goal.Balance, asides, asides * 1.01m);
            // Se aparta antes de los gastos del mes: va justo después del sueldo.
            int salaryAt = player.Account.Movements.ToList().LastIndexOf(salary);
            Assert.Equal(aside, player.Account.Movements[salaryAt + 1]);
        }

        [Fact]
        public void Apartar_SiElMesNoAlcanza_NoSeAparta()
        {
            LifeSession session = Worker();
            World world = session.World;
            Character player = world.Player;
            SavingsRules.SetAside(Content, player, 0.2);
            while (!world.Date.IsFirstWeekOfMonth)
            {
                Step(session);
            }

            // Llega el sueldo, pero venías tan en rojo que no alcanza para apartar.
            player.Money = -5000000m;
            player.Move(world.Date, PayrollSystem.SalaryMovement, 900000m);
            SavingsRules.Week(world, Content, player, new Randomness.GameRandom(1));

            Assert.DoesNotContain(player.Account!.Movements, m => m.Id == SavingsRules.AsideMovement);
            Assert.Empty(player.Account.Goals);

            // Con la cuenta al día, sí se aparta: el 20 % de ese sueldo.
            player.Money = 900000m;
            SavingsRules.Week(world, Content, player, new Randomness.GameRandom(1));
            Assert.Equal(-180000m, player.Account.Movements.Last().Amount);
        }

        [Fact]
        public void UnaCrisis_BajaUnPocoElFondo_YNoTocaLaCuenta()
        {
            LifeSession session = Worker();
            World world = session.World;
            Character player = world.Player;
            SavingsGoal fund = Open(session, "meta.viaje", Fund);
            SavingsGoal account = Open(session, "meta.emergencia", Account);
            SavingsRules.Deposit(world, Content, player, fund.Id, 500000m);
            SavingsRules.Deposit(world, Content, player, account.Id, 500000m);

            SavingsRules.Shock(world, Content.GetCountry("pais.chile").Economy!.Banks!.Savings, "pais.chile", -0.2);

            // Una crisis le pega 20 % a los fondos de pensión; al de renta fija, una décima: 2 %.
            Assert.Equal(490000m, fund.Balance);
            Assert.Equal(500000m, account.Balance);
        }

        [Fact]
        public void LaMetaCumplida_QuedaEnElDiario()
        {
            LifeSession session = Worker(money: 1000000m);
            Character player = session.World.Player;
            SavingsGoal goal = Open(session, "meta.viaje", Fund);

            SavingsRules.Deposit(session.World, Content, player, goal.Id, SavingsRules.TargetToday(session.World, player, goal));

            Assert.True(goal.Met);
            Assert.Contains(session.World.Journal, j => j.TextKey == "diario.ahorro.meta_cumplida");
        }

        [Fact]
        public void LoAhorrado_SeGuardaYSeLee_ConLaPartida()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            SavingsGoal goal = Open(session, "meta.pie_casa", Deposit, 90);
            SavingsRules.Deposit(session.World, Content, player, goal.Id, 700000m);
            SavingsRules.Withdraw(session.World, Content, player, goal.Id, 0);
            SavingsRules.SetAside(Content, player, 0.05);

            BankAccount loaded = LifeSession.Load(Content, session.SaveToText()).World.Player.Account!;

            SavingsGoal back = Assert.Single(loaded.Goals);
            Assert.Equal(goal.Id, back.Id);
            Assert.Equal("meta.pie_casa", back.KindId);
            Assert.Equal(goal.Target, back.Target);
            Assert.Equal(700000m, back.Balance);
            Assert.Equal(90, back.TermDays);
            Assert.Equal(goal.Maturity, back.Maturity);
            Assert.Equal(goal.FixedRate, back.FixedRate);
            Assert.True(back.WithdrawAtMaturity);
            Assert.Equal(0.05, loaded.AsideRate);
            Assert.Equal(goal.Id + 1, loaded.NextGoalId);
        }

        [Fact]
        public void LaEscena_MuestraLaLibreta_YElCertificadoDelDeposito()
        {
            LifeSession session = Worker();
            World world = session.World;
            Character player = world.Player;
            Assert.False(Eval(world, "jugador.tiene_libreta"));
            Assert.False(Eval(world, "jugador.tiene_deposito"));

            SavingsGoal account = Open(session, "meta.emergencia", Account);
            SavingsRules.Deposit(world, Content, player, account.Id, 300000m);
            SavingsGoal deposit = Open(session, "meta.pie_casa", Deposit, 365);
            SavingsRules.Deposit(world, Content, player, deposit.Id, 400000m);

            Assert.True(Eval(world, "jugador.tiene_libreta"));
            Assert.True(Eval(world, "jugador.tiene_deposito"));
            Assert.True(Eval(world, "jugador.ahorro == 700000"));
        }

        [Fact]
        public void LaPantalla_ComparaLosTresProductos_YOfreceLasMetas()
        {
            LifeSession session = Worker();
            var presenter = new LifePresenter(session);

            SavingsView view = presenter.Savings()!;

            Assert.Equal(new[] { Account, Deposit, Fund }, view.Products.Select(p => p.Id));
            Assert.All(view.Products, p => Assert.NotEmpty(p.Gains));
            Assert.All(view.Products, p => Assert.NotEmpty(p.Losses));
            Assert.Equal(new[] { 30, 90, 365 }, view.Products[1].TermsDays);
            Assert.Equal(new[] { "meta.emergencia", "meta.pie_casa", "meta.viaje", "meta.libre" }, view.NewGoals.Select(g => g.Id));
            Assert.Equal(new[] { 0, 0.05, 0.1, 0.2 }, view.AsideOptions.Select(a => a.Rate));
            Assert.True(view.AsideOptions[0].Selected);
            Assert.Empty(view.Goals);

            BankAnswerView opened = presenter.OpenSavingsGoal("meta.emergencia", Account);
            Assert.True(opened.Opened);
            SavingsGoalView goal = Assert.Single(presenter.Savings()!.Goals);
            Assert.Equal(0, goal.Percent);
            Assert.Equal("En cuenta de ahorro.", goal.Detail);
            Assert.NotEmpty(goal.Deposits);
            Assert.True(goal.CanClose);

            BankAnswerView saved = presenter.SaveInGoal(goal.Id, goal.Deposits[0].Amount);
            Assert.True(saved.Opened);
            Assert.False(presenter.Savings()!.Goals[0].CanClose);
        }

        /// <summary>Un paso de una semana, eligiendo lo primero si un momento detiene el tiempo.</summary>
        private static void Step(LifeSession session)
        {
            if (session.Pending != null)
            {
                session.Choose(session.Pending.AvailableOptions[0]);
                return;
            }

            session.Advance(1);
        }

        /// <summary>Avanza hasta pasar la primera semana del mes que viene.</summary>
        private static void AdvanceToNextMonth(LifeSession session)
        {
            int month = session.World.Date.Month;
            int guard = 0;
            while ((session.World.Date.Month == month || session.World.Date.IsFirstWeekOfMonth) && guard++ < 12)
            {
                Step(session);
            }
        }

        private static bool Eval(World world, string expression) =>
            Expression.Parse(expression).Evaluate(new EventScope(world, Content, world.Player, null, readOnly: true)).AsBool(expression);
    }
}
