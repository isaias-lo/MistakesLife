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
    /// Accidentes y operación como causa de licencia (D8-2c): el accidente en la pega o de trayecto lo
    /// paga la mutual al 100 % desde el primer día y sin revisión (Ley 16.744); el choque y la
    /// apendicitis son licencias comunes.
    /// </summary>
    public class SickLeaveAccidentTests
    {
        private const string WorkCause = "diagnostico.accidente_trabajo";

        private static ContentDatabase Content => RepoPacks.Content;

        private static SickLeaveRulesDefinition Chile => Content.SickLeaveRules("pais.chile")!;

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

        private static Value Read(LifeSession session, string expression) =>
            Expression.Parse(expression).Evaluate(new EventScope(session.World, Content, session.World.Player, null, readOnly: true));

        private static void LeaveWeeks(LifeSession session, int weeks) =>
            new WeekCycle().Register(new SickLeaveSystem(Content)).Register(new MailSystem(Content)).AdvanceWeeks(session.World, weeks);

        [Fact]
        public void AccidenteDelTrabajo_LaMutualLaAutorizaAlTiro_YLlegaSuCorreo()
        {
            LifeSession session = Worker();

            Run(session, $"jugador.dar_licencia_mutual('{WorkCause}', 18)");
            LeaveWeeks(session, 1);

            SickLeave leave = Assert.Single(session.World.Player.SickLeaves);
            Assert.True(leave.WorkRelated);
            Assert.Equal(SickLeaveStatus.Approved, leave.Status);
            Assert.True(leave.DailyPay > 0);
            Assert.Equal(SickLeaveRules.WorkPayer, SickLeaveRules.PayerOf(leave));
            Assert.Contains(session.World.Player.Mail!.Messages, m => m.MailId == "correo.licencia.mutual");
            Assert.DoesNotContain(session.World.Player.Mail!.Messages, m => m.MailId.StartsWith("correo.licencia.rechazada"));
        }

        [Fact]
        public void AccidenteDelTrabajo_NoPideMesesCotizados_PeroElInformalNoTieneSubsidio()
        {
            LifeSession recien = Worker(monthsInJob: 0);
            Run(recien, $"jugador.dar_licencia_mutual('{WorkCause}', 18)");
            Assert.Equal(SickLeaveStatus.Approved, recien.World.Player.SickLeaves[0].Status);

            LifeSession informal = Worker(JobKind.Informal);
            Run(informal, $"jugador.dar_licencia_mutual('{WorkCause}', 18)");
            Assert.Equal(SickLeaveStatus.NoCoverage, informal.World.Player.SickLeaves[0].Status);
            Assert.Equal(0, informal.World.Player.SickLeaves[0].DailyPay);
        }

        [Fact]
        public void AccidenteDelTrabajo_PagaDesdeElPrimerDia_AunqueSeaCorta()
        {
            var start = new GameDate(100);
            var common = new SickLeave(start, 7, WorkCause, 1, false, 10000, SickLeaveStatus.Approved);
            var work = new SickLeave(start, 7, WorkCause, 2, false, 10000, SickLeaveStatus.Approved, workRelated: true);

            Assert.Equal(4, SickLeaveRules.PayableDays(common, Chile, start.AddWeeks(2)));
            Assert.Equal(7, SickLeaveRules.PayableDays(work, Chile, start.AddWeeks(2)));
        }

        [Fact]
        public void ElSubsidio_LoPagaLaMutual_EnLaCartola()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            Run(session, "jugador.abrir_cuenta('banco.chile.nacional')");
            Run(session, $"jugador.dar_licencia_mutual('{WorkCause}', 21)");
            SickLeave leave = player.SickLeaves[0];

            decimal paid = SickLeaveRules.Pay(player, leave, Chile, session.World.Date.AddWeeks(3));

            Assert.Equal(21 * leave.DailyPay, paid);
            Assert.NotNull(player.Account);
            Assert.Equal(SickLeaveRules.WorkPayer, player.Account!.Movements.Last(m => m.Id == SickLeaveRules.SubsidyMovement).Detail);
        }

        [Fact]
        public void CausaLicencia_DiceDeQueEsLaLicenciaActiva()
        {
            LifeSession session = Worker();
            Assert.Equal(string.Empty, Read(session, "jugador.causa_licencia").AsText("prueba"));

            Run(session, "jugador.dar_licencia('diagnostico.apendicitis', 14)");

            Assert.Equal("diagnostico.apendicitis", Read(session, "jugador.causa_licencia").AsText("prueba"));
            Assert.False(session.World.Player.SickLeaves[0].WorkRelated);
        }

        [Fact]
        public void LicenciaDeLaMutual_SeGuardaYSeCarga()
        {
            LifeSession session = Worker();
            Run(session, $"jugador.dar_licencia_mutual('{WorkCause}', 18)");

            LifeSession loaded = LifeSession.Load(Content, session.SaveToText());

            SickLeave again = Assert.Single(loaded.World.Player.SickLeaves);
            Assert.True(again.WorkRelated);
            Assert.Equal(SickLeaveStatus.Approved, again.Status);
        }

        [Fact]
        public void LosMomentosDeAccidente_TienenLugar_YDanLicencia()
        {
            foreach (string id in new[] { "evento.chile.accidente.trabajo", "evento.chile.accidente.trayecto", "evento.chile.accidente.transito", "evento.salud.apendicitis" })
            {
                EventDefinition moment = Content.Events.Single(e => e.Id == id);
                Assert.NotNull(moment.Place);
                Assert.Contains(moment.Options, o => o.Effects.Any(e => e.Contains("dar_licencia")));
            }
        }
    }
}
