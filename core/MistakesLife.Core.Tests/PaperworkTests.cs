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
    /// <summary>
    /// Los papeles de la casa en Chile (D7b-2a): la promesa en la notaría con su garantía y sus
    /// cláusulas, la tasación del banco que puede salir baja, el estudio de títulos que puede encontrar
    /// un problema, y "Mis trámites" en Mi Techo.
    /// </summary>
    public class PaperworkTests
    {
        private const string Nacional = "banco.chile.nacional";

        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>
        /// Una vida en Chile a los 30, con celular, Mensajito, trabajo con contrato, esa plata y una casa
        /// de Maipú elegida con su corredor (una persona de verdad), con el crédito del Banco Nacional
        /// ya aceptado: los papeles recién empiezan.
        /// </summary>
        internal static LifeSession WithLoan(decimal money = 30000000m, string? typeForm = null)
        {
            var session = new LifeSession(Content, 7, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (30 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            AnswerAll(session);
            Character player = world.Player;
            var scope = new EventScope(world, Content, player, null, readOnly: false);
            Effect.Parse("jugador.dar_celular()").Apply(scope);
            Effect.Parse("jugador.instalar_app('app.mensajito')").Apply(scope);
            player.Chats ??= new ChatInbox(world.Journal.Count);
            if (player.Account == null)
            {
                Effect.Parse($"jugador.abrir_cuenta('{Nacional}')").Apply(scope);
            }

            player.Account!.CreditScore = 700;
            player.Money = money;
            player.Job = new Job(JobKind.Employee, 3000000m, 1) { MonthsInJob = 24 };
            player.LastPayslip = new Payslip(world.Date, JobKind.Employee, 3000000m, new List<PayslipLine>(), 3000000m);
            player.Routine = new Life.Routine("libre");
            SaleListing listing = PurchaseRules.Listings(world, Content, player, "comuna.maipu")
                .First(l => typeForm == null || HousingRules.FormOf(Content, player, l.TypeId) == typeForm);
            var agent = new Character(world.NextCharacterId(), "Rodrigo", "Prueba", Sex.Male, player.BirthDate.AddWeeks(-10 * GameDate.WeeksPerYear),
                new Personality(50, 50, 50, 50, 50), new Stats(80, 80, 50)) { Residence = player.Residence };
            world.AddCharacter(agent);
            agent.SetFlag(HomeVisitRules.AgentFlag(player, listing.CommuneId));
            player.HomePurchase = new HomePurchase(listing.Id, listing.CommuneId, listing.TypeId, listing.UnitPrice, listing.BaseCommonFees, listing.Floor, agent.Id, world.Date)
            {
                Stage = HomePurchaseStage.Chosen,
                DownShare = 0.2,
                Years = 25,
            };
            player.HomePurchase.Requests.Add(new MortgageRequest(Nacional, world.Date) { Result = MortgageRules.Approved, Seen = true });
            MortgageRules.Accept(world, Content, player, Nacional);
            return session;
        }

        private static void AnswerAll(LifeSession session)
        {
            while (session.Pending is PendingEvent pending)
            {
                session.Choose(pending.AvailableOptions[0]);
            }
        }

        /// <summary>Avanza semana a semana hasta que llega el momento de los papeles con ese id (sin contestar otros de los papeles).</summary>
        private static PendingEvent? AdvanceTo(LifeSession session, string eventId, int weeks = 6)
        {
            for (int week = 0; week < weeks; week++)
            {
                session.Advance(1);
                while (session.Pending is PendingEvent pending)
                {
                    if (pending.EventId == eventId)
                    {
                        return pending;
                    }

                    session.Choose(pending.AvailableOptions[0]);
                }
            }

            return null;
        }

        /// <summary>La opción de ese momento cuyo texto es esa clave, si está disponible.</summary>
        private static int? Option(PendingEvent pending, string textKey)
        {
            EventDefinition definition = Content.GetEvent(pending.EventId);
            foreach (int index in pending.AvailableOptions)
            {
                if (definition.Options[index].TextKey == textKey)
                {
                    return index;
                }
            }

            return null;
        }

        /// <summary>Firma la promesa tal cual (sin pasar por el momento).</summary>
        internal static void SignNow(LifeSession session)
        {
            HomePaperwork papers = session.World.Player.HomePurchase!.Paperwork!;
            papers.PendingSince = session.World.Date;
            PaperworkRules.SignPromise(session.World, Content, session.World.Player);
        }

        [Fact]
        public void AlSeguirConElCredito_ElCorredorAgendaLaPromesa_YEmpiezaACorrerLaPreaprobacion()
        {
            LifeSession session = WithLoan();
            HomePurchase purchase = session.World.Player.HomePurchase!;
            HomePaperwork papers = purchase.Paperwork!;

            Assert.Equal(PaperworkRules.Promise, papers.Pending);
            int weeks = papers.PromiseDate.WeeksSince(session.World.Date);
            Assert.InRange(weeks, 1, 2);
            // 60 días de vigencia desde que el banco contestó.
            Assert.Equal(purchase.Requests[0].AnswerDate.AddWeeks(9), papers.ApprovalExpires);
            Assert.False(PaperworkRules.IsDue(session.World, session.World.Player));
        }

        [Fact]
        public void LaPromesa_PasaEnLaNotariaConElCorredor_YAlFirmarSaleLaGarantia()
        {
            LifeSession session = WithLoan();
            Character player = session.World.Player;
            PendingEvent? promise = AdvanceTo(session, "evento.chile.casa.promesa");
            Assert.NotNull(promise);
            Assert.Equal(PaperworkRules.NotaryPlace, Content.GetEvent(promise!.EventId).Place);
            Assert.Equal(player.HomePurchase!.AgentId, promise.PersonId);

            decimal deposit = PaperworkRules.DepositAmount(session.World, Content, player);
            decimal before = player.Money;
            session.Choose(Option(promise, "opcion.chile.casa.promesa.firmar")!.Value);

            HomePaperwork papers = player.HomePurchase!.Paperwork!;
            Assert.True(papers.PromiseSigned);
            Assert.Equal(deposit, papers.Deposit);
            Assert.Equal(before - deposit, player.Money);
            // La garantía es el 10 % del precio, y el plazo para firmar la escritura, 60 días.
            Assert.Equal(System.Math.Round(player.HomePurchase.AgreedUnitPrice * 0.1m * PurchaseRules.UnitValue(session.World, Content, player)), deposit);
            Assert.Equal(session.World.Date.AddWeeks(9), papers.SigningDeadline);
            Assert.NotNull(papers.AppraisalDate);
            Assert.Contains(session.World.Journal, j => j.CharacterId == player.Id && j.TextKey == PaperworkRules.PromiseSignedJournal);
        }

        [Fact]
        public void SinLaGarantiaEnLaCuenta_NoPuedeFirmarNiPedirCláusulas_SoloDejarla()
        {
            LifeSession session = WithLoan(money: 0m);
            PendingEvent? promise = AdvanceTo(session, "evento.chile.casa.promesa");
            Assert.NotNull(promise);
            session.World.Player.Money = 0m;

            Assert.Null(Option(promise!, "opcion.chile.casa.promesa.firmar"));
            Assert.Null(Option(promise!, "opcion.chile.casa.promesa.devolucion"));
            Assert.Null(Option(promise!, "opcion.chile.casa.promesa.plazo"));
            Assert.NotNull(Option(promise!, "opcion.chile.casa.promesa.no_firmar"));
        }

        [Fact]
        public void PedirUnaCláusula_LosDueñosContestanPorElCorredor()
        {
            LifeSession session = WithLoan();
            Character player = session.World.Player;
            PendingEvent? promise = AdvanceTo(session, "evento.chile.casa.promesa");
            session.Choose(Option(promise!, "opcion.chile.casa.promesa.devolucion")!.Value);
            HomePaperwork papers = player.HomePurchase!.Paperwork!;
            Assert.Equal(PaperworkRules.RefundClause, papers.AskedClause);
            Assert.False(papers.PromiseSigned);

            PendingEvent? refused = AdvanceTo(session, "evento.chile.casa.clausula_no", weeks: 2);

            // Los dueños aceptan o no (es azar): si aceptan, la promesa queda firmada con la cláusula;
            // si no, vuelve a decidir en la notaría y ya no puede volver a pedirla.
            if (refused == null)
            {
                Assert.True(papers.PromiseSigned);
                Assert.True(papers.RefundClause);
                Assert.Contains(session.World.Journal, j => j.CharacterId == player.Id && j.TextKey == PaperworkRules.ClauseYesJournal);
            }
            else
            {
                Assert.True(papers.ClauseRefused);
                Assert.False(PaperworkRules.CanAskClause(session.World, Content, player));
                Assert.NotNull(Option(refused, "opcion.chile.casa.clausula_no.firmar"));
            }
        }

        [Fact]
        public void ConLaCláusulaDeDevolucion_SiLaTasacionSaleBajaYSeEchaAtras_LeDevuelvenLaGarantia()
        {
            foreach (bool refund in new[] { true, false })
            {
                LifeSession session = WithLoan();
                Character player = session.World.Player;
                SignNow(session);
                HomePaperwork papers = player.HomePurchase!.Paperwork!;
                papers.RefundClause = refund;
                papers.AppraisalUnit = player.HomePurchase.AgreedUnitPrice - 100;
                papers.Pending = PaperworkRules.LowAppraisalStep;
                papers.PendingSince = session.World.Date;
                decimal before = player.Money;

                PaperworkRules.Desist(session.World, Content, player);

                Assert.Null(player.HomePurchase);
                Assert.Equal(refund ? before + papers.Deposit : before, player.Money);
                Assert.Contains(session.World.Journal, j => j.CharacterId == player.Id
                    && j.TextKey == (refund ? PaperworkRules.DesistedJournal : PaperworkRules.DesistedLostJournal));
            }
        }

        [Fact]
        public void LaTasacionLlegaPorCorreoDelBanco_YSiSaleBajaSeDetieneElTiempo()
        {
            LifeSession session = WithLoan();
            Character player = session.World.Player;
            SignNow(session);
            HomePaperwork papers = player.HomePurchase!.Paperwork!;
            for (int week = 0; week < 3 && papers.AppraisalUnit == null; week++)
            {
                session.Advance(1);
                AnswerAll(session);
            }

            Assert.NotNull(papers.AppraisalUnit);
            bool low = papers.AppraisalUnit < player.HomePurchase.AgreedUnitPrice
                || session.World.Journal.Any(j => j.TextKey == PaperworkRules.AppraisalJournal(Nacional, true));
            Assert.Contains(session.World.Journal, j => j.CharacterId == player.Id && j.TextKey == PaperworkRules.AppraisalJournal(Nacional, low));
            Assert.NotEmpty(Content.MailsForJournal(PaperworkRules.AppraisalJournal(Nacional, true)));
            Assert.NotEmpty(Content.MailsForJournal(PaperworkRules.AppraisalJournal(Nacional, false)));
        }

        [Fact]
        public void PedirRebaja_LosDueñosBajanAlValorDeLaTasacion_ONoQuieren()
        {
            LifeSession session = WithLoan();
            Character player = session.World.Player;
            SignNow(session);
            HomePaperwork papers = player.HomePurchase!.Paperwork!;
            decimal appraisal = player.HomePurchase.AgreedUnitPrice - 120;
            papers.AppraisalUnit = appraisal;
            papers.AppraisalDate = session.World.Date;
            papers.Pending = PaperworkRules.LowAppraisalStep;
            papers.PendingSince = session.World.Date;

            PaperworkRules.AskDiscount(session.World, Content, player);
            for (int week = 0; week < 3 && papers.DiscountAsked; week++)
            {
                session.Advance(1);
                while (session.Pending is PendingEvent pending && pending.EventId != "evento.chile.casa.tasacion_baja")
                {
                    session.Choose(pending.AvailableOptions[0]);
                }
            }

            Assert.False(papers.DiscountAsked);

            if (papers.DiscountRefused)
            {
                Assert.Equal(PaperworkRules.LowAppraisalStep, papers.Pending);
                Assert.False(PaperworkRules.CanAskDiscount(session.World, player));
            }
            else
            {
                Assert.Equal(appraisal, player.HomePurchase.AgreedUnitPrice);
                Assert.NotNull(papers.TitlesDate);
            }
        }

        [Fact]
        public void UnProblemaEnLosTitulos_SiEsperaSeAlargaLaPromesa_YSiSeVaLeDevuelvenLaGarantia()
        {
            LifeSession session = WithLoan();
            Character player = session.World.Player;
            SignNow(session);
            HomePaperwork papers = player.HomePurchase!.Paperwork!;
            papers.AppraisalUnit = player.HomePurchase.AgreedUnitPrice;
            papers.TitleProblem = PaperworkRules.InheritanceProblem;
            papers.Pending = PaperworkRules.TitlesStep;
            papers.PendingSince = session.World.Date;

            // Con una herencia sin posesión efectiva no se puede seguir igual: el banco no presta.
            Assert.False(PaperworkRules.CanGoOnAnyway(session.World, player));
            GameDate deadline = papers.SigningDeadline!.Value;
            PaperworkRules.WaitForTitles(session.World, Content, player);
            Assert.True(papers.WaitingFix);
            Assert.InRange(papers.TitlesDate!.Value.WeeksSince(session.World.Date), 6, 10);
            Assert.True(papers.SigningDeadline!.Value.TotalWeeks >= System.Math.Max(deadline.TotalWeeks, papers.TitlesDate.Value.TotalWeeks + 2));

            // Mientras los dueños arreglan sus papeles, echarse atrás no le cuesta la garantía.
            decimal before = player.Money;
            PaperworkRules.Desist(session.World, Content, player);
            Assert.Equal(before + papers.Deposit, player.Money);
        }

        [Fact]
        public void ConUnaAmpliacionSinRecepcion_SeguirIgual_ElBancoTasaLaCasaSinElla()
        {
            LifeSession session = WithLoan();
            Character player = session.World.Player;
            SignNow(session);
            HomePaperwork papers = player.HomePurchase!.Paperwork!;
            decimal price = player.HomePurchase.AgreedUnitPrice;
            papers.AppraisalUnit = price;
            papers.TitleProblem = PaperworkRules.ExtensionProblem;
            papers.Pending = PaperworkRules.TitlesStep;
            papers.PendingSince = session.World.Date;

            PaperworkRules.GoOnAnyway(session.World, Content, player);

            Assert.Equal(System.Math.Round(price * 0.85m), papers.AppraisalUnit);
            Assert.True(papers.TitlesDone);
            Assert.Equal(HomePurchaseStage.ReadyToSign, player.HomePurchase.Stage);
        }

        [Fact]
        public void LosDeptos_NoTienenProblemasDeTitulos_YQuedanListosParaFirmar()
        {
            LifeSession session = WithLoan(typeForm: "vivienda.departamento");
            Character player = session.World.Player;
            SignNow(session);
            HomePaperwork papers = player.HomePurchase!.Paperwork!;
            for (int week = 0; week < 12 && player.HomePurchase?.Stage != HomePurchaseStage.ReadyToSign; week++)
            {
                session.Advance(1);
                while (session.Pending is PendingEvent pending)
                {
                    // Ante una tasación baja, pone la diferencia.
                    int? diff = Option(pending, "opcion.chile.casa.tasacion_baja.diferencia");
                    session.Choose(diff ?? pending.AvailableOptions[0]);
                }
            }

            Assert.Equal(HomePurchaseStage.ReadyToSign, player.HomePurchase!.Stage);
            Assert.Null(papers.TitleProblem);
            Assert.Contains(session.World.Journal, j => j.CharacterId == player.Id && j.TextKey == PaperworkRules.TitlesOkJournal);
        }

        [Fact]
        public void UnaDecisionQueNoAlcanzaATomar_SeTomaSola()
        {
            LifeSession session = WithLoan();
            Character player = session.World.Player;
            HomePaperwork papers = player.HomePurchase!.Paperwork!;
            papers.PendingSince = session.World.Date.AddWeeks(-(PaperworkRules.MissedWeeks + 1));

            PaperworkRules.Advance(session.World, Content, player);

            // Tenía la garantía: firmó la promesa como estaba.
            Assert.True(papers.PromiseSigned);
            Assert.Null(papers.Pending);
        }

        [Fact]
        public void MisTramites_MuestraCadaPasoConSuSimbolo_YLosPlazosQueCorren()
        {
            LifeSession session = WithLoan();
            var presenter = new LifePresenter(session);
            HomePaperworkView view = presenter.HomeProcedures()!;
            Assert.Equal(9, view.Steps.Count); // Con las llaves y la mudanza (D7b-2a-3).
            Assert.Equal("✓", view.Steps[0].Symbol);
            Assert.Equal("◷", view.Steps[1].Symbol);
            Assert.All(view.Steps.Skip(2), s => Assert.Equal("○", s.Symbol));
            Assert.Single(view.Deadlines);

            SignNow(session);
            view = presenter.HomeProcedures()!;
            Assert.Equal("✓", view.Steps[1].Symbol);
            Assert.Equal(2, view.Deadlines.Count);
            Assert.True(presenter.HomeVisit()!.HasPaperwork);
            Assert.Equal(presenter.Text("ui.mitecho.estado.papeles"), presenter.HomeVisit()!.StatusLabel);
            // Ya firmada la promesa, echarse atrás le cuesta la garantía, y el botón lo dice.
            Assert.NotEqual(presenter.Text("ui.tramites.echarse_atras"), view.DesistLabel);
        }

        [Fact]
        public void LosPapeles_SeGuardanYSeLeen()
        {
            LifeSession session = WithLoan();
            SignNow(session);
            HomePaperwork papers = session.World.Player.HomePurchase!.Paperwork!;
            papers.AppraisalUnit = 2500;
            papers.TitleProblem = PaperworkRules.ExtensionProblem;

            HomePaperwork again = LifeSession.Load(Content, session.SaveToText()).World.Player.HomePurchase!.Paperwork!;

            Assert.Equal(papers.PromiseDate, again.PromiseDate);
            Assert.Equal(papers.ApprovalExpires, again.ApprovalExpires);
            Assert.Equal(papers.SigningDeadline, again.SigningDeadline);
            Assert.Equal(papers.Deposit, again.Deposit);
            Assert.Equal(papers.AppraisalDate, again.AppraisalDate);
            Assert.Equal(2500, again.AppraisalUnit);
            Assert.Equal(PaperworkRules.ExtensionProblem, again.TitleProblem);
            Assert.True(again.PromiseSigned);
        }

        [Fact]
        public void LasLineasDeLosPapeles_LleganPorCorreoOPorMensajito()
        {
            foreach (string key in PaperworkRules.Journals(new[] { Nacional, "banco.chile.pacifico" }))
            {
                Assert.True(Content.MailsForJournal(key).Count > 0 || Content.ChatsForJournal(key).Count > 0, key + " no llega a ningún correo ni mensaje");
            }
        }

        [Fact]
        [Trait(TestKinds.Name, TestKinds.ManyLives)]
        public void VidasEnChile_SiguenLosPapeles_YVenLaPromesaLaTasacionBajaLosTitulosYLaFirma()
        {
            HashSet<string> seen = CareerAreaLives.ChileHomePaperworkEvents(Content, lives: 40);

            Assert.Contains("evento.chile.casa.promesa", seen);
            Assert.Contains("evento.chile.casa.clausula_no", seen);
            Assert.Contains("evento.chile.casa.tasacion_baja", seen);
            Assert.Contains("evento.chile.casa.titulos", seen);
            Assert.Contains("evento.chile.casa.firma", seen);

            // El vecino y el certificado de dominio (D7b-2a-4).
            Assert.Contains("evento.chile.casa.vecino.nada", seen);
            Assert.Contains("evento.chile.casa.vecino.humedad", seen);
            Assert.Contains("evento.chile.casa.vecino.ruido", seen);
            Assert.Contains("evento.chile.casa.vecino.deuda_gastos_comunes", seen);
            Assert.Contains("evento.chile.casa.promesa.dominio_ok", seen);
            Assert.Contains("evento.chile.casa.dominio_no_calza", seen);
        }
    }
}
