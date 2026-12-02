using System;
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
using Newtonsoft.Json.Linq;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Las llamadas del celular (D15-3e): cuando una empresa del portal te llama, suena el celular,
    /// contestas tres preguntas que salen de tu vida y la oferta sigue en la misma llamada. Si
    /// cortas, queda perdida y puedes devolverla unos días.
    /// </summary>
    public class JobCallTests
    {
        private const string Instituto = "carrera.software.nivel.analista_programador";
        private const string Portales = "busqueda.forma.portales";

        internal static void Run(LifeSession session, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(session.World, session.Content, session.World.Player, null, readOnly: false));

        /// <summary>Un jugador de 25 años que busca trabajo (con título de analista programador si se pide) y con celular si se pide.</summary>
        internal static LifeSession Searching(ulong seed = 3, bool degree = true, bool phone = true)
        {
            var session = new LifeSession(RepoPacks.Content, seed, "pais.chile");
            session.TimeMachine.Enabled = false;
            Character player = session.World.Player;
            int weeks = 25 * Time.GameDate.WeeksPerYear - player.AgeInWeeks(session.World.Date);
            new WeekCycle().AdvanceWeeks(session.World, weeks);
            if (degree)
            {
                Run(session, $"estudiar('{Instituto}')");
                Run(session, "jugador.titularse()");
            }

            if (phone)
            {
                Run(session, "jugador.dar_celular()");
            }

            Run(session, "jugador.marcar('buscando_trabajo')");
            return session;
        }

        /// <summary>
        /// Una empresa del portal llama esta semana: por un aviso de cualquier trabajo (la oferta sigue
        /// en la llamada) o, con <paramref name="office"/>, por uno de desarrollo de software, que pide
        /// título (si sale bien, te citan a la oficina, D15-3f).
        /// </summary>
        internal static JobApplication Call(LifeSession session, bool office = false)
        {
            Character player = session.World.Player;
            IReadOnlyList<JobPosting> postings = JobPortalRules.Postings(session.World, session.Content, player.Residence!.CountryId);
            JobPosting posting = office
                ? postings.FirstOrDefault(p => p.Target == "carrera.software.area.desarrollo") ?? postings.First(p => p.Target != JobSearch.AnyJob)
                : postings.FirstOrDefault(p => p.Target == JobSearch.AnyJob)
                    ?? new JobPosting("aviso.prueba", JobSearchRules.Definition(session.Content, player)!.Companies[0], JobSearch.AnyJob, null, 0, 500000);
            JobSearch search = player.JobSearch ??= new JobSearch(posting.Target);
            search.MethodId = Portales;
            int week = session.World.Date.TotalWeeks;
            var application = new JobApplication(posting.Id, posting.CompanyNameId, posting.Target, posting.PositionId, posting.Salary, week, week, JobApplicationOutcome.Call);
            search.PortalApplications.Add(application);
            JobPortalRules.DeliverAnswers(session.World, session.Content, player);
            return application;
        }

        /// <summary>Suena el celular y el momento de la llamada queda pendiente.</summary>
        internal static LifeSession Ringing(ulong seed = 3, bool degree = true, bool office = false)
        {
            LifeSession session = Searching(seed, degree);
            Call(session, office);
            Assert.True(session.Events.StartNow(session.World, JobCallRules.CallEventId));
            Assert.True(session.CallRinging);
            return session;
        }

        internal static void NextWeek(LifeSession session) =>
            new WeekCycle().Register(new JobSearchSystem(session.Content)).AdvanceWeek(session.World);

        /// <summary>Responde lo que más suma en cada pregunta.</summary>
        internal static void AnswerBest(LifeSession session)
        {
            JobCallInterview interview = session.StartCall();
            while (interview.Current != null)
            {
                JobCallQuestion question = interview.Current;
                int best = question.Points.Select((p, i) => (p, i)).OrderByDescending(x => x.p).First().i;
                session.AnswerCallQuestion(best);
            }
        }

        [Fact]
        public void VidasConCelularQuePostulan_SaleElMomentoDeLaLlamada()
        {
            // Las vidas que usa la prueba de muchas vidas para ver que la llamada se puede vivir.
            Assert.Contains(JobCallRules.CallEventId, CareerAreaLives.JobCallEvents(RepoPacks.Content, lives: 2));
        }

        [Fact]
        public void Llamado_ConCelular_SuenaElCelular_ConAlguienDeSeleccionDelPais_YNoElMomentoDeEntrevista()
        {
            LifeSession session = Searching();
            Character player = session.World.Player;

            JobApplication application = Call(session);

            JobCall call = player.JobSearch!.Call!;
            NamePool names = session.Content.GetCountry("pais.chile").Names;
            string[] parts = call.CallerName.Split(' ');
            Assert.Contains(parts[0], call.CallerFemale ? names.Female : names.Male);
            Assert.Contains(parts[1], names.Surnames);
            Assert.Equal(application.PostingId, call.PostingId);
            Assert.InRange(call.Day, 0, 4);
            Assert.InRange(call.MinuteOfDay, JobCallRules.FirstMinute, JobCallRules.LastMinute);
            Assert.True(JobCallRules.Ringing(player));
            Assert.DoesNotContain(session.World.Journal, e => e.TextKey == JobSearchRules.InterviewJournal);
            EventDefinition interview = session.Content.GetEvent("evento.busqueda.entrevista");
            Assert.False(interview.CompiledConditions!.IsTrue(new EventScope(session.World, session.Content, player, null, readOnly: true)));
            EventDefinition ring = session.Content.GetEvent(JobCallRules.CallEventId);
            Assert.True(ring.CompiledConditions!.IsTrue(new EventScope(session.World, session.Content, player, null, readOnly: true)));
            Assert.NotNull(ring.Place);
        }

        [Fact]
        public void Llamado_SinCelular_SigueComoAntes_ConElCorreoDelLlamado()
        {
            LifeSession session = Searching(phone: false);

            Call(session);

            Assert.Null(session.World.Player.JobSearch!.Call);
            Assert.Equal(JobSearchStage.Interview, session.World.Player.JobSearch.Stage);
            Assert.Contains(session.World.Journal, e => e.TextKey == JobSearchRules.InterviewJournal);
        }

        [Fact]
        public void Contestar_TresPreguntas_PorQueLaEmpresa_UnErrorRealDelDiario_YUnRamoDeTuCarrera()
        {
            LifeSession session = Ringing();
            session.World.WriteJournal(session.World.Player.Id, "diario.estudios.ramo_reprobado");

            JobCallInterview interview = session.StartCall();

            Assert.Equal(JobCallRules.Questions, interview.Questions.Count);
            Assert.Equal("llamada.pregunta.motivo", interview.Questions[0].AskKey);
            Assert.Equal("llamada.pregunta.error", interview.Questions[1].AskKey);
            Assert.Equal("llamada.respuesta.error.ramo_reprobado", interview.Questions[1].OptionKeys[0]);
            Assert.DoesNotContain("llamada.respuesta.error.despido", interview.Questions[1].OptionKeys);
            Assert.Contains("llamada.respuesta.error.ninguno", interview.Questions[1].OptionKeys);
            JobCallQuestion subject = interview.Questions[2];
            Assert.NotNull(subject.SubjectId);
            Assert.Contains(session.Content.QuestionSets, s => s.StageId == "carrera.software" && s.SubjectId == subject.SubjectId);
            Assert.NotNull(subject.CorrectPosition);
            Assert.Equal(JobCallRules.CorrectPoints, subject.Points[subject.CorrectPosition!.Value]);
            Assert.All(subject.OptionKeys, k => Assert.True(session.Content.HasText(k), k));
        }

        [Fact]
        public void Contestar_SinTituloNiErrores_LaSegundaEsAlgoChicoODecirQueNo_YLaTerceraEsGeneral()
        {
            LifeSession session = Ringing(degree: false);

            JobCallInterview interview = session.StartCall();

            Assert.Equal(new[] { "llamada.respuesta.error.chico", "llamada.respuesta.error.ninguno" }, interview.Questions[1].OptionKeys);
            Assert.True(interview.Questions[1].Points[0] > interview.Questions[1].Points[1]);
            Assert.Null(interview.Questions[2].SubjectId);
            Assert.Contains(session.Content.CallQuestionsOfKind(CallQuestionDefinition.General), q => q.Id == interview.Questions[2].AskKey);
        }

        [Fact]
        public void Contestar_SiTeVaBien_LaOfertaSigueEnLaMismaLlamada_YAceptarTeContrata()
        {
            bool sawOffer = false, sawRejection = false;
            for (ulong seed = 1; seed <= 12 && !(sawOffer && sawRejection); seed++)
            {
                LifeSession session = Ringing(seed);
                Character player = session.World.Player;
                string company = player.JobSearch!.CompanyNameId!;
                AnswerBest(session);
                JobCallOutcome outcome = session.FinishCall();

                PhoneCall logged = player.Phone!.Calls.Last();
                Assert.Equal(PhoneCallStatus.Answered, logged.Status);
                Assert.Equal(company, logged.CompanyNameId);
                Assert.True(logged.Seconds > JobCallRules.GreetingSeconds);
                if (outcome == JobCallOutcome.Offer)
                {
                    sawOffer = true;
                    Assert.Equal(JobCallRules.OfferEventId, session.Pending!.EventId);
                    EventDefinition offer = session.Content.GetEvent(JobCallRules.OfferEventId);
                    int accept = session.Pending.AvailableOptions.First(i => offer.Options[i].TextKey == "opcion.busqueda.oferta.aceptar");
                    session.Choose(accept);
                    Assert.NotNull(player.Job);
                    Assert.Null(player.JobSearch);
                    Assert.Null(session.Pending);
                }
                else
                {
                    sawRejection = true;
                    Assert.Equal(JobCallOutcome.Rejected, outcome);
                    Assert.Null(player.JobSearch!.Call);
                    Assert.Equal(JobSearchStage.Searching, player.JobSearch.Stage);
                    Assert.Contains(session.World.Journal, e => e.TextKey == JobSearchRules.RejectionJournal);
                }
            }

            Assert.True(sawOffer);
            Assert.True(sawRejection);
        }

        [Fact]
        public void PedirMasSueldo_LaRespuestaLlegaEnLaMismaLlamada()
        {
            for (ulong seed = 1; seed <= 20; seed++)
            {
                LifeSession session = Ringing(seed);
                AnswerBest(session);
                if (session.FinishCall() != JobCallOutcome.Offer)
                {
                    continue;
                }

                EventDefinition offer = session.Content.GetEvent(JobCallRules.OfferEventId);
                session.Choose(session.Pending!.AvailableOptions.First(i => offer.Options[i].TextKey == "opcion.busqueda.oferta.negociar"));
                JobSearch? search = session.World.Player.JobSearch;
                if (search?.Stage == JobSearchStage.Offer)
                {
                    Assert.Equal(search.Raise > 0 ? JobCallRules.BetterOfferEventId : JobCallRules.SameOfferEventId, session.Pending!.EventId);
                }
                else
                {
                    Assert.Null(session.Pending);
                    Assert.Contains(session.World.Journal, e => e.TextKey == JobSearchRules.WithdrawnJournal);
                }

                return;
            }

            Assert.Fail("En 20 partidas nunca ofrecieron la pega.");
        }

        [Fact]
        public void Cortar_QuedaPerdida_TeDejanUnCorreo_YPuedesDevolverla()
        {
            LifeSession session = Ringing();
            Character player = session.World.Player;

            session.HangUpCall();

            Assert.Null(session.Pending);
            Assert.Equal(PhoneCallStatus.Missed, player.Phone!.Calls.Last().Status);
            Assert.Equal(0, player.Phone.Calls.Last().Seconds);
            Assert.Contains(session.World.Journal, e => e.TextKey == JobCallRules.MissedJournal);
            Assert.NotEmpty(session.Content.MailsForJournal(JobCallRules.MissedJournal));
            Assert.True(JobCallRules.CanCallBack(session.World, player));
            Assert.False(JobCallRules.Ringing(player));

            Assert.True(session.CallBack());

            Assert.True(session.CallRinging);
            Assert.True(player.JobSearch!.Call!.Returned);
            AnswerBest(session);
            session.FinishCall();
            Assert.Equal(PhoneCallStatus.Returned, player.Phone.Calls.Last().Status);
        }

        [Fact]
        public void LlamadaPerdida_SinDevolverATiempo_LaEmpresaSigueConOtraPersona()
        {
            LifeSession session = Ringing();
            Character player = session.World.Player;
            session.HangUpCall();
            int until = player.JobSearch!.Call!.CallbackUntilWeek;

            // Mientras dura el plazo se puede devolver; la primera semana después, la empresa sigue con otra persona.
            while (player.JobSearch!.Stage == JobSearchStage.Interview)
            {
                Assert.True(session.World.Date.TotalWeeks <= until);
                Assert.True(JobCallRules.CanCallBack(session.World, player));
                NextWeek(session);
            }

            Assert.Equal(JobSearchStage.Searching, player.JobSearch!.Stage);
            Assert.Null(player.JobSearch.Call);
            Assert.False(session.CallBack());
            Assert.Contains(session.World.Journal, e => e.TextKey == JobCallRules.ExpiredJournal);
            Assert.NotEmpty(session.Content.MailsForJournal(JobCallRules.ExpiredJournal));
        }

        [Fact]
        public void ElegirSinPreguntas_ContestaConPuntosDeSiempre()
        {
            LifeSession session = Ringing();
            EventDefinition ring = session.Content.GetEvent(JobCallRules.CallEventId);

            session.Choose(session.Pending!.AvailableOptions.First(i => ring.Options[i].TextKey == JobCallRules.AnswerOptionKey));

            Assert.NotEqual(JobSearchStage.Interview, session.World.Player.JobSearch?.Stage ?? JobSearchStage.Searching);
            Assert.Equal(PhoneCallStatus.Answered, session.World.Player.Phone!.Calls.Last().Status);
        }

        [Fact]
        public void Guardado_ConservaLaLlamadaPerdidaYElHistorial_YLosCelularesViejosRecibenLaAppLlamadas()
        {
            LifeSession session = Ringing();
            session.HangUpCall();
            Character player = session.World.Player;

            Character loaded = LifeSession.Load(session.Content, session.SaveToText()).World.Player;

            Assert.Equal(player.JobSearch!.Call!.CallerName, loaded.JobSearch!.Call!.CallerName);
            Assert.True(loaded.JobSearch.Call.Missed);
            Assert.Equal(player.JobSearch.Call.CallbackUntilWeek, loaded.JobSearch.Call.CallbackUntilWeek);
            PhoneCall call = Assert.Single(loaded.Phone!.Calls);
            Assert.Equal(PhoneCallStatus.Missed, call.Status);
            Assert.Equal(player.Phone!.Calls[0].MinuteOfDay, call.MinuteOfDay);

            JObject save = JObject.Parse(session.SaveToText());
            save["version"] = 67;
            JObject phone = save.SelectTokens("world.characters[*].phone").OfType<JObject>().First(p => ((JArray)p["apps"]!).Any(a => (string?)a == "app.llamadas"));
            ((JArray)phone["apps"]!).Where(a => (string?)a == "app.llamadas").ToList().ForEach(a => a.Remove());
            Assert.Contains(JobCallRules.AppId, LifeSession.Load(session.Content, save.ToString()).World.Player.Phone!.Apps);
        }

        [Fact]
        public void Pantalla_LaLlamadaSuena_DespuesLaConversacionEscrita_YLaOfertaConSueldo()
        {
            for (ulong seed = 1; seed <= 12; seed++)
            {
                LifeSession session = Ringing(seed);
                var presenter = new LifePresenter(session);

                PhoneCallView ringing = presenter.Call()!;
                Assert.Equal(PhoneCallStage.Ringing, ringing.Stage);
                Assert.Equal(session.World.Player.JobSearch!.Call!.CallerName, ringing.CallerName);
                Assert.Equal(2, ringing.CallerInitials.Length);
                Assert.Matches(@"^(Lunes|Martes|Miércoles|Jueves|Viernes) \d{1,2}:\d\d$", ringing.When);
                Assert.StartsWith("Selección · ", ringing.Role);
                Assert.Contains(session.World.Player.FirstName, Assert.Single(ringing.Transcript).Text);

                presenter.AnswerCall();
                PhoneCallView talking = presenter.Call()!;
                Assert.Equal(PhoneCallStage.Talking, talking.Stage);
                Assert.Equal("PREGUNTA 1 DE 3", talking.Question!.Header);
                Assert.Equal(3, talking.Question.Answers.Count);
                Assert.All(talking.Question.Answers, a => Assert.NotNull(a.Hint));
                Assert.Equal("TÚ", talking.Transcript[1].Speaker);
                Assert.True(talking.Transcript[1].Mine);

                presenter.AnswerCallQuestion(0);
                PhoneCallView second = presenter.Call()!;
                Assert.Equal("PREGUNTA 2 DE 3", second.Question!.Header);
                Assert.Equal(second.Question.Ask, second.Transcript.Last().Text);
                presenter.AnswerCallQuestion(0);
                Assert.Contains("DE TU RAMO", presenter.Call()!.Question!.Header);
                presenter.AnswerCallQuestion(0);

                JobCallOutcome outcome = presenter.FinishCall();
                if (outcome != JobCallOutcome.Offer)
                {
                    Assert.Null(presenter.Call());
                    Assert.False(string.IsNullOrEmpty(presenter.CallEnding(outcome)));
                    continue;
                }

                PhoneCallView offer = presenter.Call()!;
                Assert.Equal(PhoneCallStage.Offer, offer.Stage);
                Assert.Equal("TE OFRECEN LA PEGA", offer.Offer!.Stamp);
                Assert.StartsWith("$", offer.Offer.Salary);
                Assert.Equal("Con contrato", offer.Offer.Contract);
                Assert.StartsWith("Llamada terminada · ", offer.Clock);
                return;
            }

            Assert.Fail("En 12 partidas nunca ofrecieron la pega.");
        }

        [Fact]
        public void AppLlamadas_MuestraLaPerdidaConSuPlazo_YLaContestadaConSuDuracion()
        {
            LifeSession session = Ringing();
            var presenter = new LifePresenter(session);
            Assert.Equal(JobCallRules.AppId, presenter.Phone().Apps.First(a => a.AppId == JobCallRules.AppId).AppId);
            Assert.Equal("Todavía no tienes llamadas.", presenter.CallLog().Empty);

            presenter.HangUpCall();

            CallLogView log = presenter.CallLog();
            CallLogEntryView missed = Assert.Single(log.Calls);
            Assert.Equal("PERDIDA · Te dejó un mensaje", missed.Status);
            Assert.True(missed.CanCallBack);
            Assert.NotNull(log.Deadline);
            Assert.Equal(1, presenter.Phone().Apps.First(a => a.AppId == JobCallRules.AppId).Unread);
            Assert.Null(presenter.Call());

            Assert.True(presenter.CallBack());
            Assert.True(presenter.Call()!.Returned);
            presenter.AnswerCall();
            Assert.Contains("gracias por devolver", presenter.Call()!.Transcript[0].Text);
            AnswerBest(session);
            presenter.FinishCall();

            log = presenter.CallLog();
            Assert.Equal(2, log.Calls.Count);
            Assert.StartsWith("DEVOLVISTE · ", log.Calls[0].Status);
            Assert.False(log.Calls[1].CanCallBack);
            Assert.Null(log.Deadline);
        }

        [Fact]
        public void TodoCelularNuevo_TraeLaAppLlamadas()
        {
            LifeSession session = Searching();

            Assert.Contains(JobCallRules.AppId, session.World.Player.Phone!.Apps);
        }
    }
}
