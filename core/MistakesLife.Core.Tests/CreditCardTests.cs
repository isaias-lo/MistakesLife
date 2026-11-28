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
    /// D6-2c: la tarjeta de crédito se pide en tu banco. Cada tarjeta pide un sueldo y un puntaje,
    /// y su cupo sale de tu sueldo. El banco te dice que sí o que no con el motivo.
    /// </summary>
    public class CreditCardTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>
        /// Una vida en Chile a los 26 años con cuenta en ese banco, un trabajo con contrato de ese
        /// sueldo líquido (en dinero de los paquetes, que se pasa al de ese año), sin deudas y con buen puntaje.
        /// </summary>
        private static LifeSession Worker(decimal net = 1000000m, string bank = "banco.chile.pacifico", int score = 650)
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
            net = PayrollCalculator.ToToday(net, world.EconomyOf("pais.chile")!.PriceIndex);
            player.Job = new Job(JobKind.Employee, net, 1) { MonthsInJob = 12 };
            player.LastPayslip = new Payslip(world.Date, JobKind.Employee, net, new List<PayslipLine>(), net);
            Effect.Parse($"jugador.abrir_cuenta('{bank}')").Apply(new EventScope(world, Content, player, null, readOnly: false));
            Assert.Equal(bank, player.Account!.BankId);
            player.Account.CreditScore = score;
            return session;
        }

        [Fact]
        public void CadaBanco_DaSusTarjetas()
        {
            Assert.Equal(
                new[] { "tarjeta.chile.clasica" },
                Worker(bank: "banco.chile.tapp").CardOffers()!.Select(o => o.CardId));
            Assert.Equal(
                new[] { "tarjeta.chile.clasica", "tarjeta.chile.gold" },
                Worker(bank: "banco.chile.nacional").CardOffers()!.Select(o => o.CardId));
            Assert.Equal(4, Worker().CardOffers()!.Count);
        }

        [Fact]
        public void Pedirla_QuedaEnLaCuenta_ConUnCupoQueSaleDelSueldo()
        {
            LifeSession session = Worker(net: 1000000m);
            Character player = session.World.Player;
            decimal money = player.Money;

            BankAnswerView answer = new LifePresenter(session).RequestCard("tarjeta.chile.clasica");

            Assert.True(answer.Opened);
            Assert.Equal("tarjeta.chile.clasica", player.Account!.Card);
            Assert.Equal(Limit(player, 1.5m), player.Account.CardLimit);
            // Una tarjeta no es plata: no llega nada a la cuenta ni queda deuda.
            Assert.Equal(money, player.Money);
            Assert.Empty(player.Debts);
            Assert.True(player.HasFlag(CreditCardRules.Flag));
            Assert.Contains(session.World.Journal, j => j.TextKey == "diario.chile.banco.tarjeta_aprobada");
            Assert.Contains(MoneyText(Limit(player, 1.5m)), answer.Message);
        }

        [Fact]
        public void SueldoBajoParaLaGold_DiceQueNo_ConLoQuePide()
        {
            LifeSession session = Worker(net: 600000m, bank: "banco.chile.nacional");
            var presenter = new LifePresenter(session);

            CardOffer gold = session.CardOffers()!.Single(o => o.CardId == "tarjeta.chile.gold");

            Assert.Equal(CreditCardRules.Refusal.Income, gold.Refusal);
            Assert.True(session.CardOffers()!.Single(o => o.CardId == "tarjeta.chile.clasica").Approved);
            CardOfferView view = presenter.Cards()!.Cards.Single(c => c.Id == "tarjeta.chile.gold");
            Assert.False(view.Approved);
            Assert.StartsWith("Esta tarjeta pide un sueldo de $", view.Reason);
            Assert.False(presenter.RequestCard("tarjeta.chile.gold").Opened);
            Assert.Null(session.World.Player.Account!.Card);
        }

        [Fact]
        public void PuntajeBajo_Dicom_Atrasos_YSinContrato_DicenQueNo()
        {
            LifeSession session = Worker(score: 500);
            Character player = session.World.Player;
            Assert.Equal(CreditCardRules.Refusal.Score, Check(session).Refusal);
            Assert.Equal("Tu puntaje es 500 y esta tarjeta pide 600.", new LifePresenter(session).Cards()!.Cards[0].Reason);

            player.Account!.CreditScore = 650;
            player.Job = new Job(JobKind.Informal, player.Job!.BaseSalary, 1) { MonthsInJob = 24 };
            Assert.Equal(CreditCardRules.Refusal.NoIncome, Check(session).Refusal);

            player.Job = new Job(JobKind.Employee, player.LastPayslip!.Net, 1) { MonthsInJob = 12 };
            var late = new Debt("deuda.chile.consumo", 500000m, 12, 1) { MonthsLate = 1 };
            player.AddDebt(late);
            Assert.Equal(CreditCardRules.Refusal.Late, Check(session).Refusal);

            player.Delinquent = true;
            Assert.Equal(CreditCardRules.Refusal.Registry, Check(session).Refusal);
            Assert.Contains("DICOM", new LifePresenter(session).Cards()!.Cards[0].Reason);
        }

        [Fact]
        public void ConUnaTarjeta_SePuedeSubirANivel_PeroNoBajar()
        {
            LifeSession session = Worker(net: 1000000m);
            Character player = session.World.Player;
            session.RequestCard("tarjeta.chile.clasica");

            CardsView cards = new LifePresenter(session).Cards()!;
            Assert.StartsWith("Tienes la tarjeta Clásica", cards.CurrentLabel);
            Assert.True(cards.Cards[0].IsYours);
            Assert.Equal("Es la tuya", cards.Cards[0].RequestLabel);
            Assert.Equal("Cambiar a la Gold", cards.Cards[1].RequestLabel);

            Assert.True(session.RequestCard("tarjeta.chile.gold").Approved);
            Assert.Equal("tarjeta.chile.gold", player.Account!.Card);
            Assert.Equal(Limit(player, 2m), player.Account.CardLimit);
            Assert.Equal(CreditCardRules.Refusal.AlreadyHas, session.RequestCard("tarjeta.chile.clasica").Refusal);
            Assert.Equal("tarjeta.chile.gold", player.Account.Card);
        }

        [Fact]
        public void LaTarjeta_QuedaSobreLaMesa_DelColorDeSuNivel()
        {
            LifeSession session = Worker();
            World world = session.World;
            Assert.True(Eval(world, "jugador.tarjeta_nivel == 0"));

            session.RequestCard("tarjeta.chile.clasica");
            Assert.True(Eval(world, "jugador.tarjeta_nivel == 1"));
            session.RequestCard("tarjeta.chile.gold");
            Assert.True(Eval(world, "jugador.tarjeta_nivel == 2"));
        }

        [Fact]
        public void LaTarjeta_SeGuarda()
        {
            LifeSession session = Worker();
            session.RequestCard("tarjeta.chile.gold");

            LifeSession loaded = LifeSession.Load(Content, session.SaveToText());

            Assert.Equal("tarjeta.chile.gold", loaded.World.Player.Account!.Card);
            Assert.Equal(Limit(session.World.Player, 2m), loaded.World.Player.Account.CardLimit);
        }

        [Fact]
        public void LoQuePide_SubeConLosPrecios_YEsRedondo()
        {
            LifeSession session = Worker();
            double index = session.World.EconomyOf("pais.chile")!.PriceIndex;

            foreach (CardOffer offer in session.CardOffers()!)
            {
                Assert.Equal(0m, offer.MinIncome % CreditCardRules.LimitStep);
                Assert.Equal(0m, offer.Limit % CreditCardRules.LimitStep);
            }

            decimal clasica = session.CardOffers()![0].MinIncome;
            Assert.True(clasica <= PayrollCalculator.ToToday(400000m, index));
            Assert.True(clasica > PayrollCalculator.ToToday(400000m, index) - CreditCardRules.LimitStep);
        }

        [Fact]
        public void Cargar_UsaElCupo_YNoPasaDelCupoNiConDicom()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            session.RequestCard("tarjeta.chile.clasica");
            decimal limit = player.Account!.CardLimit;

            Assert.True(CreditCardRules.Charge(session.World.Date, Content, player, CreditCardRules.PurchaseMovement, 100000m));
            Assert.Equal(limit - 100000m, CreditCardRules.Available(Content, player));
            Assert.False(CreditCardRules.Charge(session.World.Date, Content, player, CreditCardRules.PurchaseMovement, limit));
            player.Delinquent = true;
            Assert.False(CreditCardRules.CanCharge(Content, player, 1000m));
            Assert.Equal(100000m, player.Account.CardUnbilled);
        }

        [Fact]
        public void EstadoDeCuenta_PagandoElTotal_SaleDeLaCuentaSinInteres()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            session.RequestCard("tarjeta.chile.clasica");
            CreditCardRules.Charge(session.World.Date, Content, player, CreditCardRules.PurchaseMovement, 100000m);
            player.Money = 500000m;

            CreditCardRules.Bill(session.World, Content, player);

            Assert.Equal(400000m, player.Money);
            Assert.Equal(CreditCardRules.PaymentMovement, player.Account!.Movements.Last().Id);
            Assert.Equal(0m, player.Account.CardUnbilled);
            Assert.Equal(100000m, player.Account.CardStatement);
            Assert.Equal(100000m, player.Account.CardStatementPaid);
            Assert.Empty(player.Debts);
            Assert.Contains("completo", new LifePresenter(session).Cards()!.Use!.StatementLabel);
        }

        [Fact]
        public void EstadoDeCuenta_ConElMinimo_QuedaDeudaRotativaConInteres()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            session.RequestCard("tarjeta.chile.clasica");
            new LifePresenter(session).SetCardPaysFull(false);
            CreditCardRules.Charge(session.World.Date, Content, player, CreditCardRules.PurchaseMovement, 100000m);
            player.Money = 500000m;

            CreditCardRules.Bill(session.World, Content, player);

            Assert.Equal(500000m, player.Money);
            Debt debt = Assert.Single(player.Debts);
            Assert.Equal("deuda.chile.tarjeta", debt.TypeId);
            Assert.Equal(100000m, debt.Balance);
            // Lo que se debe sigue ocupando el cupo.
            Assert.Equal(player.Account!.CardLimit - 100000m, CreditCardRules.Available(Content, player));
            CardUseView use = new LifePresenter(session).Cards()!.Use!;
            Assert.False(use.PaysFull);
            Assert.StartsWith("Debes $100.000 en la tarjeta", use.DebtLabel);
        }

        [Fact]
        public void QuieresPagarElTotal_PeroNoAlcanza_SePagaElMinimo()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            session.RequestCard("tarjeta.chile.clasica");
            CreditCardRules.Charge(session.World.Date, Content, player, CreditCardRules.PurchaseMovement, 300000m);
            player.Money = 50000m;

            CreditCardRules.Bill(session.World, Content, player);

            Assert.Equal(50000m, player.Money);
            Assert.Equal(300000m, Assert.Single(player.Debts).Balance);
            Assert.Contains(session.World.Journal, j => j.TextKey == "diario.chile.banco.tarjeta_minimo");
        }

        [Fact]
        public void LosGastosQueEliges_SeCarganALaTarjeta_YSePaganElMesSiguiente()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            session.RequestCard("tarjeta.chile.clasica");
            ServiceRules.Contract(Content, player, "servicio.personales.normal");
            player.Money += 50000000;
            var presenter = new LifePresenter(session);
            presenter.SetCardExpense("servicio.personales", true);

            AdvanceToNextMonth(session);

            PayslipLine line = player.LastExpenses.Single(l => l.Id == "servicio.personales.normal");
            Assert.Equal(line.Amount, player.Account!.CardUnbilled);
            Assert.DoesNotContain(player.Account.Movements, m => m.Id == "servicio.personales.normal" && m.Date.Month == session.World.Date.Month);
            Assert.Contains(presenter.Cards()!.Use!.Expenses, e => e.Key == "servicio.personales" && e.OnCard);
            Assert.Contains(presenter.Cards()!.Use!.Movements, m => m.Id == "servicio.personales.normal");

            AdvanceToNextMonth(session);

            Assert.Contains(player.Account.Movements, m => m.Id == CreditCardRules.PaymentMovement && m.Amount == -line.Amount);
        }

        [Fact]
        public void LoDeLaTarjeta_SeGuarda()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            session.RequestCard("tarjeta.chile.clasica");
            CreditCardRules.SetExpense(Content, player, "supermercado", true);
            CreditCardRules.SetPaysFull(player, false);
            CreditCardRules.Charge(session.World.Date, Content, player, CreditCardRules.PurchaseMovement, 70000m);

            BankAccount loaded = LifeSession.Load(Content, session.SaveToText()).World.Player.Account!;

            Assert.Contains("supermercado", loaded.CardExpenses);
            Assert.False(loaded.CardPaysFull);
            Assert.Equal(70000m, loaded.CardUnbilled);
            Assert.Equal(CreditCardRules.PurchaseMovement, Assert.Single(loaded.CardMovements).Id);
        }

        [Fact]
        public void ElEventoDeCompra_SeCargaALaTarjeta()
        {
            LifeSession session = Worker();
            World world = session.World;
            Assert.False(Eval(world, "jugador.puede_cargar_tarjeta(100000)"));
            Assert.True(Eval(world, "jugador.puede_pedir_tarjeta"));

            Effect.Parse("jugador.pedir_tarjeta()").Apply(new EventScope(world, Content, world.Player, null, readOnly: false));
            Assert.Equal("tarjeta.chile.clasica", world.Player.Account!.Card);
            Assert.False(Eval(world, "jugador.puede_pedir_tarjeta"));
            Assert.True(Eval(world, "jugador.puede_cargar_tarjeta(100000)"));
            decimal money = world.Player.Money;
            Effect.Parse("jugador.cargar_tarjeta(100000)").Apply(new EventScope(world, Content, world.Player, null, readOnly: false));

            Assert.Equal(money, world.Player.Money);
            Assert.True(world.Player.Account.CardUnbilled > 0);
        }

        [Fact]
        public void SinCuenta_NoHayTarjetas()
        {
            var session = new LifeSession(Content, 5, "pais.chile");

            Assert.Null(session.CardOffers());
            Assert.Null(new LifePresenter(session).Cards());
        }

        /// <summary>El cupo esperado: el sueldo líquido por esas veces, redondeado hacia abajo.</summary>
        private static decimal Limit(Character player, decimal times) =>
            System.Math.Floor(player.LastPayslip!.Net * times / CreditCardRules.LimitStep) * CreditCardRules.LimitStep;

        /// <summary>1.500.000 → "$1.500.000".</summary>
        private static string MoneyText(decimal money) => "$" + money.ToString("#,0", new System.Globalization.NumberFormatInfo { NumberGroupSeparator = "." });

        /// <summary>Avanza hasta pasar la primera semana del mes que viene, eligiendo lo primero en cada momento.</summary>
        private static void AdvanceToNextMonth(LifeSession session)
        {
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
        }

        private static bool Eval(World world, string expression) =>
            Expression.Parse(expression).Evaluate(new EventScope(world, Content, world.Player, null, readOnly: true)).AsBool(expression);

        private static CardOffer Check(LifeSession session) =>
            CreditCardRules.Check(session.World, Content, session.World.Player, "tarjeta.chile.clasica")!;
    }
}
