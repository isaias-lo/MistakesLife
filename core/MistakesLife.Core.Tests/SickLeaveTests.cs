using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Health;
using MistakesLife.Core.Life;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Licencias médicas (D8-2a): la licencia nace de un momento, la revisa Fonasa (COMPIN) o la
    /// isapre con la tasa real de rechazo, se reclama, el subsidio se paga por días y llega aparte del
    /// sueldo, el empleador no paga esos días y mientras dura no pasan los momentos de la pega.
    /// </summary>
    public class SickLeaveTests
    {
        private const string Cause = "diagnostico.cancer";

        private static ContentDatabase Content => RepoPacks.Content;

        private static SickLeaveRulesDefinition Chile => Content.SickLeaveRules("pais.chile")!;

        /// <summary>Una persona de 30 años en Chile con contrato hace un año, celular y correo.</summary>
        private static LifeSession Worker(JobKind kind = JobKind.Employee, int monthsInJob = 12)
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
            player.Job = new Job(kind, 900000, 1) { MonthsInJob = monthsInJob };
            Run(session, "jugador.dar_celular()");
            Run(session, "jugador.crear_correo()");
            return session;
        }

        private static void Run(LifeSession session, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(session.World, Content, session.World.Player, null, readOnly: false));

        /// <summary>Corre solo las licencias y el correo durante <paramref name="weeks"/> semanas.</summary>
        private static void LeaveWeeks(LifeSession session, int weeks) =>
            new WeekCycle().Register(new SickLeaveSystem(Content)).Register(new MailSystem(Content)).AdvanceWeeks(session.World, weeks);

        private static int Mails(LifeSession session, string mailId) =>
            session.World.Player.Mail!.Messages.Count(m => m.MailId == mailId);

        [Fact]
        public void Chile_TieneLasReglasReales_DeLaLeyYDeLaSuseso()
        {
            Assert.Equal(3, Chile.UnpaidDays);
            Assert.Equal(10, Chile.UnpaidUpToDays);
            Assert.Equal(0.065, Chile.PublicRejection);
            Assert.Equal(0.23, Chile.PrivateRejection);
            Assert.Equal(3, Chile.AppealWindowWeeks);
            Assert.Null(Content.SickLeaveRules("pais.argentina"));
        }

        [Fact]
        public void DarLicencia_ConContrato_QuedaEnTramite_YLlegaElCorreoConLaLicenciaAdjunta()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;

            Run(session, $"jugador.dar_licencia('{Cause}', 45)");
            LeaveWeeks(session, 1);

            SickLeave leave = Assert.Single(player.SickLeaves);
            Assert.Equal(45, leave.Days);
            Assert.Equal(7, leave.Weeks);
            Assert.True(leave.DailyPay > 0);
            Assert.False(leave.PrivatePlan);
            Assert.Equal(1, Mails(session, "correo.licencia.emitida"));
            Assert.Equal(MailDefinition.SickLeaveAttachment, Content.Mail("correo.licencia.emitida")!.Attachment);
            Assert.Contains(session.World.Journal, j => j.TextKey == SickLeaveRules.StartedJournal);
        }

        [Fact]
        public void DarLicencia_SinTrabajo_NoHayLicencia()
        {
            LifeSession session = Worker();
            session.World.Player.Job = null;

            Run(session, $"jugador.dar_licencia('{Cause}', 30)");

            Assert.Empty(session.World.Player.SickLeaves);
        }

        [Fact]
        public void TrabajoInformal_TieneLicenciaSinSubsidio_YLoDiceElCorreo()
        {
            LifeSession session = Worker(JobKind.Informal);

            Run(session, $"jugador.dar_licencia('{Cause}', 30)");
            LeaveWeeks(session, 1);

            SickLeave leave = Assert.Single(session.World.Player.SickLeaves);
            Assert.Equal(SickLeaveStatus.NoCoverage, leave.Status);
            Assert.Equal(0, leave.DailyPay);
            Assert.Equal(1, Mails(session, "correo.licencia.sin_subsidio"));
        }

        [Fact]
        public void AHonorarios_SiTieneSubsidio_ComoDiceLaLey21133()
        {
            LifeSession session = Worker(JobKind.Freelance);

            Run(session, $"jugador.dar_licencia('{Cause}', 30)");

            Assert.Equal(SickLeaveStatus.Pending, session.World.Player.SickLeaves[0].Status);
        }

        [Fact]
        public void SinLosMesesCotizados_NoHaySubsidio()
        {
            LifeSession session = Worker(monthsInJob: 1);

            Run(session, $"jugador.dar_licencia('{Cause}', 30)");

            Assert.Equal(SickLeaveStatus.NoCoverage, session.World.Player.SickLeaves[0].Status);
        }

        [Fact]
        public void LicenciaCorta_NoPagaLosTresPrimerosDias_YLaLarga_PagaDesdeElPrimero()
        {
            GameDate start = new GameDate(100);
            var shortLeave = new SickLeave(start, 7, Cause, 1, false, 10000, SickLeaveStatus.Approved);
            var longLeave = new SickLeave(start, 45, Cause, 2, false, 10000, SickLeaveStatus.Approved);

            Assert.Equal(4, SickLeaveRules.PayableDays(shortLeave, Chile, start.AddWeeks(2)));
            Assert.Equal(45, SickLeaveRules.PayableDays(longLeave, Chile, start.AddWeeks(10)));
            Assert.Equal(14, SickLeaveRules.PayableDays(longLeave, Chile, start.AddWeeks(2)));
        }

        [Fact]
        public void Autorizada_PagaElSubsidioPorLosDiasQuePasaron_AparteDelSueldo()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            Run(session, $"jugador.dar_licencia('{Cause}', 45)");
            SickLeave leave = player.SickLeaves[0];
            leave.Status = SickLeaveStatus.Approved;
            decimal before = player.Money;

            decimal paid = SickLeaveRules.Pay(player, leave, Chile, session.World.Date.AddWeeks(3));

            Assert.Equal(21 * leave.DailyPay, paid);
            Assert.Equal(before + paid, player.Money);
            Assert.Equal(21, leave.PaidDays);
            Assert.Equal(0, SickLeaveRules.Pay(player, leave, Chile, session.World.Date.AddWeeks(3)));
        }

        [Fact]
        public void TodoElMesConLicencia_ElEmpleadorNoPagaSueldo()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            // Una licencia que empezó hace diez semanas y dura veinte cubre el mes que terminó entero.
            player.SickLeaves.Add(new SickLeave(session.World.Date.AddWeeks(-10), 140, Cause, 3, false, 10000, SickLeaveStatus.Approved));
            GameDate firstWeek = session.World.Date;
            while (!firstWeek.IsFirstWeekOfMonth)
            {
                firstWeek = firstWeek.AddWeeks(1);
            }

            Assert.Equal(SickLeaveRules.DaysPerMonth, SickLeaveRules.DaysOffLastMonth(player, firstWeek));
        }

        [Fact]
        public void Revision_AlaSemanaLaAutorizanOLaRechazan_YLlegaSuCorreo()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            Run(session, $"jugador.dar_licencia('{Cause}', 45)");

            LeaveWeeks(session, Chile.ResponseWeeks + 1);

            SickLeave leave = player.SickLeaves[0];
            Assert.True(leave.Status == SickLeaveStatus.Approved || leave.Status == SickLeaveStatus.Rejected);
            Assert.NotNull(leave.DecidedDate);
            string mail = leave.Status == SickLeaveStatus.Approved ? "correo.licencia.autorizada.compin" : "correo.licencia.rechazada.compin";
            Assert.Equal(1, Mails(session, mail));
        }

        [Fact]
        public void Rechazada_LlegaElMomentoEnCasa_YReclamarConInforme_GastaDosTardes()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            Run(session, $"jugador.dar_licencia('{Cause}', 45)");
            SickLeave leave = player.SickLeaves[0];
            leave.Status = SickLeaveStatus.Rejected;
            leave.DecidedDate = session.World.Date;

            PendingEvent? moment = null;
            for (int i = 0; i < Chile.AppealWindowWeeks && moment == null; i++)
            {
                session.Advance(1);
                while (session.Pending is PendingEvent pending)
                {
                    if (pending.EventId == "evento.chile.salud.licencia_rechazada")
                    {
                        moment = pending;
                        break;
                    }

                    session.Choose(pending.AvailableOptions[0]);
                }
            }

            Assert.NotNull(moment);
            int afternoons = FreeTimeRules.Left(session.World, Content, player);
            Assert.True(afternoons >= 2);
            Content.TryGetEvent(moment!.EventId, out EventDefinition? ev);
            int informe = ev!.Options.FindIndex(o => o.TextKey == "opcion.salud.licencia_rechazada.informe");
            Assert.Contains(informe, moment.AvailableOptions);
            session.Choose(informe);
            Assert.Equal(SickLeaveStatus.Appealed, leave.Status);
            Assert.True(leave.AppealWithReport);
            Assert.Equal(afternoons - 2, FreeTimeRules.Left(session.World, Content, player));

            LeaveWeeks(session, Chile.AppealResponseWeeks + 1);
            Assert.True(leave.Status == SickLeaveStatus.Approved || leave.Status == SickLeaveStatus.FinalRejected);
            Assert.True(Mails(session, "correo.licencia.reclamo_ganado") + Mails(session, "correo.licencia.reclamo_perdido") == 1);
        }

        [Fact]
        public void RechazoSinReclamo_QuedaFirmeAlTerminarElPlazo()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            Run(session, $"jugador.dar_licencia('{Cause}', 45)");
            SickLeave leave = player.SickLeaves[0];
            leave.Status = SickLeaveStatus.Rejected;
            leave.DecidedDate = session.World.Date;

            LeaveWeeks(session, Chile.AppealWindowWeeks + 1);

            Assert.Equal(SickLeaveStatus.FinalRejected, leave.Status);
            Assert.Equal(0, leave.PaidDays);
        }

        [Fact]
        public void ConLicencia_NoPasanLosMomentosDeLaPega_NiLosQueTeDejanSinTrabajo()
        {
            EventDefinition work = Content.Events.First(e => e.Place == SickLeaveRules.WorkPlace);
            EventDefinition fired = Content.Events.First(e => e.Options.Any(o => o.Effects.Any(x => x.Contains("dejar_trabajo"))));
            Assert.True(SickLeaveRules.Holds(work));
            Assert.True(SickLeaveRules.Holds(fired));

            LifeSession session = Worker();
            Run(session, $"jugador.dar_licencia('{Cause}', 90)");
            GameDate start = session.World.Date;
            for (int i = 0; i < 12; i++)
            {
                session.Advance(1);
                while (session.Pending is PendingEvent pending)
                {
                    session.Choose(pending.AvailableOptions[0]);
                }
            }

            Assert.DoesNotContain(session.World.EventHistory.Where(r => r.Date >= start && r.CharacterId == session.World.PlayerId),
                r => Content.TryGetEvent(r.EventId, out EventDefinition? ev) && SickLeaveRules.Holds(ev!));
        }

        [Fact]
        public void AlTerminar_SeAnotaLaVueltaALaPega()
        {
            LifeSession session = Worker();
            Run(session, $"jugador.dar_licencia('{Cause}', 14)");

            LeaveWeeks(session, 3);

            Assert.True(session.World.Player.SickLeaves[0].Ended);
            Assert.Contains(session.World.Journal, j => j.TextKey == SickLeaveRules.BackJournal);
        }

        [Fact]
        public void VidasConLicenciaRechazada_VivenElMomentoDeReclamar()
        {
            Assert.Contains("evento.chile.salud.licencia_rechazada", CareerAreaLives.RejectedSickLeaveEvents(Content, lives: 2));
        }

        [Fact]
        public void Licencia_SeGuardaYSeCarga()
        {
            LifeSession session = Worker();
            Run(session, $"jugador.dar_licencia('{Cause}', 45)");
            SickLeave leave = session.World.Player.SickLeaves[0];
            leave.Status = SickLeaveStatus.Appealed;
            leave.DecidedDate = session.World.Date;
            leave.AppealDate = session.World.Date;
            leave.AppealWithReport = true;
            leave.PaidDays = 7;

            LifeSession loaded = LifeSession.Load(Content, session.SaveToText());

            SickLeave again = Assert.Single(loaded.World.Player.SickLeaves);
            Assert.Equal(leave.Start, again.Start);
            Assert.Equal(45, again.Days);
            Assert.Equal(Cause, again.CauseId);
            Assert.Equal(leave.Folio, again.Folio);
            Assert.Equal(leave.DailyPay, again.DailyPay);
            Assert.Equal(SickLeaveStatus.Appealed, again.Status);
            Assert.Equal(leave.AppealDate, again.AppealDate);
            Assert.True(again.AppealWithReport);
            Assert.Equal(7, again.PaidDays);
        }
    }
}
