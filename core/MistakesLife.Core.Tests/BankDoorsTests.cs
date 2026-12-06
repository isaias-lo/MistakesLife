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
    /// D15-3h3: tu banco con vida. Arriba una tarjeta con tu nombre y el nivel de tu tarjeta de
    /// crédito (bloqueada si caes en mora), debajo las puertas del banco con un dato de hoy cada
    /// una, y el puntaje como un dial con sus tramos.
    /// </summary>
    public class BankDoorsTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una vida en Chile a los 26 años, con contrato, sin deudas y cuenta en el Banco Pacífico.</summary>
        private static LifeSession Worker()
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
            player.Job = new Job(JobKind.Employee, net, 1) { MonthsInJob = 12 };
            player.LastPayslip = new Payslip(world.Date, JobKind.Employee, net, new List<PayslipLine>(), net);
            Effect.Parse("jugador.abrir_cuenta('banco.chile.pacifico')").Apply(new EventScope(world, Content, player, null, readOnly: false));
            player.Account!.CreditScore = 650;
            return session;
        }

        [Fact]
        public void LaTarjetaDelBanco_LlevaTuNombre_YSinTarjetaDeCreditoEsDeDebito()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;

            BankView bank = new LifePresenter(session).Bank()!;

            Assert.Equal(player.FirstName + " " + player.LastName, bank.HolderName);
            Assert.Equal(-1, bank.CardTier);
            Assert.Empty(bank.CardName);
            Assert.False(bank.CardBlocked);
        }

        [Fact]
        public void ConLaGold_LaTarjetaDiceGold_YSuNivelEsElSegundo()
        {
            LifeSession session = Worker();
            session.RequestCard("tarjeta.chile.gold");

            BankView bank = new LifePresenter(session).Bank()!;

            Assert.Equal("Gold", bank.CardName);
            Assert.Equal(1, bank.CardTier);
            Assert.Contains(bank.Doors, d => d.Id == BankDoorView.Credit && d.Fact.Contains("Tarjeta Gold"));
        }

        [Fact]
        public void EnDicom_LaTarjetaQuedaBloqueada_YNoPasa()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            session.RequestCard("tarjeta.chile.clasica");
            player.Delinquent = true;

            BankView bank = new LifePresenter(session).Bank()!;

            Assert.True(bank.CardBlocked);
            Assert.True(CreditCardRules.Blocked(player));
            Assert.False(CreditCardRules.CanCharge(Content, player, 1000m));
            Assert.True(bank.Doors.Single(d => d.Id == BankDoorView.Credit).Bad);
            Assert.True(bank.Doors.Single(d => d.Id == BankDoorView.Score).Bad);
            Assert.EndsWith(" · en DICOM", bank.Doors.Single(d => d.Id == BankDoorView.Score).Fact);
        }

        [Fact]
        public void ConUnaCuotaAtrasada_TambienSeBloquea_YLaPuertaDiceCuantoDebes()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            session.RequestCard("tarjeta.chile.clasica");
            Effect.Parse("jugador.endeudarse('deuda.chile.consumo', 500000)").Apply(new EventScope(session.World, Content, player, null, readOnly: false));
            player.Debts[0].MonthsLate = 1;

            BankView bank = new LifePresenter(session).Bank()!;

            Assert.True(bank.CardBlocked);
            BankDoorView credit = bank.Doors.Single(d => d.Id == BankDoorView.Credit);
            Assert.True(credit.Bad);
            Assert.StartsWith("Debes $", credit.Fact);
            Assert.Contains("atrasadas", credit.Fact);
        }

        [Fact]
        public void LasPuertas_TraenUnDatoDeHoyCadaUna()
        {
            LifeSession session = Worker();
            var presenter = new LifePresenter(session);

            BankView bank = presenter.Bank()!;
            CreditScoreView score = presenter.CreditScore()!;

            Assert.Equal(BankDoorView.Movements, bank.Doors[0].Id);
            Assert.Equal(BankDoorView.Statement, bank.Doors[1].Id);
            Assert.All(bank.Doors, d => Assert.False(string.IsNullOrWhiteSpace(d.Title)));
            Assert.All(bank.Doors, d => Assert.False(string.IsNullOrWhiteSpace(d.Fact)));
            Assert.Equal(score.Score + " · " + score.Phrase, bank.Doors.Single(d => d.Id == BankDoorView.Score).Fact);
            Assert.Equal("No debes nada", bank.Doors.Single(d => d.Id == BankDoorView.Credit).Fact);
            Assert.EndsWith(": 1 movimiento", bank.Doors[1].Fact);
            Assert.DoesNotContain(bank.Doors, d => d.Bad);
        }

        [Fact]
        public void ElDialDelPuntaje_TraeLosTramosDelPais_ConSuFrase()
        {
            CreditScoreView score = new LifePresenter(Worker()).CreditScore()!;

            Assert.Equal(new[] { 1, 400, 600, 800 }, score.BandStarts);
            Assert.Equal(score.BandStarts.Count, score.BandPhrases.Count);
            Assert.Equal(score.Phrase, score.BandPhrases[score.Band]);
            Assert.All(score.BandPhrases, p => Assert.False(string.IsNullOrWhiteSpace(p)));
        }
    }
}
