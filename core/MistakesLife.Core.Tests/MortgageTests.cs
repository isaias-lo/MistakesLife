using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>Comprar casa, parte 1c (D7b): "¿Cómo la pagas?", al contado o con la preaprobación de los bancos.</summary>
    public class MortgageTests
    {
        private const string Nacional = "banco.chile.nacional";

        private const string Pacifico = "banco.chile.pacifico";

        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>
        /// Una vida en Chile a los 30 años, con celular, Mensajito, un trabajo con contrato de dos años,
        /// ese sueldo líquido, esa plata y una casa de Maipú ya elegida (vista y "me la quedo").
        /// </summary>
        private static LifeSession WithChosenHome(decimal net = 2500000m, decimal money = 30000000m, int monthsInJob = 24, JobKind kind = JobKind.Employee)
        {
            var session = new LifeSession(Content, 7, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (30 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            while (session.Pending is PendingEvent pending)
            {
                session.Choose(pending.AvailableOptions[0]);
            }

            Character player = world.Player;
            var scope = new EventScope(world, Content, player, null, readOnly: false);
            Effect.Parse("jugador.dar_celular()").Apply(scope);
            Effect.Parse("jugador.instalar_app('app.mensajito')").Apply(scope);
            player.Chats ??= new ChatInbox(world.Journal.Count);
            // Una cuenta con buen historial de pagos (el puntaje que piden los bancos grandes).
            Effect.Parse("jugador.abrir_cuenta('banco.chile.nacional')").Apply(scope);
            player.Account!.CreditScore = 700;
            player.Money = money;
            player.Job = new Job(kind, net, 1) { MonthsInJob = monthsInJob };
            player.LastPayslip = new Payslip(world.Date, kind, net, new List<PayslipLine>(), net);
            player.Routine = new Life.Routine("libre");
            SaleListing listing = PurchaseRules.Listings(world, Content, player, "comuna.maipu")[0];
            player.HomePurchase = new HomePurchase(listing.Id, listing.CommuneId, listing.TypeId, listing.UnitPrice, listing.BaseCommonFees, listing.Floor, player.Id, world.Date)
            {
                Stage = HomePurchaseStage.Chosen,
            };
            return session;
        }

        private static MortgageBankDefinition BankFor(LifeSession session, string id) =>
            MortgageRules.Banks(Content, session.World.Player).First(b => b.BankId == id);

        private static string Evaluate(LifeSession session, string bankId) =>
            MortgageRules.Evaluate(session.World, Content, session.World.Player, BankFor(session, bankId), 0.2, 25);

        [Fact]
        public void Chile_TieneDosBancosQueDanHipotecario_ConSuTasa()
        {
            LifeSession session = WithChosenHome();
            IReadOnlyList<MortgageBankDefinition> banks = MortgageRules.Banks(Content, session.World.Player);

            Assert.Equal(new[] { Nacional, Pacifico }, banks.Select(b => b.BankId));
            Assert.All(banks, b => Assert.InRange(b.AnnualRate, 0.03, 0.06));
            Assert.True(BankFor(session, Pacifico).NeedsContract);
        }

        [Fact]
        public void ConPlataDeSobra_LaPagaAlContado_YQuedaDecidida()
        {
            LifeSession session = WithChosenHome(money: 500000000m);
            Character player = session.World.Player;

            Assert.True(MortgageRules.CanPayCash(session.World, Content, player));
            session.PayHomeCash();

            Assert.Equal(HomePurchaseStage.Financed, player.HomePurchase!.Stage);
            Assert.Equal(MortgageRules.Cash, player.HomePurchase.PaidWith);
        }

        [Fact]
        public void SinPlataSuficiente_NoSePuedePagarAlContado()
        {
            LifeSession session = WithChosenHome(money: 10000000m);

            Assert.False(MortgageRules.CanPayCash(session.World, Content, session.World.Player));
            Assert.Throws<System.InvalidOperationException>(() => session.PayHomeCash());
        }

        [Fact]
        public void PedirPreaprobacion_LesPideATodosLosBancos_YContestanEnUnaODosSemanas()
        {
            LifeSession session = WithChosenHome();
            Character player = session.World.Player;
            GameDate asked = session.World.Date;

            session.RequestMortgage(0.2, 25);

            HomePurchase purchase = player.HomePurchase!;
            Assert.Equal(0.2, purchase.DownShare);
            Assert.Equal(25, purchase.Years);
            Assert.Equal(new[] { Nacional, Pacifico }, purchase.Requests.Select(r => r.BankId));
            Assert.All(purchase.Requests, r => Assert.InRange(r.AnswerDate.WeeksSince(asked), 1, 2));
            Assert.All(purchase.Requests, r => Assert.Null(r.Result));
        }

        [Fact]
        public void ConTodoEnOrden_LosDosBancosAprueban()
        {
            LifeSession session = WithChosenHome();

            Assert.Equal(MortgageRules.Approved, Evaluate(session, Nacional));
            Assert.Equal(MortgageRules.Approved, Evaluate(session, Pacifico));
        }

        [Fact]
        public void ElBanco_DiceQueNo_ConSuMotivo()
        {
            LifeSession late = WithChosenHome();
            late.World.Player.Delinquent = true;
            Assert.Equal("deudas", Evaluate(late, Nacional));

            Assert.Equal("contrato", Evaluate(WithChosenHome(kind: JobKind.Informal), Nacional));
            Assert.Equal("antiguedad", Evaluate(WithChosenHome(monthsInJob: 3), Nacional));
            Assert.Equal("pie", Evaluate(WithChosenHome(money: 0), Nacional));
            Assert.Equal("renta", Evaluate(WithChosenHome(net: 400000m), Nacional));
        }

        [Fact]
        public void ConPocoHistorialDePagos_ElBancoGrandeDiceQueNoPorElPuntaje()
        {
            LifeSession session = WithChosenHome();
            session.World.Player.Account!.CreditScore = 500;

            Assert.Equal(MortgageRules.Approved, Evaluate(session, Nacional));
            Assert.Equal("puntaje", Evaluate(session, Pacifico));
        }

        [Fact]
        public void QuienTrabajaConBoletas_LoApruebaElBancoQueNoPideContrato_YElOtroNo()
        {
            LifeSession session = WithChosenHome(kind: JobKind.Freelance);

            Assert.Equal(MortgageRules.Approved, Evaluate(session, Nacional));
            Assert.Equal("contrato", Evaluate(session, Pacifico));
        }

        [Fact]
        public void ElBancoDeMenorTasa_TieneMenorDividendo()
        {
            LifeSession session = WithChosenHome();
            Character player = session.World.Player;

            PurchaseQuote nacional = MortgageRules.Quote(session.World, Content, player, BankFor(session, Nacional), 0.2, 25);
            PurchaseQuote pacifico = MortgageRules.Quote(session.World, Content, player, BankFor(session, Pacifico), 0.2, 25);

            Assert.True(pacifico.Payment < nacional.Payment);
        }

        [Fact]
        public void LaRespuesta_SeAnotaYLlegaSuCorreo_YSiAprueba_SeDetieneElTiempoEnTuCasa()
        {
            LifeSession session = WithChosenHome();
            Character player = session.World.Player;
            session.RequestMortgage(0.2, 25);

            PendingEvent? moment = null;
            for (int i = 0; i < 4 && moment == null; i++)
            {
                session.Advance(1);
                while (session.Pending is PendingEvent pending)
                {
                    if (pending.EventId == "evento.chile.casa.preaprobado")
                    {
                        moment = pending;
                        break;
                    }

                    session.Choose(pending.AvailableOptions[0]);
                }
            }

            Assert.NotNull(moment);
            Assert.Contains(session.World.Journal, j => j.TextKey.StartsWith("diario.casa.banco.", System.StringComparison.Ordinal) && j.TextKey.EndsWith(".aprobado", System.StringComparison.Ordinal));
            Assert.All(player.HomePurchase!.Requests.Where(r => r.Result != null), r =>
                Assert.NotEmpty(Content.MailsForJournal(MortgageRules.Journal(r.BankId, r.Result!))));
            Assert.Equal(MomentSceneView.Home, new LifePresenter(session).MomentScene()!.Scene);

            // "Seguir con este crédito": el de menor tasa entre los que aprobaron.
            session.Choose(moment!.AvailableOptions[0]);

            Assert.Equal(HomePurchaseStage.Financed, player.HomePurchase.Stage);
            Assert.Equal(MortgageRules.ApprovedBanks(Content, player).First().BankId, player.HomePurchase.PaidWith);
        }

        [Fact]
        public void TodoMotivoDeCadaBanco_TieneSuCorreo()
        {
            LifeSession session = WithChosenHome();
            foreach (MortgageBankDefinition bank in MortgageRules.Banks(Content, session.World.Player))
            {
                foreach (string result in MortgageRules.Refusals.Append(MortgageRules.Approved))
                {
                    Assert.NotEmpty(Content.MailsForJournal(MortgageRules.Journal(bank.BankId, result)));
                }
            }
        }

        [Fact]
        public void MiTecho_ComoLaPagas_MuestraLosBancos_YMientrasRevisanNoSePideOtraVez()
        {
            LifeSession session = WithChosenHome();
            var presenter = new LifePresenter(session);

            Assert.True(presenter.HomeVisit()!.CanPay);
            HomePayView before = presenter.HomePay()!;
            Assert.True(before.CanRequest);
            Assert.All(before.Banks, b => Assert.Equal("sin_pedir", b.State));
            Assert.Contains(before.DownOptions, o => o.Chosen && o.DownShare == 0.2);

            presenter.RequestMortgage(0.3, 20);

            HomePayView after = presenter.HomePay()!;
            Assert.False(after.CanRequest);
            Assert.All(after.Banks, b => Assert.Equal("revisando", b.State));
            Assert.Equal(0.3, after.DownShare);
            Assert.Equal(20, after.Years);
        }

        [Fact]
        public void ElBancoQueDijoQueNo_SePuedeVolverAPedir_ConOtroPie()
        {
            LifeSession session = WithChosenHome(money: 0);
            Character player = session.World.Player;
            session.RequestMortgage(0.2, 25);
            new WeekCycle().AdvanceWeeks(session.World, 2, out _);
            MortgageRules.Answer(session.World, Content, player);
            Assert.All(player.HomePurchase!.Requests, r => Assert.Equal("pie", r.Result));

            player.Money = 30000000m;
            session.RequestMortgage(0.3, 25);

            Assert.All(player.HomePurchase.Requests, r => Assert.Null(r.Result));
        }

        [Fact]
        public void LasPreaprobaciones_SeGuardanYSeCargan()
        {
            LifeSession session = WithChosenHome();
            Character player = session.World.Player;
            session.RequestMortgage(0.3, 20);
            player.HomePurchase!.Requests[0].Result = MortgageRules.Approved;

            HomePurchase again = LifeSession.Load(Content, session.SaveToText()).World.Player.HomePurchase!;

            Assert.Equal(0.3, again.DownShare);
            Assert.Equal(20, again.Years);
            Assert.Equal(player.HomePurchase.Requests.Select(r => r.BankId + r.AnswerDate.TotalWeeks + r.Result), again.Requests.Select(r => r.BankId + r.AnswerDate.TotalWeeks + r.Result));
            Assert.Null(again.PaidWith);
        }
    }
}
