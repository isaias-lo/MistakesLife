using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// La firma de la casa en Chile (D7b-2a-2): la plata para la firma con cada gasto por su nombre, la
    /// firma de la escritura en la notaría, correr la firma si no llegas con la plata, la promesa que
    /// vence, y el INSCRITO del Conservador.
    /// </summary>
    public class SigningTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>
        /// Una compra con crédito con la promesa firmada, que avanza semana a semana hasta que la notaría da
        /// el día de la firma; después se adelanta ese día a hoy, sin que pase el momento (para probar las reglas).
        /// </summary>
        internal static LifeSession AtSigning(decimal money = 60000000m)
        {
            LifeSession session = ToSigningDay(money, stopAtMoment: false);
            HomePaperwork papers = session.World.Player.HomePurchase!.Paperwork!;
            papers.SigningDate = session.World.Date;
            papers.PendingSince = session.World.Date;
            Assert.Equal(SigningRules.SigningStep, PaperworkRules.Due(session.World, session.World.Player));
            return session;
        }

        /// <summary>Avanza hasta que la notaría da el día de la firma (o, con <paramref name="stopAtMoment"/>, hasta el momento de la firma).</summary>
        private static LifeSession ToSigningDay(decimal money, bool stopAtMoment)
        {
            LifeSession session = PaperworkTests.WithLoan(money);
            PaperworkTests.SignNow(session);
            for (int week = 0; week < 40; week++)
            {
                session.Advance(1);
                while (session.Pending is PendingEvent pending && pending.EventId != Signing)
                {
                    session.Choose(pending.AvailableOptions[0]);
                }

                HomePaperwork? papers = session.World.Player.HomePurchase?.Paperwork;
                if (stopAtMoment ? session.Pending?.EventId == Signing : papers?.SigningDate != null && session.Pending == null && papers.Pending == SigningRules.SigningStep)
                {
                    return session;
                }
            }

            throw new Xunit.Sdk.XunitException("No llegó el día de la firma.");
        }

        private const string Signing = "evento.chile.casa.firma";

        private static decimal UnitValue(LifeSession session) => PurchaseRules.UnitValue(session.World, Content, session.World.Player);

        [Fact]
        public void ConLosPapelesListos_LaNotariaDaElDiaDeLaFirma_AntesDeQueVenzaLaPromesa()
        {
            LifeSession session = AtSigning();
            HomePaperwork papers = session.World.Player.HomePurchase!.Paperwork!;

            Assert.Equal(HomePurchaseStage.ReadyToSign, session.World.Player.HomePurchase.Stage);
            Assert.NotNull(papers.SigningDate);
            Assert.True(papers.SigningDate!.Value.TotalWeeks <= papers.SigningDeadline!.Value.TotalWeeks);
        }

        [Fact]
        public void LosGastos_TienenNombre_YSeCobranComoDiceLaLey()
        {
            LifeSession session = AtSigning();
            Character player = session.World.Player;
            var costs = SigningRules.Costs(session.World, Content, player).ToDictionary(c => c.Key, c => c.Value);
            decimal unit = UnitValue(session);
            decimal loan = SigningRules.LoanUnits(player);

            Assert.Equal(new[] { "tasacion", "titulos", "timbres", "notaria", "conservador" }, costs.Keys);
            Assert.Equal(System.Math.Round(2.5m * unit, System.MidpointRounding.AwayFromZero), costs["tasacion"]);
            Assert.Equal(System.Math.Round(loan * 0.008m * unit, System.MidpointRounding.AwayFromZero), costs["timbres"]);
            // El Conservador cobra 0,2 % del precio con un tope de $264.200 (ChileAtiende).
            Assert.True(costs["conservador"] <= 264200);
            // El pie que falta es el pie menos la garantía que ya dejó.
            decimal down = System.Math.Round(SigningRules.DownUnits(player) * unit, System.MidpointRounding.AwayFromZero);
            Assert.Equal(down - player.HomePurchase!.Paperwork!.Deposit, SigningRules.DownToPay(session.World, Content, player));
        }

        [Fact]
        public void AlContado_NoHayTasacionNiTimbres()
        {
            LifeSession session = AtSigning();
            Character player = session.World.Player;
            player.HomePurchase!.PaidWith = MortgageRules.Cash;

            var costs = SigningRules.Costs(session.World, Content, player).Select(c => c.Key).ToList();

            Assert.DoesNotContain("tasacion", costs);
            Assert.DoesNotContain("timbres", costs);
            Assert.Equal(player.HomePurchase.AgreedUnitPrice, SigningRules.DownUnits(player));
        }

        [Fact]
        public void AlFirmar_SalenElPieYCadaGastoConSuNombre_YEsperaElInscrito()
        {
            LifeSession session = AtSigning();
            Character player = session.World.Player;
            decimal before = player.Money;
            decimal needed = SigningRules.Needed(session.World, Content, player);

            SigningRules.Sign(session.World, Content, player);

            HomePaperwork papers = player.HomePurchase!.Paperwork!;
            Assert.Equal(before - needed, player.Money);
            Assert.Equal(HomePurchaseStage.Signed, player.HomePurchase.Stage);
            Assert.True(papers.Signed);
            Assert.NotNull(papers.RegistryDate);
            Assert.Contains(session.World.Journal, j => j.CharacterId == player.Id && j.TextKey == SigningRules.SignedJournal);
            Assert.Contains(player.Account!.Movements, m => m.Id == SigningRules.CostMovement && m.Detail == SigningRules.CostText("timbres"));
            // Después de firmar ya no se puede echar atrás.
            Assert.Throws<System.InvalidOperationException>(() => PaperworkRules.Desist(session.World, Content, player));
        }

        [Fact]
        public void SinLaPlata_NoPuedeFirmar_YLaNotariaCorreLaFirmaHastaLaFechaDeLaPromesa()
        {
            LifeSession session = AtSigning();
            Character player = session.World.Player;
            player.Money = 0;
            HomePaperwork papers = player.HomePurchase!.Paperwork!;
            papers.SigningDeadline = session.World.Date.AddWeeks(2);

            Assert.False(SigningRules.CanSign(session.World, Content, player));
            Assert.True(SigningRules.CanPostpone(session.World, Content, player));

            SigningRules.Postpone(session.World, Content, player);

            Assert.Equal(session.World.Date.AddWeeks(2), papers.SigningDate);
            Assert.Contains(session.World.Journal, j => j.TextKey == SigningRules.PostponedJournal);
            // Con la promesa venciendo antes de dos semanas, ya no se puede correr.
            papers.SigningDeadline = session.World.Date.AddWeeks(1);
            papers.PendingSince = session.World.Date;
            Assert.False(SigningRules.CanPostpone(session.World, Content, player));
        }

        [Fact]
        public void SiVenceLaPromesaSinFirmar_PierdeLaGarantia()
        {
            LifeSession session = AtSigning();
            Character player = session.World.Player;
            player.Money = 0;
            HomePaperwork papers = player.HomePurchase!.Paperwork!;
            papers.SigningDeadline = session.World.Date.AddWeeks(-1);
            decimal deposit = papers.Deposit;

            SigningRules.Advance(session.World, Content, player);

            Assert.Null(player.HomePurchase);
            Assert.Equal(0, player.Money);
            Assert.True(deposit > 0);
            Assert.Contains(session.World.Journal, j => j.TextKey == PaperworkRules.DesistedLostJournal);
        }

        [Fact]
        public void UnaSemanaAntesDeQueVenzaLaPromesa_ElCorredorAvisa_UnaVez()
        {
            LifeSession session = AtSigning();
            Character player = session.World.Player;
            HomePaperwork papers = player.HomePurchase!.Paperwork!;
            papers.SigningDeadline = session.World.Date.AddWeeks(1);

            SigningRules.Advance(session.World, Content, player);
            SigningRules.Advance(session.World, Content, player);

            Assert.Single(session.World.Journal, j => j.TextKey == SigningRules.WarningJournal);
            Assert.NotEmpty(Content.ChatsForJournal(SigningRules.WarningJournal));
        }

        [Fact]
        public void ElMomentoDeLaFirma_PasaEnLaNotaria_YFirmarPagaTodo()
        {
            LifeSession session = ToSigningDay(60000000m, stopAtMoment: true);
            PendingEvent moment = session.Pending!;

            Assert.Equal(PaperworkRules.NotaryPlace, Content.GetEvent(moment.EventId).Place);
            EventDefinition definition = Content.GetEvent(moment.EventId);
            int sign = moment.AvailableOptions.First(i => definition.Options[i].TextKey == "opcion.chile.casa.firma.firmar");
            session.Choose(sign);

            Assert.True(session.World.Player.HomePurchase!.Paperwork!.Signed);
        }

        [Fact]
        public void ElInscritoLlegaPorCorreo_YLaCasaQuedaASuNombreEnTusPapeles()
        {
            LifeSession session = AtSigning();
            Character player = session.World.Player;
            SigningRules.Sign(session.World, Content, player);
            HomePaperwork papers = player.HomePurchase!.Paperwork!;

            for (int week = 0; week < 8 && !papers.Registered; week++)
            {
                session.Advance(1);
                while (session.Pending is PendingEvent pending)
                {
                    session.Choose(pending.AvailableOptions[0]);
                }
            }

            Assert.True(papers.Registered);
            Assert.Equal(HomePurchaseStage.Registered, player.HomePurchase.Stage);
            Assert.True(papers.Folio > 0 && papers.Number > 0);
            Assert.NotEmpty(Content.MailsForJournal(SigningRules.RegisteredJournal));
            HomePaperworkView view = new LifePresenter(session).HomeProcedures()!;
            Assert.Equal(3, view.Papers.Count);
            // Lo que falta son las llaves y la mudanza (D7b-2a-3).
            Assert.Equal(2, view.Steps.Count(st => st.State != PaperworkStepView.Done));
            Assert.Empty(view.DesistLabel);
        }

        [Fact]
        public void MisTramites_MuestraLaPlataParaLaFirma_YLoQueVasAFirmar()
        {
            LifeSession session = AtSigning();
            Character player = session.World.Player;
            HomePaperworkView view = new LifePresenter(session).HomeProcedures()!;

            // El pie y los cinco gastos, cada uno por su nombre.
            Assert.Equal(6, view.MoneyLines.Count);
            Assert.NotEmpty(view.MoneyTotal);
            Assert.False(view.MoneyShort);
            Assert.Contains(view.Reading, r => r.Contains(player.FirstName));
            Assert.Contains(view.Steps, s => s.State == PaperworkStepView.Decide);

            player.Money = 0;
            view = new LifePresenter(session).HomeProcedures()!;
            Assert.True(view.MoneyShort);
            Assert.True(view.MoneyProgress < 1);
        }

        [Fact]
        public void LaFirma_SeGuardaYSeLee()
        {
            LifeSession session = AtSigning();
            Character player = session.World.Player;
            SigningRules.Sign(session.World, Content, player);
            HomePaperwork papers = player.HomePurchase!.Paperwork!;

            HomePaperwork again = LifeSession.Load(Content, session.SaveToText()).World.Player.HomePurchase!.Paperwork!;

            Assert.True(again.Signed);
            Assert.Equal(papers.SigningDate, again.SigningDate);
            Assert.Equal(papers.RegistryDate, again.RegistryDate);
            Assert.Equal(papers.LoanUnits, again.LoanUnits);
            Assert.Equal(papers.CostsPaid, again.CostsPaid);
        }

        [Fact]
        public void LasLineasDeLaFirma_LleganPorCorreoOPorMensajito()
        {
            foreach (string key in SigningRules.Journals)
            {
                Assert.True(Content.MailsForJournal(key).Count > 0 || Content.ChatsForJournal(key).Count > 0, key + " no llega a ningún correo ni mensaje");
                Assert.NotEqual(key, Content.Text(key, "es"));
            }
        }
    }
}
