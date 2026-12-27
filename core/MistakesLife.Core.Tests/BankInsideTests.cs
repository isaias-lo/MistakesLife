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
    /// El banco por dentro (bocetos aprobados por Isaias el 26-12-2026): lo que puedes hacer con su
    /// verbo, lo que más conviene mirar hoy, la cartola por en qué se fue la plata, lo que pide cada
    /// banco y lo que tu puntaje te abre.
    /// </summary>
    public class BankInsideTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una vida en Chile a los 26 años, con contrato, sin deudas y con cuenta en ese banco.</summary>
        private static LifeSession Worker(string bankId = "banco.chile.nacional", int monthsInJob = 12)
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
            player.Money = 100000;
            decimal net = PayrollCalculator.ToToday(1000000m, world.EconomyOf("pais.chile")!.PriceIndex);
            player.Job = new Job(JobKind.Employee, net, 1) { MonthsInJob = monthsInJob };
            player.LastPayslip = new Payslip(world.Date, JobKind.Employee, net, new List<PayslipLine>(), net);
            if (bankId.Length > 0)
            {
                Effect.Parse("jugador.abrir_cuenta('" + bankId + "')").Apply(new EventScope(world, Content, player, null, readOnly: false));
                player.Account!.CreditScore = 614;
            }

            return session;
        }

        private static GameDate MonthsAgo(LifeSession session, int months) =>
            session.World.Date.AddWeeks(-(months * GameDate.WeeksPerYear / 12));

        [Fact]
        public void Cartola_JuntaLosGastosPorEnQueSeFueron_YDiceCuantoDeCadaCien()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            GameDate when = MonthsAgo(session, 1);
            player.Move(when, PayrollSystem.SalaryMovement, 1000000);
            player.Move(when, "vivienda.departamento", -300000);
            player.Move(when, "servicio.internet.basico", -20000);
            player.Move(when, "compra.justa", -60000);
            player.Move(when, "servicio.transporte.bus", -20000);

            BankMonthView month = new LifePresenter(session).Bank()!.Months.First(m => m.Groups.Count > 0);

            Assert.Equal(new[] { "casa", "comida", "moverte" }, month.Groups.Select(g => g.Id));
            Assert.Equal(new[] { 80, 15, 5 }, month.Groups.Select(g => g.Percent));
            Assert.Equal(2, month.Groups[0].Lines.Count);
            Assert.Contains("80", month.Groups[0].ShareLabel);
        }

        [Fact]
        public void Cartola_LoGuardadoVaAparte_YNoComoGastoPerdido()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            player.Move(MonthsAgo(session, 1), SavingsRules.DepositMovement, -50000, "meta.emergencia");

            BankMonthView month = new LifePresenter(session).Bank()!.Months.First(m => m.Groups.Count > 0);

            Assert.Equal("ahorro", Assert.Single(month.Groups).Id);
            Assert.Empty(month.Groups[0].ChangeLabel);
        }

        [Fact]
        public void Cartola_LasCuentasAtrasadasVanConLasCuotas_YNoEnLoDemas()
        {
            LifeSession session = Worker();
            session.World.Player.Move(MonthsAgo(session, 1), ExpenseSystem.LateBillsLine, -50000);

            BankMonthView month = new LifePresenter(session).Bank()!.Months.First(m => m.Groups.Count > 0);

            Assert.Equal("deudas", Assert.Single(month.Groups).Id);
        }

        [Fact]
        public void ElSaldo_NoLlevaSignoMas()
        {
            Assert.StartsWith("$", new LifePresenter(Worker()).Bank()!.BalanceLabel);
        }

        [Fact]
        public void EnElRegistroDeMorosos_ElPuntajeLoDice_EnVezDeDecirBuenPagador()
        {
            LifeSession session = Worker();
            session.World.Player.Delinquent = true;

            BankActionView score = new LifePresenter(session).Bank()!.Actions.Single(a => a.Door == BankDoorView.Score);

            Assert.True(score.Bad);
            Assert.Contains("DICOM", score.Fact);
        }

        [Fact]
        public void SiElMesPasadoTeQuedoPlata_ElBancoTeProponeGuardarla()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            GameDate when = MonthsAgo(session, 1);
            player.Move(when, PayrollSystem.SalaryMovement, 1000000);
            player.Move(when, "vivienda.departamento", -400000);

            BankHighlightView today = new LifePresenter(session).Bank()!.Highlight!;

            Assert.True(today.Good);
            Assert.Equal(BankDoorView.Savings, today.Door);
            Assert.Contains("600.000", today.AmountLabel);
        }

        [Fact]
        public void SiYaGastasteLoQueTeQuedo_NoTeProponeGuardarMasDeLoQueTienes()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            player.Move(MonthsAgo(session, 1), PayrollSystem.SalaryMovement, 1000000);
            player.Money = 80000;

            Assert.Contains("80.000", new LifePresenter(session).Bank()!.Highlight!.AmountLabel);
        }

        [Fact]
        public void SiSalioMasDeLoQueEntro_ElBancoTeLlevaAVerEnQueSeFue()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            GameDate when = MonthsAgo(session, 1);
            player.Move(when, PayrollSystem.SalaryMovement, 300000);
            player.Move(when, "vivienda.departamento", -380000);

            BankHighlightView today = new LifePresenter(session).Bank()!.Highlight!;

            Assert.False(today.Good);
            Assert.Equal(BankDoorView.Statement, today.Door);
            Assert.Contains("80.000", today.AmountLabel);
        }

        [Fact]
        public void ConUnaCuotaAtrasada_EsoEsLoPrimeroQueSeVe()
        {
            LifeSession session = Worker();
            session.World.Player.AddDebt(new Debt("deuda.chile.consumo", 900000, 24, 1) { MonthsLate = 2 });

            BankHighlightView today = new LifePresenter(session).Bank()!.Highlight!;

            Assert.False(today.Good);
            Assert.Contains("2 meses", today.Note);
        }

        [Fact]
        public void LoQuePuedesHacer_VaConVerbo_YLoQueNoTeDarianVaApagadoAlFinalConSuRequisito()
        {
            LifeSession session = Worker(monthsInJob: 2);

            IReadOnlyList<BankActionView> actions = new LifePresenter(session).Bank()!.Actions;
            BankActionView loan = actions.Single(a => a.Door == BankDoorView.Credit);

            Assert.True(loan.Locked);
            Assert.Contains("6 meses", loan.Fact);
            Assert.Contains(actions, a => a.Door == BankDoorView.Score && !a.Locked);
            Assert.True(actions.SkipWhile(a => !a.Locked).All(a => a.Locked));
            Assert.All(actions, a => Assert.False(string.IsNullOrWhiteSpace(a.Title) || string.IsNullOrWhiteSpace(a.Fact)));
        }

        [Fact]
        public void ConAntiguedadYPuntaje_ElCreditoSeOfrece()
        {
            var presenter = new LifePresenter(Worker());
            BankActionView loan = presenter.Bank()!.Actions.Single(a => a.Door == BankDoorView.Credit);
            LoanView offer = presenter.Loan()!;

            Assert.False(loan.Locked);
            // El monto más chico que se muestra nunca queda bajo el mínimo del banco.
            Assert.True(presenter.LoanQuote(offer.Amounts[0], offer.Terms[offer.Terms.Count - 1])!.Approved);
        }

        [Fact]
        public void CadaBanco_DiceCuantoCobraCuantoPrestaYQueTeFalta()
        {
            LifeSession session = Worker(string.Empty);
            session.World.Player.Job = null;

            IReadOnlyList<BankOfferView> offers = new LifePresenter(session).BankOffers();
            BankOfferView state = offers.Single(o => o.BankId == "banco.chile.nacional");
            BankOfferView big = offers.Single(o => o.BankId == "banco.chile.pacifico");

            Assert.True(state.IsFree);
            Assert.All(state.Requirements, r => Assert.True(r.Met));
            Assert.False(big.IsFree);
            Assert.NotEmpty(big.LendsLabel);
            Assert.Equal(2, big.Requirements.Count(r => !r.Met));
            Assert.All(offers, o => Assert.Equal(o.CanOpen, o.Requirements.All(r => r.Met)));
        }

        [Fact]
        public void ElPuntaje_DiceCuantoFalta_LoQueSuma_YLoQueYaAbre()
        {
            LifeSession session = Worker();
            session.World.Player.Account!.CreditScore = 614;

            CreditScoreView score = new LifePresenter(session).CreditScore()!;

            Assert.Contains("186", score.NextLabel);
            Assert.Contains("+6", score.Factors[0].PointsLabel);
            Assert.Contains("60", score.LateCostLabel);
            Assert.NotEmpty(score.Opens);
            Assert.All(score.Opens, o => Assert.True(o.Met));
        }
    }
}
