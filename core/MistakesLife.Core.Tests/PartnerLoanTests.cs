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
    /// <summary>
    /// Pedir el crédito de la casa entre los dos (D7b-1d-4), en Chile y Argentina: tu pareja tiene que
    /// aceptar firmar (te contesta por Mensajito) y el banco la revisa igual que a ti. En Chile, sin
    /// matrimonio ni unión civil el banco pide más sueldo.
    /// </summary>
    public class PartnerLoanTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>
        /// Una vida a los 30 en ese país, con celular, trabajo con contrato hace dos años, ese sueldo,
        /// buen puntaje, ahorros para el pie y la primera casa de esa comuna ya elegida.
        /// </summary>
        private static LifeSession WithChosenHome(string country, string communeId, decimal net, decimal money)
        {
            var session = new LifeSession(Content, 7, country);
            session.TimeMachine.Enabled = false;
            World world = session.World;
            // Hasta los 30: el tiempo se detiene al cerrar un mes con decisiones chicas en carta, que se contestan.
            while (world.Player.AgeInWeeks(world.Date) < 30 * GameDate.WeeksPerYear)
            {
                new WeekCycle().AdvanceWeeks(world, (30 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
                while (session.Cards.Count > 0)
                {
                    session.ChooseCard(0, 0);
                }

                if (world.PendingEvents.Count > 0)
                {
                    break;
                }
            }

            while (session.Pending is PendingEvent pending)
            {
                session.Choose(pending.AvailableOptions[0]);
            }

            Character player = world.Player;
            var scope = new EventScope(world, Content, player, null, readOnly: false);
            Effect.Parse("jugador.dar_celular()").Apply(scope);
            Effect.Parse("jugador.instalar_app('app.mensajito')").Apply(scope);
            player.Chats ??= new ChatInbox(world.Journal.Count);
            if (player.Account == null)
            {
                string bank = country == "pais.chile" ? "banco.chile.nacional" : "banco.argentina.patria";
                Effect.Parse($"jugador.abrir_cuenta('{bank}')").Apply(scope);
            }

            player.Account!.CreditScore = 700;
            SetSalary(session, player, net);
            player.Money = money;
            player.Routine = new Routine("libre");
            SaleListing listing = PurchaseRules.Listings(world, Content, player, communeId)[0];
            player.HomePurchase = new HomePurchase(listing.Id, listing.CommuneId, listing.TypeId, listing.UnitPrice, listing.BaseCommonFees, listing.Floor, player.Id, world.Date)
            {
                Stage = HomePurchaseStage.Chosen,
            };
            return session;
        }

        private static LifeSession Argentina(decimal net = 12000000m) => WithChosenHome("pais.argentina", "comuna.la_matanza", net, 150000000m);

        private static LifeSession Chile(decimal net = 2500000m) => WithChosenHome("pais.chile", "comuna.maipu", net, 30000000m);

        private static void SetSalary(LifeSession session, Character person, decimal net, JobKind kind = JobKind.Employee, int months = 24)
        {
            person.Job = new Job(kind, net, 1) { MonthsInJob = months };
            person.LastPayslip = new Payslip(session.World.Date, kind, net, new List<PayslipLine>(), net);
        }

        /// <summary>Le pone a esa vida una pareja con la que vive, que gana eso y le tiene ese cariño y esa confianza.</summary>
        private static Character AddPartner(LifeSession session, decimal net, int affection = 80, int trust = 80)
        {
            World world = session.World;
            Character player = world.Player;
            if (player.PartnerId is int old && world.TryGetCharacter(old, out Character? before))
            {
                before.PartnerId = null;
            }

            var partner = new Character(world.NextCharacterId(), "Camila", "Prueba", Sex.Female, player.BirthDate, new Personality(50, 50, 50, 50, 50), new Stats(80, 80, 50))
            {
                Residence = player.Residence,
            };
            world.AddCharacter(partner);
            player.PartnerId = partner.Id;
            partner.PartnerId = player.Id;
            player.CoupleStage = CoupleStage.LivingTogether;
            partner.CoupleStage = CoupleStage.LivingTogether;
            if (net > 0)
            {
                SetSalary(session, partner, net);
            }

            Relationship feelings = RelationshipRules.Edit(world, partner, player);
            feelings.Affection = affection;
            feelings.Trust = trust;
            return partner;
        }

        /// <summary>Le pregunta a su pareja y avanza hasta que contesta (contestando lo demás).</summary>
        private static void AskAndWait(LifeSession session)
        {
            session.AskMortgagePartner();
            for (int week = 0; week < 3 && PartnerLoanRules.Waiting(session.World.Player); week++)
            {
                session.Advance(1);
                while (session.Pending is PendingEvent pending)
                {
                    session.Choose(pending.AvailableOptions[0]);
                }
            }
        }

        /// <summary>Deja el sueldo del jugador bajo lo que pide el banco solo, y devuelve cuánto gana.</summary>
        private static decimal LowerSalaryBelowNeeded(LifeSession session)
        {
            World world = session.World;
            Character player = world.Player;
            MortgageBankDefinition bank = MortgageRules.Banks(Content, player)[0];
            PurchaseQuote quote = MortgageRules.Quote(world, Content, player, bank, 0.25, 20);
            decimal net = System.Math.Round(PurchaseRules.IncomeNeeded(Content, player, quote) * 0.6m);
            SetSalary(session, player, net);
            return net;
        }

        [Fact]
        public void SinPareja_NoHayAQuienPedirle()
        {
            LifeSession session = Argentina();
            Character player = session.World.Player;
            if (player.PartnerId is int id)
            {
                session.World.GetCharacter(id).PartnerId = null;
                player.PartnerId = null;
            }

            Assert.Null(PartnerLoanRules.Partner(session.World, Content, player));
            Assert.Throws<System.InvalidOperationException>(() => session.AskMortgagePartner());
            Assert.Equal(string.Empty, new LifePresenter(session).HomePay(0.25, 20)!.PartnerLabel);
        }

        [Fact]
        public void SiNoVivenJuntos_OSiNoGana_TampocoSePuede()
        {
            LifeSession session = Argentina();
            Character partner = AddPartner(session, 0);
            partner.WorkStatus = WorkStatus.Unemployed;
            Assert.Null(PartnerLoanRules.Partner(session.World, Content, session.World.Player));

            partner.WorkStatus = WorkStatus.Working;
            Assert.NotNull(PartnerLoanRules.Partner(session.World, Content, session.World.Player));

            session.World.Player.CoupleStage = CoupleStage.Dating;
            partner.CoupleStage = CoupleStage.Dating;
            Assert.Null(PartnerLoanRules.Partner(session.World, Content, session.World.Player));
        }

        [Fact]
        public void SiTeQuiereYConfiaEnTi_AceptaFirmar_TeEscribe_YElBancoApruebaConLosDosSueldos()
        {
            LifeSession session = Argentina();
            Character player = session.World.Player;
            Character partner = AddPartner(session, 5000000m);
            MortgageBankDefinition bank = MortgageRules.Banks(Content, player)[0];

            AskAndWait(session);
            // Los sueldos se fijan después de esperar la respuesta (al pasar las semanas llega otra liquidación).
            decimal net = LowerSalaryBelowNeeded(session);
            SetSalary(session, partner, net);
            session.SetMortgagePartner(false);
            Assert.Equal("renta", MortgageRules.Evaluate(session.World, Content, player, bank, 0.25, 20));
            session.SetMortgagePartner(true);

            Assert.True(player.HomePurchase!.PartnerAgreed);
            Assert.True(player.HomePurchase.WithPartner);
            Assert.Contains(session.World.Journal, j => j.TextKey == PartnerLoanRules.AgreedJournal);
            Assert.NotEmpty(Content.ChatsForJournal(PartnerLoanRules.AgreedJournal));
            Assert.Equal(MortgageRules.Approved, MortgageRules.Evaluate(session.World, Content, player, bank, 0.25, 20));
        }

        [Fact]
        public void SiNoConfiaLoSuficiente_DiceQueNo_YHayQueEsperarParaVolverAPreguntar()
        {
            LifeSession session = Argentina();
            Character player = session.World.Player;
            AddPartner(session, 5000000m, affection: 80, trust: 20);

            AskAndWait(session);

            Assert.False(player.HomePurchase!.PartnerAgreed);
            Assert.False(player.HomePurchase.WithPartner);
            Assert.Contains(session.World.Journal, j => j.TextKey == PartnerLoanRules.RefusedJournal);
            Assert.NotEmpty(Content.ChatsForJournal(PartnerLoanRules.RefusedJournal));
            Assert.False(PartnerLoanRules.CanAsk(session.World, Content, player));
            Assert.Throws<System.InvalidOperationException>(() => session.SetMortgagePartner(true));
            Assert.StartsWith("✗ Camila", new LifePresenter(session).HomePay(0.25, 20)!.PartnerLabel);

            for (int week = 0; week < PartnerLoanRules.Definition(Content, player)!.RetryWeeks; week++)
            {
                session.Advance(1);
                while (session.Pending is PendingEvent pending)
                {
                    session.Choose(pending.AvailableOptions[0]);
                }
            }

            Assert.True(PartnerLoanRules.CanAsk(session.World, Content, player));
        }

        [Fact]
        public void ElBancoRevisaATuPareja_ConDeudasOSinContrato_DiceQueNoPorLaPareja()
        {
            LifeSession session = Argentina();
            Character player = session.World.Player;
            Character partner = AddPartner(session, 5000000m);
            AskAndWait(session);
            MortgageBankDefinition bank = MortgageRules.Banks(Content, player)[0];
            Assert.Equal(MortgageRules.Approved, MortgageRules.Evaluate(session.World, Content, player, bank, 0.25, 20));

            partner.Delinquent = true;
            Assert.Equal("pareja", MortgageRules.Evaluate(session.World, Content, player, bank, 0.25, 20));
            Assert.Equal("deudas", PartnerLoanRules.Problem(session.World, Content, player));

            partner.Delinquent = false;
            SetSalary(session, partner, 5000000m, JobKind.Informal);
            Assert.Equal("contrato", PartnerLoanRules.Problem(session.World, Content, player));

            SetSalary(session, partner, 5000000m, JobKind.Employee, months: 2);
            Assert.Equal("antiguedad", PartnerLoanRules.Problem(session.World, Content, player));

            // Pedirlo solo con tu sueldo vuelve a dejar a tu pareja fuera de la revisión.
            session.SetMortgagePartner(false);
            Assert.Equal(MortgageRules.Approved, MortgageRules.Evaluate(session.World, Content, player, bank, 0.25, 20));
        }

        [Fact]
        public void Chile_SinUnionCivil_ElBancoPideMasSueldo_YCasadosBastaConLoDeTuPareja()
        {
            LifeSession session = Chile();
            World world = session.World;
            Character player = world.Player;
            Character partner = AddPartner(session, 1000000m);
            AskAndWait(session);
            decimal uf = PurchaseRules.UnitValue(world, Content, player);
            SetSalary(session, player, 40 * uf);
            SetSalary(session, partner, 20 * uf);
            // Sin unión de verdad: según el azar de la vida, el jugador pudo haberse casado antes.
            player.SpouseId = null;
            player.UnionTypeId = null;

            // Sin unión: tú desde 50 UF y entre los dos desde 70 UF (codeudor no relacionado).
            Assert.Equal("renta", PartnerLoanRules.Problem(world, Content, player));
            Assert.Contains("unión civil", new LifePresenter(session).HomePay(0.2, 25)!.PartnerNote);

            // Casados (o con unión civil): basta con que tu pareja gane desde 16 UF.
            player.SpouseId = partner.Id;
            player.UnionTypeId = "union.chile.auc";
            partner.SpouseId = player.Id;
            partner.UnionTypeId = "union.chile.auc";
            Assert.Null(PartnerLoanRules.Problem(world, Content, player));
            Assert.Equal(string.Empty, new LifePresenter(session).HomePay(0.2, 25)!.PartnerNote);
        }

        [Fact]
        public void Chile_TambienSePuedePedirEntreLosDos()
        {
            LifeSession session = Chile();
            AddPartner(session, 1500000m);

            HomePayView pay = new LifePresenter(session).HomePay(0.2, 25)!;

            Assert.Contains("Camila", pay.PartnerLabel);
            Assert.Equal("preguntar", pay.PartnerAction);
            Assert.Contains(pay.PartnerReview, r => r.Label.Contains("DICOM"));
        }

        [Fact]
        public void LaPantalla_VaDePreguntarAEsperarAFirmar_YNoSeCambiaMientrasLosBancosRevisan()
        {
            LifeSession session = Argentina();
            var presenter = new LifePresenter(session);
            AddPartner(session, 5000000m);

            Assert.Equal("preguntar", presenter.HomePay(0.25, 20)!.PartnerAction);
            presenter.MortgagePartnerAction("preguntar");
            HomePayView waiting = presenter.HomePay(0.25, 20)!;
            Assert.Contains("Mensajito", waiting.PartnerLabel);
            Assert.Equal(string.Empty, waiting.PartnerAction);

            AskAndWaitOnly(session);
            HomePayView signed = presenter.HomePay(0.25, 20)!;
            Assert.True(signed.WithPartner);
            Assert.Equal("quitar", signed.PartnerAction);
            Assert.Contains(signed.Requirements, r => r.Label.Contains("Entre los dos"));

            presenter.RequestMortgage(0.25, 20);
            Assert.Equal(string.Empty, presenter.HomePay()!.PartnerAction);
            Assert.Throws<System.InvalidOperationException>(() => session.SetMortgagePartner(false));
        }

        [Fact]
        public void LoQueContestoTuPareja_SeGuardaYSeCarga()
        {
            LifeSession session = Argentina();
            AddPartner(session, 5000000m);
            AskAndWait(session);

            HomePurchase again = LifeSession.Load(Content, session.SaveToText()).World.Player.HomePurchase!;

            Assert.True(again.WithPartner);
            Assert.True(again.PartnerAgreed);
            Assert.Equal(session.World.Player.HomePurchase!.PartnerAnswerDate, again.PartnerAnswerDate);
        }

        [Fact]
        public void TodoBancoQueDiceQueNoPorTuPareja_TieneSuCorreo_EnLosDosPaises()
        {
            foreach (string bank in new[] { "banco.chile.nacional", "banco.chile.pacifico", "banco.argentina.patria", "banco.argentina.porteno", "banco.argentina.plata" })
            {
                string journal = MortgageRules.Journal(bank, "pareja");
                Assert.NotEqual(journal, Content.Text(journal, "es"));
                Assert.NotEmpty(Content.MailsForJournal(journal));
            }
        }

        /// <summary>Avanza (contestando lo demás) hasta que la pareja contesta lo que ya se le preguntó.</summary>
        private static void AskAndWaitOnly(LifeSession session)
        {
            for (int week = 0; week < 3 && PartnerLoanRules.Waiting(session.World.Player); week++)
            {
                session.Advance(1);
                while (session.Pending is PendingEvent pending)
                {
                    session.Choose(pending.AvailableOptions[0]);
                }
            }
        }
    }
}
