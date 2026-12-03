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
    /// Licencias médicas en Argentina (D8-2d): la paga tu empleador como tu sueldo de siempre, sin
    /// trámite ni rechazo (Ley de Contrato de Trabajo, art. 208): 3 meses, 6 con 5 años de antigüedad
    /// y el doble con familia a cargo. El accidente del trabajo o in itinere lo cubre la ART (Ley
    /// 24.557). En negro o por tu cuenta, nadie paga.
    /// </summary>
    public class SickLeaveArgentinaTests
    {
        private const string Cause = "diagnostico.apendicitis";

        private static ContentDatabase Content => RepoPacks.Content;

        private static SickLeaveRulesDefinition Argentina => Content.SickLeaveRules("pais.argentina")!;

        /// <summary>Una persona de 30 años en Argentina, sola, con trabajo hace un año, celular y correo.</summary>
        private static LifeSession Worker(JobKind kind = JobKind.Employee, int monthsInJob = 12)
        {
            var session = new LifeSession(Content, 3, "pais.argentina");
            new WeekCycle().AdvanceWeeks(session.World, (30 * GameDate.WeeksPerYear) + 2);
            while (session.Pending is PendingEvent pending)
            {
                session.Choose(pending.AvailableOptions[0]);
            }

            Character player = session.World.Player;
            player.Routine = new Routine("libre");
            player.Job = new Job(kind, 900000, 1) { MonthsInJob = monthsInJob };
            Run(session, "jugador.dar_celular()");
            Run(session, "jugador.crear_correo()");
            return session;
        }

        private static void Run(LifeSession session, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(session.World, Content, session.World.Player, null, readOnly: false));

        private static void LeaveWeeks(LifeSession session, int weeks) =>
            new WeekCycle().Register(new SickLeaveSystem(Content)).Register(new MailSystem(Content)).AdvanceWeeks(session.World, weeks);

        [Fact]
        public void Argentina_TieneLasReglasDeLaLeyDeContratoDeTrabajo()
        {
            Assert.True(Argentina.EmployerPays);
            Assert.Equal(3, Argentina.PaidMonths);
            Assert.Equal(6, Argentina.PaidMonthsSenior);
            Assert.Equal(5, Argentina.SeniorityYears);
            Assert.Equal(2, Argentina.FamilyFactor);
            Assert.False(Argentina.CoversFreelance);
            Assert.False(Content.SickLeaveRules("pais.chile")!.EmployerPays);
        }

        [Fact]
        public void DarLicencia_QuedaAceptadaAlTiro_PagaElEmpleador_YLlegaElCorreoDeRecursosHumanos()
        {
            LifeSession session = Worker(monthsInJob: 0);
            Character player = session.World.Player;

            Run(session, $"jugador.dar_licencia('{Cause}', 14)");
            LeaveWeeks(session, 2);

            SickLeave leave = Assert.Single(player.SickLeaves);
            Assert.Equal(SickLeaveStatus.Approved, leave.Status);
            Assert.Equal(SickLeaveRules.EmployerPayer, SickLeaveRules.PayerOf(leave, Argentina));
            Assert.Contains(player.Mail!.Messages, m => m.MailId == "correo.argentina.licencia.empleador");
            // Ni COMPIN ni isapre: no llega ningún correo de Chile.
            Assert.DoesNotContain(player.Mail.Messages, m => m.MailId.StartsWith("correo.licencia."));
            // No hay subsidio aparte: el sueldo sigue llegando con el recibo.
            Assert.Equal(0, leave.PaidDays);
            Assert.Equal(0, SickLeaveRules.Pay(player, leave, Argentina, session.World.Date.AddWeeks(4)));
        }

        [Fact]
        public void ElSueldo_SigueCompleto_MientrasDuranLosMesesPagados()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            player.SickLeaves.Add(new SickLeave(session.World.Date.AddWeeks(-6), 120, Cause, 1, false, 10000, SickLeaveStatus.Approved));

            GameDate firstOfMonth = session.World.Date.AddWeeks(session.World.Date.WeeksToNextMonth);
            Assert.True(SickLeaveRules.DaysOffLastMonth(player, firstOfMonth) > 0);
            Assert.Equal(0, SickLeaveRules.UnpaidDaysLastMonth(session.World, Content, player, firstOfMonth));
        }

        [Fact]
        public void PasadosLosMesesPagados_ElEmpleadorDejaDePagar_SalvoQueSeaPorLaArt()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            player.SpouseId = null;
            GameDate firstOfMonth = session.World.Date.AddWeeks(session.World.Date.WeeksToNextMonth);
            var common = new SickLeave(firstOfMonth.AddWeeks(-20), 200, Cause, 1, false, 10000, SickLeaveStatus.Approved);
            player.SickLeaves.Add(common);
            int months = SickLeaveRules.PaidMonths(session.World, player, Argentina);
            Assert.True(firstOfMonth.WeeksSince(common.Start) * 7 > months * SickLeaveRules.DaysPerMonth);
            Assert.Equal(SickLeaveRules.DaysPerMonth, SickLeaveRules.UnpaidDaysLastMonth(session.World, Content, player, firstOfMonth));

            player.SickLeaves.Clear();
            player.SickLeaves.Add(new SickLeave(firstOfMonth.AddWeeks(-20), 200, "diagnostico.accidente_trabajo", 2, false, 10000, SickLeaveStatus.Approved, workRelated: true));
            Assert.Equal(0, SickLeaveRules.UnpaidDaysLastMonth(session.World, Content, player, firstOfMonth));
        }

        [Fact]
        public void MesesPagados_TresOSeisSegunLaAntiguedad_YElDobleConPareja()
        {
            LifeSession session = Worker(monthsInJob: 12);
            Character player = session.World.Player;
            bool family = player.SpouseId != null || CustodyRules.MinorChildren(session.World, player).Count > 0;
            int factor = family ? 2 : 1;

            Assert.Equal(3 * factor, SickLeaveRules.PaidMonths(session.World, player, Argentina));
            player.Job = new Job(JobKind.Employee, 900000, 1) { MonthsInJob = 61 };
            Assert.Equal(6 * factor, SickLeaveRules.PaidMonths(session.World, player, Argentina));

            if (!family)
            {
                player.SpouseId = session.World.Characters.First(c => c.Id != player.Id).Id;
                Assert.Equal(12, SickLeaveRules.PaidMonths(session.World, player, Argentina));
            }
        }

        [Theory]
        [InlineData(JobKind.Informal)]
        [InlineData(JobKind.Freelance)]
        public void EnNegroOPorTuCuenta_NadiePaga(JobKind kind)
        {
            LifeSession session = Worker(kind);

            Run(session, $"jugador.dar_licencia('{Cause}', 14)");
            LeaveWeeks(session, 1);

            SickLeave leave = Assert.Single(session.World.Player.SickLeaves);
            Assert.Equal(SickLeaveStatus.NoCoverage, leave.Status);
            // El correo "sin subsidio" es de la licencia electrónica de Chile: acá no llega.
            Assert.DoesNotContain(session.World.Player.Mail!.Messages, m => m.MailId == "correo.licencia.sin_subsidio");
        }

        [Fact]
        public void AccidenteDelTrabajo_LoCubreLaArt_YLlegaSuCorreo()
        {
            LifeSession session = Worker(monthsInJob: 0);
            Character player = session.World.Player;

            Run(session, "jugador.dar_licencia_mutual('diagnostico.accidente_trabajo', 32)");
            LeaveWeeks(session, 1);

            SickLeave leave = Assert.Single(player.SickLeaves);
            Assert.True(leave.WorkRelated);
            Assert.Equal(SickLeaveStatus.Approved, leave.Status);
            Assert.Equal(SickLeaveRules.InsurerPayer, SickLeaveRules.PayerOf(leave, Argentina));
            Assert.Contains(player.Mail!.Messages, m => m.MailId == "correo.argentina.licencia.art");
            Assert.DoesNotContain(player.Mail.Messages, m => m.MailId == "correo.licencia.mutual");
        }

        [Fact]
        public void ElExpediente_DiceQuePagaTuEmpleador_EnVoseo()
        {
            LifeSession session = Worker();
            Run(session, $"jugador.dar_licencia('{Cause}', 14)");

            SickLeaveView view = new LifePresenter(session).SickLeave()!;

            Assert.Equal("Aceptada", view.Stamp);
            Assert.Contains(view.Lines, l => l.Mark == "Tu empleador");
            Assert.Contains(view.Lines, l => l.Detail.Contains("art. 208"));
            Assert.Contains(view.Lines, l => l.Detail.Contains("art. 211"));
            Assert.Contains("volvés", view.BandNote);
            Assert.DoesNotContain(view.Lines, l => l.Detail.Contains("COMPIN") || l.Detail.Contains("pega"));
        }

        [Fact]
        public void VidasEnArgentinaConLaburoEnBlanco_VivenLosDosAccidentes()
        {
            var seen = CareerAreaLives.ArgentinaAccidentEvents(Content, lives: 6);

            Assert.Contains("evento.argentina.accidente.trabajo", seen);
            Assert.Contains("evento.argentina.accidente.in_itinere", seen);
        }

        [Fact]
        public void LosAccidentesDeArgentina_TienenLugar_YVanALaArt()
        {
            foreach (string id in new[] { "evento.argentina.accidente.trabajo", "evento.argentina.accidente.in_itinere" })
            {
                EventDefinition moment = Content.Events.Single(e => e.Id == id);
                Assert.NotNull(moment.Place);
                Assert.Equal("pais.argentina", moment.CountryId);
                Assert.Contains(moment.Options, o => o.Effects.Any(e => e.Contains("dar_licencia_mutual")));
            }
        }
    }
}
