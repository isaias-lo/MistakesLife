using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>Comprar casa, parte 1c2 (D7b): si no alcanza el pie, la ayuda de la familia y la meta de ahorro.</summary>
    public class DownPaymentHelpTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>
        /// Una vida en Chile a los 30 años, con celular, Mensajito, cuenta en el banco, un trabajo con
        /// contrato, esa plata y una casa de Maipú ya elegida. Su mamá trabaja con ese sueldo y lo quiere así.
        /// </summary>
        private static LifeSession WithChosenHome(decimal money = 0m, int motherAffection = 90, decimal motherNet = 1000000m)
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
            Effect.Parse("jugador.abrir_cuenta('banco.chile.nacional')").Apply(scope);
            player.Account!.CreditScore = 700;
            player.Money = money;
            player.Job = new Job(JobKind.Employee, 2500000m, 1) { MonthsInJob = 24 };
            player.LastPayslip = new Payslip(world.Date, JobKind.Employee, 2500000m, new List<PayslipLine>(), 2500000m);
            player.Routine = new Life.Routine("libre");
            SaleListing listing = PurchaseRules.Listings(world, Content, player, "comuna.maipu")[0];
            player.HomePurchase = new HomePurchase(listing.Id, listing.CommuneId, listing.TypeId, listing.UnitPrice, listing.BaseCommonFees, listing.Floor, player.Id, world.Date)
            {
                Stage = HomePurchaseStage.Chosen,
            };

            Character mother = Mother(session);
            mother.WorkStatus = WorkStatus.Working;
            mother.Job = new Job(JobKind.Employee, motherNet, 1);
            mother.LastPayslip = new Payslip(world.Date, JobKind.Employee, motherNet, new List<PayslipLine>(), motherNet);
            RelationshipRules.Edit(world, mother, player).Affection = motherAffection;
            return session;
        }

        private static Character Mother(LifeSession session) => ChatSystem.PeopleAs(session.World, session.World.Player, "madre").First();

        private static decimal Shortfall(LifeSession session) =>
            DownPaymentHelpRules.Shortfall(session.World, Content, session.World.Player, 0.2, 25);

        [Fact]
        public void SinPlataParaElPie_MuestraCuantoFalta_YATuFamiliaParaPedirle()
        {
            LifeSession session = WithChosenHome();
            HomePayView pay = new LifePresenter(session).HomePay(0.2, 25)!;

            Assert.NotNull(pay.ShortLabel);
            HomeHelpView mother = Assert.Single(pay.Family, f => f.PersonId == Mother(session).Id);
            Assert.True(mother.CanAsk);
            Assert.Equal("sin_pedir", mother.State);
            // Tú eliges cuánto: todo lo que falta, la mitad o un cuarto.
            Assert.Equal(new[] { 1, 0.5, 0.25 }, mother.Asks.Select(a => a.Share));
            Assert.True(pay.CanSave);
            Assert.NotNull(pay.SaveLabel);
        }

        [Fact]
        public void ConElPieJunto_NoHaceFaltaAyuda()
        {
            LifeSession session = WithChosenHome(money: 100000000m);
            HomePayView pay = new LifePresenter(session).HomePay(0.2, 25)!;

            Assert.Equal(0, Shortfall(session));
            Assert.Null(pay.ShortLabel);
            Assert.Empty(pay.Family);
            Assert.False(pay.CanSave);
        }

        [Fact]
        public void TuMama_SiTeQuiereHarto_TeDaLoQuePides_SiNoPasaDeCuatroSueldosSuyos()
        {
            LifeSession session = WithChosenHome(motherAffection: 90, motherNet: 1000000m);
            Character mother = Mother(session);

            Assert.Equal(4000000m, DownPaymentHelpRules.Offer(session.World, Content, session.World.Player, mother, 4000000m));
            Assert.Equal(1500000m, DownPaymentHelpRules.Offer(session.World, Content, session.World.Player, mother, 1500000m));
            Assert.Equal(0m, DownPaymentHelpRules.Offer(session.World, Content, session.World.Player, mother, 4001000m));
        }

        [Fact]
        public void SiTeQuierePeroNoTanto_LeAlcanzaLaMitad_YSiNoTeQuiere_Nada()
        {
            LifeSession warm = WithChosenHome(motherAffection: 60);
            Assert.Equal(2000000m, DownPaymentHelpRules.Offer(warm.World, Content, warm.World.Player, Mother(warm), 2000000m));
            Assert.Equal(0m, DownPaymentHelpRules.Offer(warm.World, Content, warm.World.Player, Mother(warm), 3000000m));

            LifeSession cold = WithChosenHome(motherAffection: 30);
            Assert.Equal(0m, DownPaymentHelpRules.Offer(cold.World, Content, cold.World.Player, Mother(cold), 100000m));
        }

        [Fact]
        public void SinPega_NoTieneDeDondeDarte()
        {
            LifeSession session = WithChosenHome();
            Character mother = Mother(session);
            mother.Job = null;
            mother.LastPayslip = null;
            mother.WorkStatus = WorkStatus.Unemployed;

            Assert.Equal(0m, DownPaymentHelpRules.Offer(session.World, Content, session.World.Player, mother, 50000000m));
        }

        [Fact]
        public void LePides_ContestaEnUnaSemana_LlegaLaPlata_YTeEscribePorMensajito()
        {
            // Con 3 millones de sueldo, a tu mamá le alcanza para un cuarto de lo que falta (12 millones como mucho).
            LifeSession session = WithChosenHome(motherNet: 3000000m);
            Character player = session.World.Player;
            Character mother = Mother(session);
            var presenter = new LifePresenter(session);

            presenter.AskFamilyForDownPayment(mother.Id, 0.25, 0.2, 25);

            FamilyHelpRequest request = player.HomePurchase!.FamilyHelp.Single();
            Assert.Equal("madre", request.Role);
            Assert.Equal(1, request.AnswerDate.WeeksSince(session.World.Date));
            Assert.Contains(presenter.HomePay(0.2, 25)!.Family, f => f.PersonId == mother.Id && f.State == "pensando" && !f.CanAsk);
            Assert.Throws<System.InvalidOperationException>(() => presenter.AskFamilyForDownPayment(mother.Id, 0.25, 0.2, 25));

            // La semana de la respuesta pasa entera (contesta en esa semana) y su mensaje llega la siguiente.
            for (int i = 0; i < 3; i++)
            {
                session.Advance(1);
                while (session.Pending is PendingEvent pending)
                {
                    session.Choose(pending.AvailableOptions[0]);
                }
            }

            Assert.Equal(request.Asked, request.Amount);
            Assert.Contains(player.Account!.Movements, m => m.Id == DownPaymentHelpRules.GiftMovement && m.Amount == request.Amount);
            Assert.Contains(session.World.Journal, j => j.TextKey == DownPaymentHelpRules.Journal("madre", "si"));
            Assert.Contains(player.Chats!.With(mother.Id)!.Messages, m => m.TextKey == "chat.chile.ayuda_pie.madre.si");
            Assert.Contains(presenter.HomePay(0.2, 25)!.Family, f => f.PersonId == mother.Id && f.State == "ayudo" && !f.CanAsk);
        }

        [Fact]
        public void SiNoPuedeConTodo_TeDiceQueNo_YLePuedesPedirMenos()
        {
            LifeSession session = WithChosenHome(motherNet: 1000000m);
            Character player = session.World.Player;
            Character mother = Mother(session);
            session.AskFamilyForDownPayment(mother.Id, 1, 0.2, 25);
            new WeekCycle().AdvanceWeeks(session.World, 1, out _);
            DownPaymentHelpRules.Answer(session.World, Content, player);

            Assert.Equal(0m, player.HomePurchase!.FamilyHelp.Single().Amount);
            Assert.Contains(session.World.Journal, j => j.TextKey == DownPaymentHelpRules.Journal("madre", "no"));
            HomeHelpView again = new LifePresenter(session).HomePay(0.2, 25)!.Family.Single(f => f.PersonId == mother.Id);
            Assert.Equal("no_pudo", again.State);
            Assert.True(again.CanAsk);

            session.AskFamilyForDownPayment(mother.Id, 0.25, 0.2, 25);
            Assert.Equal(2, player.HomePurchase.FamilyHelp.Count);
        }

        [Fact]
        public void TodaRespuestaDeLaFamilia_LlegaPorMensajito()
        {
            DownPaymentHelpDefinition help = Content.GetCountry("pais.chile").Economy!.Housing!.Purchase!.DownPaymentHelp!;
            foreach (string role in help.Roles)
            {
                foreach (string result in DownPaymentHelpRules.Results)
                {
                    Assert.NotEmpty(Content.ChatsForJournal(DownPaymentHelpRules.Journal(role, result)));
                }
            }
        }

        [Fact]
        public void MetaDeAhorro_SeAbrePorLoQueFalta_YDiceEnCuantosMesesLlegas()
        {
            LifeSession session = WithChosenHome();
            Character player = session.World.Player;
            decimal shortfall = Shortfall(session);

            Assert.Equal((int)System.Math.Ceiling(shortfall / (2500000m * 0.2m)), DownPaymentHelpRules.MonthsToSave(Content, player, shortfall));
            session.SaveForDownPayment(0.2, 25);

            SavingsGoal goal = DownPaymentHelpRules.Goal(Content, player)!;
            Assert.Equal("meta.pie_casa", goal.KindId);
            Assert.InRange(SavingsRules.TargetToday(session.World, player, goal), shortfall - 1, shortfall + 1);
            Assert.False(new LifePresenter(session).HomePay(0.2, 25)!.CanSave);
        }

        [Fact]
        public void LosPedidosALaFamilia_SeGuardanYSeCargan()
        {
            LifeSession session = WithChosenHome();
            Character mother = Mother(session);
            session.AskFamilyForDownPayment(mother.Id, 0.5, 0.2, 25);
            session.World.Player.HomePurchase!.FamilyHelp[0].Amount = 3000000m;

            HomePurchase again = LifeSession.Load(Content, session.SaveToText()).World.Player.HomePurchase!;

            FamilyHelpRequest saved = Assert.Single(again.FamilyHelp);
            Assert.Equal(mother.Id, saved.PersonId);
            Assert.Equal("madre", saved.Role);
            Assert.Equal(3000000m, saved.Amount);
            Assert.Equal(session.World.Player.HomePurchase.FamilyHelp[0].Asked, saved.Asked);
        }
    }
}
