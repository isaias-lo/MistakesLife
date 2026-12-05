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
    /// La pensión de invalidez (D8-3a): nace de una licencia por algo grave que deja secuela, la pides
    /// en la AFP, te evalúa la comisión médica, llega el dictamen (rechazada, parcial o total), se
    /// puede reclamar, la pensión depende de si estabas cubierto por el seguro y tú decides tu pega.
    /// </summary>
    public class DisabilityTests
    {
        private const string Cause = "diagnostico.cancer";

        private static ContentDatabase Content => RepoPacks.Content;

        private static DisabilityRulesDefinition Chile => Content.DisabilityRules("pais.chile")!;

        /// <summary>Una persona de 40 años en Chile con contrato hace un año, celular y correo.</summary>
        private static LifeSession Worker(JobKind kind = JobKind.Employee, decimal salary = 900000)
        {
            var session = new LifeSession(Content, 3, "pais.chile");
            new WeekCycle().AdvanceWeeks(session.World, (40 * GameDate.WeeksPerYear) + 2);
            while (session.Pending is PendingEvent pending)
            {
                session.Choose(pending.AvailableOptions[0]);
            }

            Character player = session.World.Player;
            player.Routine = new Routine("libre");
            player.HealthPlanId = null;
            player.Pension = null;
            player.PensionSalaryBase = 0;
            player.PensionFund = 0;
            player.Job = new Job(kind, salary, 1) { MonthsInJob = 12 };
            Run(session, "jugador.dar_celular()");
            Run(session, "jugador.crear_correo()");
            return session;
        }

        private static void Run(LifeSession session, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(session.World, Content, session.World.Player, null, readOnly: false));

        private static string Read(LifeSession session, string expression) =>
            Expression.Parse(expression).Evaluate(new EventScope(session.World, Content, session.World.Player, null, readOnly: true)).AsText("prueba");

        /// <summary>Corre solo las licencias, la invalidez y el correo durante <paramref name="weeks"/> semanas.</summary>
        private static void Weeks(LifeSession session, int weeks) =>
            new WeekCycle().Register(new SickLeaveSystem(Content)).Register(new DisabilitySystem(Content)).Register(new MailSystem(Content))
                .AdvanceWeeks(session.World, weeks);

        private static int Mails(LifeSession session, string mailId) =>
            session.World.Player.Mail!.Messages.Count(m => m.MailId == mailId);

        /// <summary>Su médico le propone la pensión, con una licencia por cáncer recién terminada.</summary>
        private static Disability Proposed(LifeSession session)
        {
            Character player = session.World.Player;
            Run(session, $"jugador.dar_licencia('{Cause}', 7)");
            var disability = new Disability(session.World.Date, Cause, "secuela.fatiga_cronica", DisabilityStatus.Proposed) { Step = DisabilityRules.ProposalStep };
            player.Disability = disability;
            return disability;
        }

        private static Disability Evaluated(LifeSession session, string statement, int offset = 0)
        {
            var disability = new Disability(session.World.Date.AddWeeks(-offset), Cause, "secuela.fatiga_cronica", DisabilityStatus.Evaluated)
            {
                Statement = statement, Hearing = session.World.Date,
            };
            session.World.Player.Disability = disability;
            return disability;
        }

        [Fact]
        public void Chile_TieneLasReglasReales_DelDL3500()
        {
            Assert.Equal(0.5, Chile.PartialFrom);
            Assert.Equal(0.667, Chile.TotalFrom);
            Assert.Equal(0.7, Chile.TotalShare);
            Assert.Equal(0.5, Chile.PartialShare);
            Assert.Equal(10, Chile.IncomeBaseYears);
            Assert.Equal(8, Chile.RulingWeeks);
            Assert.Equal(3, Chile.AppealWindowWeeks);
            Assert.Equal(250275m, Chile.SolidarityPension);
            Assert.Null(Content.DisabilityRules("pais.argentina"));
        }

        [Fact]
        public void LicenciaPorCancer_AVecesTerminaConSecuela_YElMedicoProponeLaPension()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            int proposed = 0;
            for (int folio = 0; folio < 400; folio++)
            {
                player.Disability = null;
                var leave = new SickLeave(session.World.Date, 30, Cause, 1000 + folio, false, 0, SickLeaveStatus.Approved);
                if (DisabilityRules.Propose(session.World, Content, player, leave) != null)
                {
                    proposed++;
                    Assert.Equal(DisabilityRules.ProposalStep, DisabilityRules.Step(player));
                    Assert.Equal("secuela.fatiga_cronica", player.Disability!.SequelId);
                }
            }

            Assert.InRange(proposed, 400 * 0.2, 400 * 0.4);
        }

        [Fact]
        public void UnaApendicitis_NoDejaSecuela_NiSeProponeAQuienYaJubilo()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            for (int folio = 0; folio < 50; folio++)
            {
                Assert.Null(DisabilityRules.Propose(session.World, Content, player, new SickLeave(session.World.Date, 20, "diagnostico.apendicitis", folio, false, 0, SickLeaveStatus.Approved)));
            }

            player.Pension = 100000;
            for (int folio = 0; folio < 50; folio++)
            {
                Assert.Null(DisabilityRules.Propose(session.World, Content, player, new SickLeave(session.World.Date, 30, Cause, folio, false, 0, SickLeaveStatus.Approved)));
            }
        }

        [Fact]
        public void AlTerminarLaLicencia_ElSistemaProponeLaPension_SoloEsaSemana()
        {
            // Con varias partidas, alguna licencia por cáncer termina con secuela (30 %).
            bool some = false;
            for (ulong seed = 1; seed <= 30 && !some; seed++)
            {
                LifeSession session = Worker();
                session.World.Random.Fork("mezcla." + seed);
                Character player = session.World.Player;
                player.SickLeaves.Add(new SickLeave(session.World.Date, 7, Cause, (int)seed * 13, false, 0, SickLeaveStatus.Approved));
                Weeks(session, 2);
                some = player.Disability != null;
            }

            Assert.True(some);
        }

        [Fact]
        public void PedirLaPension_CitaALaComision_YMientrasTantoSigueConLicencia()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            Disability disability = Proposed(session);

            Run(session, "jugador.pedir_invalidez()");
            Assert.Equal(DisabilityStatus.Applied, disability.Status);
            Assert.Equal(string.Empty, Read(session, "jugador.invalidez_paso"));
            Assert.Contains(session.World.Journal, j => j.TextKey == DisabilityRules.AppliedJournal);

            Weeks(session, Chile.HearingWeeks + 1);
            Assert.Equal(1, Mails(session, "correo.invalidez.citacion"));
            Assert.Equal(DisabilityRules.HearingStep, Read(session, "jugador.invalidez_paso"));
            Assert.True(SickLeaveRules.OnLeave(player, session.World.Date));
            Assert.True(player.SickLeaves.Count >= 2);
            Assert.DoesNotContain(session.World.Journal, j => j.TextKey == SickLeaveRules.BackJournal);

            Run(session, "jugador.declarar_invalidez('verdad')");
            Assert.Equal(DisabilityStatus.Evaluated, disability.Status);
            Weeks(session, Chile.RulingWeeks + 1);
            Assert.True(disability.Status == DisabilityStatus.Approved || disability.Status == DisabilityStatus.Rejected);
            Assert.Equal(1, Mails(session, "correo.invalidez.aprobada.total") + Mails(session, "correo.invalidez.aprobada.parcial") + Mails(session, "correo.invalidez.rechazada"));
        }

        [Fact]
        public void NoPedirla_CierraElTramite_YPedirOtraOpinionVuelveALaConsulta()
        {
            LifeSession session = Worker();
            Disability disability = Proposed(session);
            int afternoons = FreeTimeRules.Left(session.World, Content, session.World.Player);

            Run(session, "jugador.otra_opinion_invalidez()");
            Assert.True(disability.SecondOpinion);
            Assert.Equal(string.Empty, DisabilityRules.Step(session.World.Player));
            Assert.Equal(afternoons - 1, FreeTimeRules.Left(session.World, Content, session.World.Player));
            Weeks(session, DisabilityRules.SecondOpinionWeeks + 1);
            Assert.Equal(DisabilityRules.ProposalStep, DisabilityRules.Step(session.World.Player));

            Run(session, "jugador.no_pedir_invalidez()");
            Assert.Equal(DisabilityStatus.Declined, disability.Status);
            Assert.True(disability.Closed);
            Assert.False(DisabilityRules.IsDue(session.World.Player));
        }

        [Fact]
        public void ElDictamen_ApruebaCercaDeLaTasaReal_YMenosSiTeHacesElFuerte()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            int truth = 0, downplayed = 0, total = 0;
            for (int i = 0; i < 600; i++)
            {
                Disability disability = Evaluated(session, Disability.Truth, i);
                DisabilityRules.Decide(session.World, Content, player, Chile);
                if (disability.Status == DisabilityStatus.Approved)
                {
                    truth++;
                    total += disability.Degree == DisabilityDegree.Total ? 1 : 0;
                    Assert.InRange(disability.LossPercent, 50, 90);
                    Assert.Equal(disability.Degree == DisabilityDegree.Total, disability.LossPercent >= 67);
                }
                else
                {
                    Assert.Equal(DisabilityStatus.Rejected, disability.Status);
                    Assert.InRange(disability.LossPercent, 20, 49);
                    Assert.Equal(DisabilityRules.RejectionStep, disability.Step);
                }

                Evaluated(session, Disability.Downplayed, i);
                DisabilityRules.Decide(session.World, Content, player, Chile);
                downplayed += player.Disability!.Status == DisabilityStatus.Approved ? 1 : 0;
            }

            Assert.InRange(truth, 600 * 0.36, 600 * 0.50);
            Assert.InRange(total, truth * 0.6, truth * 0.8);
            Assert.True(downplayed < truth);
        }

        [Fact]
        public void LaPension_ConContrato_EsEl70OEl50PorCientoDelIngresoBase()
        {
            LifeSession session = Worker(JobKind.Employee, 900000);
            Character player = session.World.Player;

            Assert.Equal(630000m, DisabilityRules.PensionFor(Content, player, Chile, DisabilityDegree.Total, out string payer));
            Assert.Equal(DisabilityRules.InsuredPayer, payer);
            Assert.Equal(450000m, DisabilityRules.PensionFor(Content, player, Chile, DisabilityDegree.Partial, out _));

            // Con años de sueldos, manda el promedio y no el sueldo de hoy.
            player.PensionSalaryBase = 600000;
            Assert.Equal(420000m, DisabilityRules.PensionFor(Content, player, Chile, DisabilityDegree.Total, out _));
        }

        [Fact]
        public void LaPension_SinContrato_EsLaSolidariaDelEstado_OLoQueDeTuAhorro()
        {
            LifeSession session = Worker(JobKind.Informal, 500000);
            Character player = session.World.Player;

            Assert.False(DisabilityRules.Covered(Content, player));
            Assert.Equal(250275m, DisabilityRules.PensionFor(Content, player, Chile, DisabilityDegree.Total, out string payer));
            Assert.Equal(DisabilityRules.StatePayer, payer);

            // Con mucho ahorro de años anteriores, vive de su ahorro.
            player.PensionFund = 200_000_000;
            decimal own = DisabilityRules.PensionFor(Content, player, Chile, DisabilityDegree.Total, out payer);
            Assert.True(own > 250275m);
            Assert.Equal(DisabilityRules.SavingsPayer, payer);
            Assert.True(DisabilityRules.PensionFor(Content, player, Chile, DisabilityDegree.Partial, out _) < own);
        }

        [Fact]
        public void LaPension_ConSueldoBajo_SubeHastaLaSolidaria()
        {
            LifeSession session = Worker(JobKind.Employee, 300000);

            Assert.Equal(250275m, DisabilityRules.PensionFor(Content, session.World.Player, Chile, DisabilityDegree.Partial, out string payer));
            Assert.Equal(DisabilityRules.InsuredPayer, payer);
        }

        [Fact]
        public void ConContrato_ElIngresoBaseSeVaPromediandoMesAMes()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;

            session.Advance(9);
            while (session.Pending is PendingEvent pending)
            {
                session.Choose(pending.AvailableOptions[0]);
            }

            if (player.Job != null && player.Job.Kind == JobKind.Employee && player.LastPayslip != null)
            {
                Assert.True(player.PensionSalaryBase > 0);
            }
        }

        [Fact]
        public void Aprobada_LaPensionLlegaCadaMes()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            Disability disability = Evaluated(session, Disability.Truth);
            for (int i = 1; disability.Status != DisabilityStatus.Approved; i++)
            {
                disability = Evaluated(session, Disability.Truth, i);
                DisabilityRules.Decide(session.World, Content, player, Chile);
            }

            Assert.True(disability.Pension > 0);
            Assert.Equal(DisabilityRules.JobStep, disability.Step);
            decimal before = player.Money;
            Weeks(session, 9);

            decimal monthly = PayrollCalculator.ToToday(disability.Pension, session.World.EconomyOf("pais.chile")!.PriceIndex);
            decimal paid = player.Money - before;
            Assert.True(paid >= monthly, $"Recibió {paid} y la pensión es {monthly}.");
            Assert.True(paid <= monthly * 3);
            Assert.Equal(0m, paid % monthly);
        }

        [Fact]
        public void Rechazada_SePuedeReclamarConUnExamenNuevo_QueSePaga()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            Proposed(session).Status = DisabilityStatus.Rejected;
            player.Disability!.Decided = session.World.Date;
            player.Disability.Step = DisabilityRules.RejectionStep;
            decimal before = player.Money;
            int afternoons = FreeTimeRules.Left(session.World, Content, player);

            Run(session, "jugador.reclamar_invalidez(1)");

            Assert.Equal(DisabilityStatus.Appealed, player.Disability.Status);
            Assert.True(player.Disability.AppealWithExam);
            Assert.True(player.Money < before);
            Assert.Equal(afternoons - 2, FreeTimeRules.Left(session.World, Content, player));

            Weeks(session, Chile.AppealResponseWeeks + 1);
            Assert.True(player.Disability.Status == DisabilityStatus.Approved || player.Disability.Status == DisabilityStatus.FinalRejected);
            Assert.Equal(1, Mails(session, "correo.invalidez.reclamo_recibido"));
        }

        [Fact]
        public void Rechazada_SinReclamar_QuedaFirmeAlPasarElPlazo_YVuelveALaPega()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            Proposed(session).Status = DisabilityStatus.Rejected;
            player.Disability!.Decided = session.World.Date;
            player.Disability.Step = DisabilityRules.RejectionStep;

            Weeks(session, Chile.AppealWindowWeeks + 6);

            Assert.Equal(DisabilityStatus.FinalRejected, player.Disability.Status);
            Assert.False(DisabilityRules.IsDue(player));
            Assert.False(SickLeaveRules.OnLeave(player, session.World.Date));
            Assert.Contains(session.World.Journal, j => j.TextKey == SickLeaveRules.BackJournal);
        }

        [Fact]
        public void ConInvalidezAprobada_ElJugadorDecideSuPega()
        {
            LifeSession session = Worker(JobKind.Employee, 900000);
            Character player = session.World.Player;
            player.SetFlag(JobSearchRules.WorkingFlag);
            player.Disability = new Disability(session.World.Date, Cause, "secuela.fatiga_cronica", DisabilityStatus.Approved)
            {
                Degree = DisabilityDegree.Partial, Step = DisabilityRules.JobStep, Pension = 450000,
            };
            Assert.Equal("parcial", Read(session, "jugador.invalidez"));
            Assert.Equal("secuela.fatiga_cronica", Read(session, "jugador.secuela"));

            Run(session, "jugador.media_jornada_invalidez()");

            Assert.True(player.Job!.HalfTime);
            Assert.Equal(450000m, player.Job.Salary);
            Assert.True(player.Disability.JobSettled);
            Assert.Contains(session.World.Journal, j => j.TextKey == DisabilityRules.HalfTimeJournal);

            // El paso ya pasó: pedirlo de nuevo no hace nada.
            Run(session, "jugador.dejar_pega_invalidez()");
            Assert.NotNull(player.Job);

            player.Disability.JobSettled = false;
            player.Disability.Step = DisabilityRules.JobStep;
            Run(session, "jugador.dejar_pega_invalidez()");
            Assert.Null(player.Job);
            Assert.False(player.HasFlag(JobSearchRules.WorkingFlag));
            Assert.Contains(session.World.Journal, j => j.TextKey == DisabilityRules.LeftJobJournal);
        }

        [Fact]
        public void LaPropuesta_DetieneElTiempo_EnElMomentoConTuMedico()
        {
            LifeSession session = Worker();
            Proposed(session);

            PendingEvent? moment = null;
            for (int i = 0; i < 4 && moment == null; i++)
            {
                session.Advance(1);
                while (session.Pending is PendingEvent pending)
                {
                    if (pending.EventId == "evento.chile.invalidez.propuesta")
                    {
                        moment = pending;
                        break;
                    }

                    session.Choose(pending.AvailableOptions[0]);
                }
            }

            Assert.NotNull(moment);
            Content.TryGetEvent(moment!.EventId, out EventDefinition? ev);
            session.Choose(ev!.Options.FindIndex(o => o.TextKey == "opcion.invalidez.propuesta.pedir"));
            Assert.Equal(DisabilityStatus.Applied, session.World.Player.Disability!.Status);
        }

        [Fact]
        public void VidasEnCadaPasoDelTramite_VivenSusMomentos()
        {
            var seen = CareerAreaLives.DisabilityEvents(Content, lives: 10);

            Assert.Contains("evento.chile.invalidez.propuesta", seen);
            Assert.Contains("evento.chile.invalidez.comision", seen);
            Assert.Contains("evento.chile.invalidez.rechazo", seen);
            Assert.Contains("evento.chile.invalidez.pega.parcial", seen);
            Assert.Contains("evento.chile.invalidez.pega.total", seen);
        }

        [Fact]
        public void Invalidez_SeGuardaYSeCarga()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            player.Job!.HalfTime = true;
            player.Disability = new Disability(session.World.Date.AddWeeks(-20), Cause, "secuela.fatiga_cronica", DisabilityStatus.Approved)
            {
                Degree = DisabilityDegree.Total, SecondOpinion = true, Applied = session.World.Date.AddWeeks(-18), Statement = Disability.Truth,
                Hearing = session.World.Date.AddWeeks(-15), Decided = session.World.Date.AddWeeks(-7), Folio = 4812, LossPercent = 71,
                Pension = 630000, Payer = DisabilityRules.InsuredPayer, Step = DisabilityRules.JobStep,
            };

            LifeSession loaded = LifeSession.Load(Content, session.SaveToText());

            Disability again = loaded.World.Player.Disability!;
            Assert.Equal(DisabilityStatus.Approved, again.Status);
            Assert.Equal(DisabilityDegree.Total, again.Degree);
            Assert.Equal(player.Disability.Proposed, again.Proposed);
            Assert.Equal(player.Disability.Hearing, again.Hearing);
            Assert.Equal(player.Disability.Decided, again.Decided);
            Assert.Equal(Disability.Truth, again.Statement);
            Assert.Equal(4812, again.Folio);
            Assert.Equal(71, again.LossPercent);
            Assert.Equal(630000m, again.Pension);
            Assert.Equal(DisabilityRules.InsuredPayer, again.Payer);
            Assert.Equal(DisabilityRules.JobStep, again.Step);
            Assert.True(again.SecondOpinion);
            Assert.True(loaded.World.Player.Job!.HalfTime);
        }
    }
}
