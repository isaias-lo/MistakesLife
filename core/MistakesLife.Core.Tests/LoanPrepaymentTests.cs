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
    /// D15-3h5: mirar antes de firmar un crédito (idea 5) y pagarlo antes con la plata que sobra (idea 9),
    /// con lo que la ley de cada país deja cobrar.
    /// </summary>
    public class LoanPrepaymentTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private static LifeSession Worker(string country = "pais.chile", string bank = "banco.chile.nacional", decimal net = 1000000m)
        {
            var session = new LifeSession(Content, 5, country);
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new Simulation.WeekCycle().AdvanceWeeks(world, (26 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Character player = world.Player;
            foreach (Debt debt in player.Debts.ToList())
            {
                player.RemoveDebt(debt);
            }

            player.Delinquent = false;
            player.Money = 100000;
            Effect.Parse("jugador.abrir_cuenta('" + bank + "')").Apply(new EventScope(world, Content, player, null, readOnly: false));
            player.Job = new Job(JobKind.Employee, net, 1) { MonthsInJob = 12 };
            player.LastPayslip = new Payslip(world.Date, JobKind.Employee, net, new List<PayslipLine>(), net);
            return session;
        }

        private static LifeSession WithLoan(decimal money = 5000000m)
        {
            LifeSession session = Worker();
            Assert.True(session.TakeLoan(1000000m, 24).Approved);
            session.World.Player.Money = money;
            return session;
        }

        [Fact]
        public void Adelantar_BajaLaDeudaYLaCuota_YDejaLasMismasCuotas()
        {
            LifeSession session = WithLoan();
            Character player = session.World.Player;
            Debt debt = player.Debts.Single();
            decimal balance = debt.Balance;
            decimal money = player.Money;
            LoanPrepayment half = LoanPrepaymentRules.Options(Content, player).Last(o => !o.All);

            LoanPrepayment? done = session.PrepayLoan(half.Amount);

            Assert.NotNull(done);
            Assert.Equal(balance - half.Amount, debt.Balance);
            Assert.Equal(money - half.Amount - half.Fee, player.Money);
            Assert.Equal(24, debt.RemainingInstallments);
            Assert.True(half.InstallmentAfter < half.InstallmentNow);
            Assert.True(half.Saved > 0);
        }

        [Fact]
        public void EnChile_ElBancoCobraUnMesDeInteresDeLoAdelantado()
        {
            LifeSession session = WithLoan();
            Character player = session.World.Player;
            Debt debt = player.Debts.Single();
            DebtTypeDefinition type = Content.GetCountry("pais.chile").Economy!.Debts!.Type(debt.TypeId)!;

            LoanPrepayment all = LoanPrepaymentRules.Options(Content, player).Single(o => o.All);

            decimal month = all.Amount * (decimal)DebtSystem.MonthlyRateOf(debt, type);
            Assert.InRange(all.Fee, month - 1, month + 1);
        }

        [Fact]
        public void PagarloTodo_TerminaElCredito_YQuedaEnElDiario()
        {
            LifeSession session = WithLoan();
            var presenter = new LifePresenter(session);
            LoanPrepaymentView all = presenter.LoanPrepayments().Last();

            BankAnswerView answer = presenter.PrepayLoan(all.Amount);

            Assert.True(answer.Opened);
            Assert.Empty(session.World.Player.Debts);
            Assert.Equal("Terminaste de pagar tu crédito", answer.Title);
            Assert.Contains(session.World.Journal, e => e.TextKey == DebtSystem.PaidOffJournal);
        }

        [Fact]
        public void SinPlataOConCuotasAtrasadas_NoSePuedeAdelantar()
        {
            LifeSession session = WithLoan(money: 10000m);
            Assert.Empty(LoanPrepaymentRules.Options(Content, session.World.Player));

            session.World.Player.Money = 5000000m;
            session.World.Player.Debts.Single().MonthsLate = 1;
            Assert.Empty(LoanPrepaymentRules.Options(Content, session.World.Player));
            Assert.False(new LifePresenter(session).PrepayLoan(100000m).Opened);
        }

        [Fact]
        public void EnArgentina_PagarloTodoEsGratis_DespuesDeUnaParteDelPlazo()
        {
            BanksDefinition banks = Content.GetCountry("pais.argentina").Economy!.Banks!;
            LifeSession session = Worker("pais.argentina", banks.Banks.First(b => b.LoanMax > 0).Id);
            Character player = session.World.Player;
            var debt = new Debt(banks.Loan!.Debt, 1000000m, 24, 1);
            player.AddDebt(debt);
            player.Money = 9000000m;
            Assert.True(LoanPrepaymentRules.Options(Content, player).Single(o => o.All).Fee > 0);

            debt.RemainingInstallments = 18;

            Assert.Equal(0, LoanPrepaymentRules.Options(Content, player).Single(o => o.All).Fee);
            Assert.All(LoanPrepaymentRules.Options(Content, player).Where(o => !o.All), o => Assert.True(o.Fee > 0));
        }

        [Fact]
        public void SiElBancoDiceQueNo_MuestraQueCumplesYQueTeFalta()
        {
            LifeSession session = Worker();
            session.World.Player.Job!.MonthsInJob = 2;

            LoanQuoteView quote = new LifePresenter(session).LoanQuote(500000m, 24)!;

            Assert.False(quote.Approved);
            BankRequirementView missing = Assert.Single(quote.Checks, c => !c.Met);
            Assert.StartsWith("Llevas 2 meses", missing.Detail);
            Assert.StartsWith("En 4 meses más", quote.WaitLabel);
            Assert.StartsWith("En 12 cuotas", quote.CheaperLabel);
        }

        [Fact]
        public void AntesDeFirmar_VeCuantoLeQuedaria_ConElUltimoMesCerrado()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            var presenter = new LifePresenter(session);
            Assert.Empty(presenter.LoanQuote(1000000m, 24)!.LeftLabel);
            player.Move(session.World.Date, "movimiento.sueldo", 1000000m);
            new Simulation.WeekCycle().AdvanceWeeks(session.World, 5, out _);

            LoanQuoteView quote = presenter.LoanQuote(1000000m, 24)!;

            Assert.StartsWith("Te quedarían $", quote.LeftLabel);
            Assert.True(quote.LeftGood);
            Assert.Contains("te quedaron", quote.LeftNowLabel);
        }
    }
}
