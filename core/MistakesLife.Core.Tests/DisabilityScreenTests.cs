using System.Collections.Generic;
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
    /// Las pantallas de la invalidez (D8-3b): el expediente "Tu invalidez" en Salud con los pasos del
    /// trámite, la regla del porcentaje, antes y ahora y quién te paga (ideas 1, 5, 6 y 7 del tablero
    /// que eligió Isaias el 05-12-2026), y el dictamen adjunto en el correo. Ningún texto cuenta días.
    /// </summary>
    public class DisabilityScreenTests
    {
        private const string Cause = "diagnostico.cancer";

        private const string Sequel = "secuela.fatiga_cronica";

        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una persona de 40 años en Chile con contrato hace un año, celular y correo.</summary>
        private static LifePresenter Worker()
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
            player.Job = new Job(JobKind.Employee, 900000, 1) { MonthsInJob = 12 };
            var presenter = new LifePresenter(session);
            Run(presenter, "jugador.dar_celular()");
            Run(presenter, "jugador.crear_correo()");
            return presenter;
        }

        private static void Run(LifePresenter presenter, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(presenter.Session.World, Content, presenter.Session.World.Player, null, readOnly: false));

        private static void Weeks(LifePresenter presenter, int weeks) =>
            new WeekCycle().Register(new SickLeaveSystem(Content)).Register(new DisabilitySystem(Content)).Register(new MailSystem(Content))
                .AdvanceWeeks(presenter.Session.World, weeks);

        private static GameDate Today(LifePresenter presenter) => presenter.Session.World.Date;

        private static Disability Applied(LifePresenter presenter)
        {
            var disability = new Disability(Today(presenter), Cause, Sequel, DisabilityStatus.Applied) { Applied = Today(presenter) };
            presenter.Session.World.Player.Disability = disability;
            return disability;
        }

        private static Disability ApprovedTotal(LifePresenter presenter)
        {
            GameDate today = Today(presenter);
            var disability = new Disability(today.AddWeeks(-14), Cause, Sequel, DisabilityStatus.Approved)
            {
                Applied = today.AddWeeks(-12),
                Hearing = today.AddWeeks(-9),
                Decided = today.AddWeeks(-1),
                Degree = DisabilityDegree.Total,
                LossPercent = 72,
                Folio = 4812,
                Pension = 630000,
                Payer = DisabilityRules.InsuredPayer,
            };
            Character player = presenter.Session.World.Player;
            player.Disability = disability;
            player.PensionSalaryBase = 900000;
            return disability;
        }

        /// <summary>Todos los textos que el jugador lee en el expediente.</summary>
        private static IEnumerable<string> Texts(DisabilityView view) =>
            new[] { view.Title, view.Subtitle, view.Stamp, view.StepNote, view.ScaleLabel, view.ScaleNote, view.CompareNote, view.Summary }
                .Concat(view.Steps.SelectMany(s => new[] { s.Label, s.Detail }))
                .Concat(view.Payers.SelectMany(s => new[] { s.Label, s.Detail }))
                .Concat(view.Compare.SelectMany(c => new[] { c.Label, c.Amount }))
                .Concat(view.Lines.SelectMany(l => new[] { l.Title, l.Mark, l.Detail }))
                .Concat(view.Folder.SelectMany(s => new[] { s.Label, s.Detail }))
                .Concat(new[] { view.FolderNote, view.RecordTitle, view.RecordNote })
                .Concat(view.Record);

        private static void NoKeysNorDays(DisabilityView view)
        {
            foreach (string text in Texts(view))
            {
                Assert.DoesNotContain("ui.", text);
                Assert.DoesNotContain("secuela.", text);
                Assert.DoesNotContain("pagador.", text);
                Assert.DoesNotContain(" día", text);
                Assert.DoesNotContain("días", text);
            }
        }

        [Fact]
        public void SinInvalidez_OSoloPropuesta_NoHayExpediente()
        {
            LifePresenter presenter = Worker();
            Assert.Null(presenter.Disability());

            presenter.Session.World.Player.Disability = new Disability(Today(presenter), Cause, Sequel, DisabilityStatus.Proposed);
            Assert.Null(presenter.Disability());
        }

        [Fact]
        public void RecienPedida_ElTramiteVaEnLaComision_YDiceElMesDeLaCitacion()
        {
            LifePresenter presenter = Worker();
            Applied(presenter);

            DisabilityView view = presenter.Disability()!;

            Assert.Equal("Tu invalidez", view.Title);
            Assert.Equal("En trámite", view.Stamp);
            Assert.Equal(MedicalLineView.ToneNeutral, view.StampTone);
            Assert.Equal(new[] { "Pedida", "Comisión", "Dictamen" }, view.Steps.Select(s => s.Label));
            Assert.Equal(new[] { DisabilityStepView.Done, DisabilityStepView.Now, DisabilityStepView.Next }, view.Steps.Select(s => s.State));
            Assert.StartsWith("La comisión médica te cita en ", view.StepNote);
            Assert.Equal(-1, view.LossPercent);
            Assert.Empty(view.Compare);
            Assert.Empty(view.Payers);
            Assert.Equal("Fatiga crónica", view.Lines.Single(l => l.Id == "invalidez.secuela").Mark);
            NoKeysNorDays(view);
        }

        [Fact]
        public void Aprobada_MuestraLaRegla_AntesYAhora_YQuienTePaga()
        {
            LifePresenter presenter = Worker();
            ApprovedTotal(presenter);

            DisabilityView view = presenter.Disability()!;

            Assert.Equal("Invalidez total", view.Stamp);
            Assert.Equal(MedicalLineView.ToneGood, view.StampTone);
            Assert.Equal(72, view.LossPercent);
            Assert.Equal(50, view.PartialFrom);
            Assert.Equal(67, view.TotalFrom);
            Assert.Equal("72 % · invalidez total", view.ScaleLabel);
            Assert.All(view.Steps, s => Assert.Equal(DisabilityStepView.Done, s.State));
            Assert.Equal(string.Empty, view.StepNote);

            Assert.Equal(new[] { "Tu sueldo", "Tu pensión" }, view.Compare.Select(c => c.Label));
            double index = presenter.Session.World.EconomyOf("pais.chile")!.PriceIndex;
            decimal pension = System.Math.Round(PayrollCalculator.ToToday(630000, index), 0, System.MidpointRounding.AwayFromZero);
            Assert.Equal("$" + pension.ToString("N0", new System.Globalization.NumberFormatInfo { NumberGroupSeparator = ".", NumberDecimalDigits = 0 }), view.Compare[1].Amount);
            Assert.Contains("menos al mes", view.CompareNote);
            Assert.Contains("menos al año", view.CompareNote);
            Assert.Equal(MedicalLineView.ToneBad, view.CompareTone);

            Assert.Equal(4, view.Payers.Count);
            Assert.Equal("Tu AFP, con el seguro de invalidez", view.Payers[2].Label);
            Assert.Equal(DisabilityStepView.Now, view.Payers[2].State);
            // En Chile la pensión pasa a ser de vejez a la edad legal: 60 las mujeres y 65 los hombres.
            Assert.Equal(presenter.Session.World.Player.Sex == Sex.Female ? "a los 60" : "a los 65", view.Payers[3].Detail);
            Assert.Equal("Jornada completa", view.Lines.Single(l => l.Id == "invalidez.pega").Mark);
            NoKeysNorDays(view);
        }

        [Fact]
        public void Rechazada_DiceHastaQueMesPuedesReclamar()
        {
            LifePresenter presenter = Worker();
            Disability disability = Applied(presenter);
            disability.Hearing = Today(presenter);
            disability.Status = DisabilityStatus.Rejected;
            disability.Decided = Today(presenter);
            disability.LossPercent = 42;

            DisabilityView view = presenter.Disability()!;

            Assert.Equal("Rechazada", view.Stamp);
            Assert.Equal(MedicalLineView.ToneBad, view.StampTone);
            Assert.Equal("42 % · Rechazada", view.ScaleLabel);
            Assert.StartsWith("Puedes reclamar hasta ", view.StepNote);
            Assert.Equal("Puedes reclamar", view.Lines.Single(l => l.Id == "invalidez.reclamo").Mark);
            NoKeysNorDays(view);
        }

        [Fact]
        public void ElDictamen_LlegaAdjuntoAlCorreo_SinLosPasosDelTramite()
        {
            LifePresenter presenter = Worker();
            Disability disability = Applied(presenter);
            disability.Status = DisabilityStatus.Evaluated;
            disability.Statement = Disability.Truth;
            disability.Hearing = Today(presenter);

            Weeks(presenter, Content.DisabilityRules("pais.chile")!.RulingWeeks + 1);

            List<MailMessage> messages = presenter.Session.World.Player.Mail!.Messages.ToList();
            int index = messages.FindIndex(m => Content.Mail(m.MailId)?.Attachment == MailDefinition.DisabilityRulingAttachment);
            Assert.True(index >= 0, "No llegó el correo con el dictamen.");

            DisabilityView paper = presenter.MailDisability(index)!;
            Assert.Equal("Dictamen de invalidez", paper.Title);
            Assert.Empty(paper.Steps);
            Assert.InRange(paper.LossPercent, 0, 100);
            Assert.Contains(paper.Stamp, new[] { "Invalidez total", "Invalidez parcial", "Rechazada" });
            NoKeysNorDays(paper);

            int other = messages.FindIndex(m => Content.Mail(m.MailId)?.Attachment != MailDefinition.DisabilityRulingAttachment);
            if (other >= 0)
            {
                Assert.Null(presenter.MailDisability(other));
            }
        }

        [Fact]
        public void SiGanasteElReclamo_ElCorreoDelPrimerDictamenSigueDiciendoRechazada()
        {
            LifePresenter presenter = Worker();
            var world = presenter.Session.World;
            Disability disability = Applied(presenter);
            disability.Status = DisabilityStatus.Rejected;
            disability.Decided = Today(presenter);
            disability.LossPercent = 40;
            world.WriteJournal(world.Player.Id, DisabilityRules.RejectedJournal);
            Weeks(presenter, 1);
            int index = world.Player.Mail!.Messages.ToList().FindIndex(m => m.MailId == "correo.invalidez.rechazada");
            Assert.True(index >= 0, "No llegó el correo del rechazo.");

            Weeks(presenter, 10);
            disability.Status = DisabilityStatus.Approved;
            disability.Degree = DisabilityDegree.Partial;
            disability.LossPercent = 58;
            disability.Decided = Today(presenter);
            disability.Pension = 400000;
            disability.Payer = DisabilityRules.InsuredPayer;

            DisabilityView paper = presenter.MailDisability(index)!;
            Assert.Equal("Rechazada", paper.Stamp);
            Assert.Equal(-1, paper.LossPercent);
            Assert.Equal("Menos de 50 % · rechazada", paper.ScaleLabel);
            Assert.Equal("Invalidez parcial", presenter.Disability()!.Stamp);
        }

        [Fact]
        public void LaCarpetaQueLlevas_TraeCarnetInformeYLicencias_YLosExamenesLosPideLaComision()
        {
            LifePresenter presenter = Worker();
            Run(presenter, "jugador.dar_licencia('" + Cause + "', 30)");
            Applied(presenter);

            DisabilityView view = presenter.Disability()!;

            Assert.Equal(new[] { "Carnet de identidad", "Informe de tu médica", "Tus licencias", "Exámenes" }, view.Folder.Select(f => f.Label));
            Assert.Equal(DisabilityStepView.Next, view.Folder.Last().State);
            Assert.Contains("los pide la comisión", view.Folder.Last().Detail);
            Assert.Contains("no deciden solos", view.FolderNote);
            Assert.Empty(view.Record);
            Assert.Equal(string.Empty, view.RecordTitle);
            NoKeysNorDays(view);
        }

        [Fact]
        public void CitadoALaComision_LaSalaSeVeConQuienPreside_YLoQueContasteQuedaEnElActa()
        {
            LifePresenter presenter = Worker();
            LifeSession session = presenter.Session;
            Applied(presenter);

            PendingEvent? hearing = null;
            for (int week = 0; week < 30 && hearing == null; week++)
            {
                session.Advance(1);
                while (session.Pending is PendingEvent pending)
                {
                    if (pending.EventId == "evento.chile.invalidez.comision")
                    {
                        hearing = pending;
                        break;
                    }

                    session.Choose(pending.AvailableOptions[0]);
                }
            }

            Assert.NotNull(hearing);
            Disability disability = session.World.Player.Disability!;
            Assert.NotNull(disability.BoardDoctorId);
            MomentSceneView scene = presenter.MomentScene()!;
            Assert.Equal(MomentSceneView.Out, scene.Scene);
            Assert.Equal(DisabilityRules.BoardShape, scene.Outing!.Shape);
            Assert.Equal(disability.BoardDoctorId, scene.Outing.Companion!.Id);
            Assert.Equal("Preside la comisión", scene.Outing.Companion.Relation);

            DisabilityRules.Testify(session.World, session.World.Player, Disability.Downplayed);
            DisabilityView view = presenter.Disability()!;

            Assert.Equal("Acta · Comisión Médica Regional", view.RecordTitle);
            Assert.StartsWith("Refiere molestias leves", view.Record[0]);
            Assert.Contains("más limitación de la que refiere", view.Record[2]);
            Assert.StartsWith("Tres médicos · presidió ", view.RecordNote);
            Assert.All(view.Folder.Take(view.Folder.Count - 1), f => Assert.Equal(DisabilityStepView.Done, f.State));
            Assert.Equal(DisabilityStepView.Next, view.Folder.Last().State);
            NoKeysNorDays(view);
        }

        [Fact]
        public void LoQueContasteConLaVerdad_QuedaEnElActaConTuSecuela()
        {
            LifePresenter presenter = Worker();
            Disability disability = Applied(presenter);
            DisabilityRules.Testify(presenter.Session.World, presenter.Session.World.Player, Disability.Truth);

            DisabilityView view = presenter.Disability()!;

            Assert.Equal("Refiere cansancio que no se le pasa con el descanso. Lo cuenta con calma y con ejemplos de su rutina.", view.Record[0]);
            Assert.Equal("Trae carnet e informe de su médica tratante.", view.Record[1]);
            Assert.Equal("Tres médicos · cada respuesta queda escrita.", view.RecordNote);
            Assert.Null(disability.BoardDoctorId);
        }
    }
}
