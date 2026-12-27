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
    /// D6-2b: el crédito de consumo se pide en tu banco. Lo simulas (cuota, parte del sueldo, total)
    /// y el banco te dice que sí o que no con el motivo, y te ofrece lo más que sí te presta.
    /// </summary>
    public class ConsumerLoanTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>
        /// Una vida en Chile a los 26 años con cuenta en el Banco Nacional y un trabajo con contrato
        /// de un año, con ese sueldo líquido (en dinero de hoy) y sin deudas.
        /// </summary>
        private static LifeSession Worker(decimal net = 1000000m, ulong seed = 5)
        {
            var session = new LifeSession(Content, seed, "pais.chile");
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
            Run(world, "jugador.abrir_cuenta('banco.chile.nacional')");
            player.Job = new Job(JobKind.Employee, net, 1) { MonthsInJob = 12 };
            player.LastPayslip = new Payslip(world.Date, JobKind.Employee, net, new List<PayslipLine>(), net);
            return session;
        }

        private static void Run(World world, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(world, Content, world.Player, null, readOnly: false));

        private static bool Eval(World world, string expression) =>
            Expression.Parse(expression).Evaluate(new EventScope(world, Content, world.Player, null, readOnly: true)).AsBool(expression);

        [Fact]
        public void Simular_NoCambiaNada_YMuestraCuotaParteDelSueldoYTotal()
        {
            LifeSession session = Worker();
            var presenter = new LifePresenter(session);
            decimal money = session.World.Player.Money;

            LoanQuoteView quote = presenter.LoanQuote(1000000m, 24)!;

            Assert.True(quote.Approved);
            Assert.Equal(money, session.World.Player.Money);
            Assert.Empty(session.World.Player.Debts);
            Assert.StartsWith("$", quote.InstallmentLabel);
            Assert.Equal("24 cuotas, una cada mes", quote.TermLabel);
            Assert.Contains("de cada $100 de tu sueldo", quote.ShareLabel);
            Assert.Contains("impuesto", quote.TaxLabel);
            Assert.Empty(quote.Reason);
        }

        [Fact]
        public void LaCuotaSimulada_EsLaQueDespuesCobraElBanco()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            LoanQuote quote = session.QuoteLoan(2000000m, 36)!;
            session.TakeLoan(2000000m, 36);
            player.Money += 50000000; // que alcance para todo el mes

            // Hasta que el banco cobre la primera cuota, al empezar el mes que viene.
            int guard = 0;
            while (player.Debts.Single().RemainingInstallments == 36 && guard++ < 10)
            {
                if (session.Pending != null)
                {
                    session.Choose(session.Pending.AvailableOptions[0]);
                    continue;
                }

                session.Advance(1);
            }

            Assert.Equal(quote.Installment, player.LastDebtPayment);
            Assert.True(quote.Total > quote.Amount);
        }

        [Fact]
        public void Pedir_LaPlataLlegaALaCuenta_YQuedaLaDeuda()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            decimal money = player.Money;
            Assert.False(Eval(session.World, "jugador.credito_consumo > 0"));

            BankAnswerView answer = new LifePresenter(session).TakeLoan(1000000m, 24);

            // La hoja resumen del crédito queda sobre la mesa de la casa.
            Assert.True(Eval(session.World, "jugador.credito_consumo == 1008000"));
            Assert.True(answer.Opened);
            Assert.Equal(money + 1000000m, player.Money);
            Debt debt = Assert.Single(player.Debts);
            Assert.Equal("deuda.chile.consumo", debt.TypeId);
            Assert.Equal(24, debt.RemainingInstallments);
            // Lo que se debe incluye el impuesto al crédito (0,066 % al mes, con tope de 0,8 %).
            Assert.Equal(1008000m, debt.Balance);
            BankMovement movement = player.Account!.Movements.Last();
            Assert.Equal(ConsumerLoanRules.LoanMovement, movement.Id);
            Assert.Equal(1, player.Account.UnreadNotices);
            Assert.Contains(session.World.Journal, j => j.TextKey == "diario.chile.banco.credito_aprobado");
        }

        [Fact]
        public void CuotaSobreElVeinticincoPorCiento_DiceQueNo_YOfreceLoQueCabe()
        {
            LifeSession session = Worker(net: 600000m);
            // El monto más alto que presta el Banco Nacional: con ese sueldo, la cuota no cabe.
            decimal amount = new LifePresenter(session).Loan()!.Amounts.Last();

            LoanQuote quote = session.QuoteLoan(amount, 24)!;

            Assert.Equal(ConsumerLoanRules.Refusal.Installment, quote.Refusal);
            Assert.True(quote.Offer > 0 && quote.Offer < amount);
            LoanQuote offered = session.QuoteLoan(quote.Offer, 24)!;
            Assert.True(offered.Approved);
            Assert.True(offered.Installment <= 600000m * 0.25m);
            Assert.Contains("25 %", new LifePresenter(session).LoanQuote(amount, 24)!.Reason);
        }

        [Fact]
        public void SinContrato_NiBoletas_NoPresta()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            player.Job = new Job(JobKind.Informal, 800000m, 1) { MonthsInJob = 24 };

            Assert.Equal(ConsumerLoanRules.Refusal.NoIncome, session.QuoteLoan(1000000m, 24)!.Refusal);
            player.Job = null;
            Assert.Equal(ConsumerLoanRules.Refusal.NoIncome, session.QuoteLoan(1000000m, 24)!.Refusal);
        }

        [Fact]
        public void PocosMesesEnLaPega_PuntajeBajo_YDicom_DicenQueNoConSuMotivo()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            var presenter = new LifePresenter(session);

            player.Job!.MonthsInJob = 2;
            Assert.Equal(ConsumerLoanRules.Refusal.Seniority, session.QuoteLoan(1000000m, 24)!.Refusal);
            Assert.Equal("El banco pide 6 meses en tu trabajo y llevas 2.", presenter.LoanQuote(1000000m, 24)!.Reason);

            player.Job.MonthsInJob = 12;
            player.Account!.CreditScore = 300;
            Assert.Equal(ConsumerLoanRules.Refusal.Score, session.QuoteLoan(1000000m, 24)!.Refusal);

            player.Delinquent = true;
            Assert.Equal(ConsumerLoanRules.Refusal.Registry, session.QuoteLoan(1000000m, 24)!.Refusal);
            Assert.Contains("DICOM", presenter.LoanQuote(1000000m, 24)!.Reason);
            BankAnswerView answer = presenter.TakeLoan(1000000m, 24);
            Assert.False(answer.Opened);
            Assert.Empty(player.Debts);
        }

        [Fact]
        public void TappPrestaMenos_YOfreceSuTope()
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
            Run(world, "jugador.abrir_cuenta('banco.chile.tapp')");
            player.Job = new Job(JobKind.Employee, 3000000m, 1) { MonthsInJob = 12 };
            player.LastPayslip = new Payslip(world.Date, JobKind.Employee, 3000000m, new List<PayslipLine>(), 3000000m);
            double index = world.EconomyOf("pais.chile")!.PriceIndex;
            decimal tope = PayrollCalculator.ToToday(3000000m, index);

            LoanQuote quote = session.QuoteLoan(8000000m, 48)!;

            Assert.Equal(ConsumerLoanRules.Refusal.BankLimit, quote.Refusal);
            Assert.Equal(System.Math.Floor(tope / ConsumerLoanRules.OfferStep) * ConsumerLoanRules.OfferStep, quote.Offer);
            Assert.True(new LifePresenter(session).Loan()!.Amounts.All(a => a <= tope));
        }

        [Fact]
        public void LosMontos_SonRedondos_AunqueSubanLosPrecios()
        {
            LifeSession session = Worker();

            LoanView loan = new LifePresenter(session).Loan()!;

            Assert.NotEmpty(loan.Amounts);
            foreach (decimal amount in loan.Amounts)
            {
                decimal step = 1;
                while (amount / step >= 100)
                {
                    step *= 10;
                }

                // Como mucho dos cifras distintas de cero al comienzo: $1.400.000, $430.000.
                Assert.Equal(0m, amount % step);
            }
        }

        [Fact]
        public void UnaCuotaChica_SeCuentaPorCadaCienPesosDelSueldo()
        {
            LifeSession session = Worker(net: 3000000m);

            LoanQuoteView quote = new LifePresenter(session).LoanQuote(300000m, 48)!;

            Assert.InRange(quote.SharePercent, 1, 2);
            Assert.Equal("$" + quote.SharePercent + " de cada $100 de tu sueldo", quote.ShareLabel);
        }

        [Fact]
        public void SinCuenta_NoHayCredito()
        {
            var session = new LifeSession(Content, 5, "pais.chile");

            Assert.Null(new LifePresenter(session).Loan());
            Assert.Null(session.QuoteLoan(1000000m, 24));
        }

        [Fact]
        public void SegundoCredito_SeJuntaConElPrimero()
        {
            LifeSession session = Worker(net: 2000000m);
            Character player = session.World.Player;
            session.TakeLoan(1000000m, 24);

            LoanQuoteView quote = new LifePresenter(session).LoanQuote(1000000m, 36)!;
            session.TakeLoan(1000000m, 36);

            Assert.Contains("Se junta", quote.PreviousLabel);
            Debt debt = Assert.Single(player.Debts);
            Assert.Equal(36, debt.RemainingInstallments);
            Assert.Equal(2016000m, debt.Balance);
            Assert.StartsWith("Ya tienes un crédito", new LifePresenter(session).Loan()!.CurrentLabel);
        }
    }
}
