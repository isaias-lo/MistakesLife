using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Health;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Las pantallas de la licencia médica (D8-2b): el expediente con su timbre, el papel adjunto al
    /// correo tal como estaba ese día y la franja "Con licencia hasta julio" mientras dura (en meses,
    /// no en días: regla de Isaias del 05-12-2026).
    /// </summary>
    public class SickLeaveScreenTests
    {
        private const string Cause = "diagnostico.cancer";

        private static ContentDatabase Content => RepoPacks.Content;

        private static SickLeaveRulesDefinition Chile => Content.SickLeaveRules("pais.chile")!;

        /// <summary>Una persona de 30 años en Chile con contrato hace un año, celular, correo y Fonasa.</summary>
        private static LifePresenter Worker(JobKind kind = JobKind.Employee)
        {
            var session = new LifeSession(Content, 3, "pais.chile");
            new WeekCycle().AdvanceWeeks(session.World, (30 * GameDate.WeeksPerYear) + 2);
            while (session.Pending is PendingEvent pending)
            {
                session.Choose(pending.AvailableOptions[0]);
            }

            Character player = session.World.Player;
            player.Routine = new Routine("libre");
            player.HealthPlanId = null;
            player.Job = new Job(kind, 900000, 1) { MonthsInJob = 12 };
            var presenter = new LifePresenter(session);
            Run(presenter, "jugador.dar_celular()");
            Run(presenter, "jugador.crear_correo()");
            return presenter;
        }

        private static void Run(LifePresenter presenter, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(presenter.Session.World, Content, presenter.Session.World.Player, null, readOnly: false));

        private static void LeaveWeeks(LifePresenter presenter, int weeks) =>
            new WeekCycle().Register(new SickLeaveSystem(Content)).Register(new MailSystem(Content)).AdvanceWeeks(presenter.Session.World, weeks);

        private static string MonthOf(GameDate date) => Content.Text("ui.mes." + date.Month, "es");

        [Fact]
        public void SinLicencias_NoHayExpediente()
        {
            Assert.Null(Worker().SickLeave());
        }

        [Fact]
        public void Recien_Emitida_ElExpedienteDiceEnTramite_ConLaFranjaDelMesEnQueTermina()
        {
            LifePresenter presenter = Worker();
            Run(presenter, $"jugador.dar_licencia('{Cause}', 45)");

            SickLeaveView leave = presenter.SickLeave()!;

            Assert.Equal("En trámite", leave.Stamp);
            Assert.Equal(MedicalLineView.ToneNeutral, leave.StampTone);
            Assert.Equal("Con licencia hasta " + MonthOf(presenter.Session.World.Player.SickLeaves[0].End), leave.Band);
            Assert.DoesNotContain("día", leave.Band);
            Assert.Contains("Fonasa", leave.Subtitle);
            Assert.Equal("45", leave.Lines.Single(l => l.Id == "licencia.dias").Mark);
            Assert.Contains("desde el día 1", leave.Lines.Single(l => l.Id == "licencia.dias").Detail);
            Assert.Equal("Protegida", leave.Lines.Single(l => l.Id == "licencia.pega").Mark);
        }

        [Fact]
        public void LaFranja_DiceElMesEnQueVuelves_YDesapareceAlVolver()
        {
            LifePresenter presenter = Worker();
            Run(presenter, $"jugador.dar_licencia('{Cause}', 30)");

            LeaveWeeks(presenter, 2);
            SickLeaveView during = presenter.SickLeave()!;
            string month = MonthOf(presenter.Session.World.Player.SickLeaves[0].End);
            Assert.Equal("Con licencia hasta " + month, during.Band);
            Assert.Equal("No vas a la pega: vuelves en " + month + ".", during.BandNote);

            LeaveWeeks(presenter, 3);
            SickLeaveView after = presenter.SickLeave()!;
            Assert.Equal(string.Empty, after.Band);
            Assert.DoesNotContain(after.Lines, l => l.Id == "licencia.pega");
        }

        [Fact]
        public void ConLicencia_LaSemanaPasaEnCasa_YNoEnElTrabajo()
        {
            LifePresenter presenter = Worker();
            Character player = presenter.Session.World.Player;
            Assert.Equal(DailyPlace.Work, LifePresenter.PlaceOf(player, presenter.Session.World.Date));

            Run(presenter, $"jugador.dar_licencia('{Cause}', 14)");

            Assert.Equal(DailyPlace.Home, LifePresenter.PlaceOf(player, presenter.Session.World.Date));
            Assert.Equal("Esta semana: en casa, con licencia", presenter.Snapshot().DailyPlaceLabel);

            LeaveWeeks(presenter, 2);
            Assert.Equal(DailyPlace.Work, LifePresenter.PlaceOf(player, presenter.Session.World.Date));
        }

        [Fact]
        public void LicenciaCorta_DiceQueLosTresPrimerosDiasNoSePagan()
        {
            LifePresenter presenter = Worker();
            Run(presenter, $"jugador.dar_licencia('{Cause}', 7)");

            Assert.Contains("3 primeros días no se pagan", presenter.SickLeave()!.Lines.Single(l => l.Id == "licencia.dias").Detail);
        }

        [Fact]
        public void Informal_ElTimbreDiceSinSubsidio_YNadiePaga()
        {
            LifePresenter presenter = Worker(JobKind.Informal);
            Run(presenter, $"jugador.dar_licencia('{Cause}', 30)");

            SickLeaveView leave = presenter.SickLeave()!;
            Assert.Equal("Sin subsidio", leave.Stamp);
            Assert.Equal(MedicalLineView.ToneBad, leave.StampTone);
            Assert.Equal("Nadie", leave.Lines.Single(l => l.Id == "licencia.paga").Mark);
            Assert.DoesNotContain(leave.Lines, l => l.Id == "licencia.cuanto");
        }

        [Fact]
        public void Autorizada_DiceCuantoPagaAlMes()
        {
            LifePresenter presenter = Worker();
            Run(presenter, $"jugador.dar_licencia('{Cause}', 45)");
            SickLeave leave = presenter.Session.World.Player.SickLeaves[0];
            leave.Status = SickLeaveStatus.Approved;
            leave.DecidedDate = presenter.Session.World.Date;

            SickLeaveView view = presenter.SickLeave()!;
            Assert.Equal("Autorizada", view.Stamp);
            Assert.Equal(MedicalLineView.ToneGood, view.StampTone);
            Assert.StartsWith("$", view.Lines.Single(l => l.Id == "licencia.cuanto").Mark);
            Assert.NotEqual("$ 0", view.Lines.Single(l => l.Id == "licencia.cuanto").Mark);
        }

        [Fact]
        public void ElPapelDelCorreo_QuedaComoEstabaEseDia()
        {
            LifePresenter presenter = Worker();
            Run(presenter, $"jugador.dar_licencia('{Cause}', 45)");
            LeaveWeeks(presenter, 1);
            SickLeave leave = presenter.Session.World.Player.SickLeaves[0];

            // Después la rechazan, reclama y gana: el papel del primer correo sigue diciendo "En trámite".
            leave.Status = SickLeaveStatus.Approved;
            leave.AppealDate = leave.Start.AddWeeks(Chile.ResponseWeeks + 1);
            leave.DecidedDate = leave.Start.AddWeeks(Chile.ResponseWeeks + 1 + Chile.AppealResponseWeeks);

            MailView mail = presenter.Mail().Single(m => m.MailId == "correo.licencia.emitida");
            Assert.Equal("Licencia médica", mail.Attachment);
            Assert.Equal("En trámite", presenter.MailSickLeave(mail.Index)!.Stamp);
        }

        [Fact]
        public void EstadoEseDia_SigueElRechazoElReclamoYLaRespuesta()
        {
            var start = new GameDate(1000);
            var leave = new SickLeave(start, 45, Cause, 1, false, 1000, SickLeaveStatus.Pending);
            leave.Status = SickLeaveStatus.Approved;
            leave.AppealDate = start.AddWeeks(Chile.ResponseWeeks + 1);
            leave.DecidedDate = start.AddWeeks(Chile.ResponseWeeks + 1 + Chile.AppealResponseWeeks);

            Assert.Equal(SickLeaveStatus.Pending, SickLeaveRules.StatusAt(leave, Chile, start));
            Assert.Equal(SickLeaveStatus.Rejected, SickLeaveRules.StatusAt(leave, Chile, start.AddWeeks(Chile.ResponseWeeks)));
            Assert.Equal(SickLeaveStatus.Appealed, SickLeaveRules.StatusAt(leave, Chile, leave.AppealDate.Value));
            Assert.Equal(SickLeaveStatus.Approved, SickLeaveRules.StatusAt(leave, Chile, leave.DecidedDate.Value));
        }

        [Fact]
        public void RechazadaSinReclamar_ElPapelDelRechazoDiceQuePuedesReclamar()
        {
            var start = new GameDate(1000);
            var leave = new SickLeave(start, 45, Cause, 1, true, 1000, SickLeaveStatus.Pending);
            leave.Status = SickLeaveStatus.FinalRejected;
            leave.DecidedDate = start.AddWeeks(Chile.ResponseWeeks);

            Assert.Equal(SickLeaveStatus.Rejected, SickLeaveRules.StatusAt(leave, Chile, leave.DecidedDate.Value));
            Assert.Equal(SickLeaveStatus.FinalRejected, SickLeaveRules.StatusAt(leave, Chile, leave.DecidedDate.Value.AddWeeks(Chile.AppealWindowWeeks)));
        }

        [Fact]
        public void UnCorreoSinLicencia_NoTraePapel()
        {
            LifePresenter presenter = Worker();
            Run(presenter, "jugador.recibir_correo('correo.bienvenida')");
            MailView mail = presenter.Mail().Single(m => m.MailId == "correo.bienvenida");
            Assert.Null(presenter.MailSickLeave(mail.Index));
        }
    }
}
