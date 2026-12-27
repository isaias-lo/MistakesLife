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
    /// <summary>D15-3h5b: lo que muestran las tarjetas, el estado de cuenta y el ahorro en la app del banco.</summary>
    public class BankCardsAndSavingsTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private static LifeSession Worker(decimal net = 1000000m, decimal money = 3000000m)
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
            player.Job = new Job(JobKind.Employee, net, 1) { MonthsInJob = 12 };
            player.LastPayslip = new Payslip(world.Date, JobKind.Employee, net, new List<PayslipLine>(), net);
            Effect.Parse("jugador.abrir_cuenta('banco.chile.pacifico')").Apply(new EventScope(world, Content, player, null, readOnly: false));
            player.Money = money;
            player.Account!.CreditScore = 650;
            return session;
        }

        private static CardUseView Use(LifeSession session) => new LifePresenter(session).Cards()!.Use!;

        private static LifeSession WithCard(decimal charged)
        {
            LifeSession session = Worker();
            string id = new LifePresenter(session).Cards()!.Cards.First(c => c.Approved).Id;
            Assert.True(session.RequestCard(id).Approved);
            if (charged > 0)
            {
                Assert.True(CreditCardRules.Charge(session.World.Date, Content, session.World.Player, "movimiento.compra", charged));
            }

            return session;
        }

        [Fact]
        public void LaPila_DiceElEstadoDeCadaTarjeta()
        {
            CardsView cards = new LifePresenter(WithCard(0)).Cards()!;

            Assert.Equal("La tuya", cards.Cards.Single(c => c.IsYours).StateLabel);
            Assert.All(cards.Cards.Where(c => c.Approved), c => Assert.Equal("Puedes pedirla", c.StateLabel));
            Assert.All(cards.Cards.Where(c => c.Tier < cards.Cards.Single(y => y.IsYours).Tier), c => Assert.Equal("Más simple que la tuya", c.StateLabel));
        }

        [Fact]
        public void EstadoDeCuenta_TodoOElMinimo_CadaUnoConLoBuenoYLoMalo()
        {
            LifeSession session = WithCard(300000m);

            CardUseView use = Use(session);

            Assert.Equal("$300.000", use.Pay!.DueLabel);
            Assert.StartsWith("Usaste $300.000 de ", use.UsedLabel);
            Assert.InRange(use.UsedShare, 0.01f, 0.99f);
            Assert.Equal("Cero interés", use.Pay.FullGain);
            Assert.Equal("Te quedan $2.700.000 en la cuenta", use.Pay.FullLoss);
            Assert.StartsWith("Quedas debiendo $", use.Pay.MinimumLoss);
            Assert.Contains("meses y pagas", use.Pay.Projection);
        }

        [Fact]
        public void PagandoSiempreElMinimo_LaCuentaCalzaConLoQueCobraElBanco()
        {
            LifeSession session = WithCard(300000m);
            Character player = session.World.Player;
            DebtTypeDefinition type = Content.GetCountry("pais.chile").Economy!.Debts!.Type("deuda.chile.tarjeta")!;
            double index = session.World.EconomyOf("pais.chile")!.PriceIndex;
            decimal minimum = DebtSystem.MinimumPayment(300000m, type, index);
            decimal balance = 300000m - minimum;
            decimal paid = minimum;
            int months = 1;
            for (; balance > 0; months++)
            {
                balance = System.Math.Round(balance * (1 + (decimal)DebtSystem.MonthlyRate(type.AnnualRate)), System.MidpointRounding.AwayFromZero);
                decimal pay = DebtSystem.MinimumPayment(balance, type, index);
                balance -= pay;
                paid += pay;
            }

            Assert.True(paid > 300000m);
            Assert.Contains("en " + months + " meses", Use(session).Pay!.Projection);
            Assert.Equal(3000000m, player.Money);
        }

        [Fact]
        public void SinNadaCargado_IgualDiceQueGanaYQuePierdeCadaForma()
        {
            CardPayView pay = Use(WithCard(0)).Pay!;

            Assert.Empty(pay.DueLabel);
            Assert.Empty(pay.Projection);
            Assert.NotEmpty(pay.FullLoss);
            Assert.NotEmpty(pay.MinimumGain);
            Assert.NotEmpty(pay.MinimumLoss);
        }

        [Fact]
        public void MetaDeEmergencia_DiceCuantosMesesVives()
        {
            LifeSession session = Worker(money: 4000000m);
            var presenter = new LifePresenter(session);
            session.World.Player.LastExpenses = new List<PayslipLine> { new PayslipLine("supermercado", 500000m) };
            SavingsGoalKindView kind = presenter.Savings()!.NewGoals.First(g => g.Id == "meta.emergencia");
            Assert.True(presenter.OpenSavingsGoal(kind.Id, kind.ProductId).Opened);
            int goal = presenter.Savings()!.Goals.Single().Id;
            Assert.Empty(presenter.Savings()!.Goals.Single().MonthsLabel);

            Assert.True(presenter.SaveInGoal(goal, 2600000m).Opened);

            Assert.Equal("Si pierdes la pega, hoy vives 5 meses con esto.", presenter.Savings()!.Goals.Single().MonthsLabel);
        }

        [Fact]
        public void DondeGuardar_ComparaLoQueGanaCadaUno_SinContarDias()
        {
            SavingsView savings = new LifePresenter(Worker()).Savings()!;

            Assert.Equal(1f, savings.Products.Max(p => p.GainShare));
            Assert.StartsWith("La diferencia es de $", savings.DifferenceLabel);
            Assert.All(savings.Products, p =>
            {
                Assert.StartsWith("+$", p.GainLabel);
                Assert.DoesNotContain("día", p.Note + string.Join(" ", p.Gains) + string.Join(" ", p.Losses));
            });
        }

        [Fact]
        public void MetaNueva_DiceSiTeAlcanzaHoy()
        {
            SavingsView rich = new LifePresenter(Worker(money: 90000000m)).Savings()!;

            Assert.Equal("Te alcanza hoy.", rich.NewGoals.First(g => g.Id == "meta.pie_casa").ReachLabel);
        }
    }
}
