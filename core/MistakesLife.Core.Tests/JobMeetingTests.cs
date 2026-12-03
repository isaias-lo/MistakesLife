using System;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Work;
using Newtonsoft.Json.Linq;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// La entrevista en persona en la oficina (D15-3f): en un puesto que pide título, la llamada es
    /// el primer filtro y después te citan a la oficina frente a quien sería tu jefa o jefe; la oferta
    /// llega en persona en las empresas chicas y como carta oferta por correo en las grandes.
    /// </summary>
    public class JobMeetingTests
    {
        private const string Micro = "empresa.tamano.micro";
        private const string Grande = "empresa.tamano.grande";

        /// <summary>Una partida con la llamada por un aviso de software que salió bien: queda citado (busca la semilla).</summary>
        private static LifeSession Cited(out JobCallOutcome outcome, ulong from = 1)
        {
            for (ulong seed = from; seed < from + 20; seed++)
            {
                LifeSession session = JobCallTests.Ringing(seed, office: true);
                JobCallTests.AnswerBest(session);
                outcome = session.FinishCall();
                if (outcome == JobCallOutcome.Meeting)
                {
                    return session;
                }
            }

            throw new InvalidOperationException("En 20 partidas nunca citaron a la oficina.");
        }

        /// <summary>Citado, con la empresa de ese tamaño y ya en el día de la cita (el momento pendiente).</summary>
        private static LifeSession MeetingDay(string sizeId, ulong from = 1)
        {
            LifeSession session = Cited(out _, from);
            JobSearch search = session.World.Player.JobSearch!;
            JobMeeting old = search.Meeting!;
            search.Meeting = new JobMeeting(old.InterviewerId, old.Week, old.Day, old.MinuteOfDay, sizeId);

            // Una empresa de la bolsa siempre es grande: para probar otro tamaño, la cita es en una que no cotiza.
            StockMarketDefinition bolsa = StockMarketRules.Definition(session.Content, "pais.chile")!;
            if (bolsa.ListedCompany(search.CompanyNameId) != null)
            {
                CareerDefinition career = session.Content.GetCareer(session.Content.GetCareerArea(search.Target).CareerId);
                search.CompanyNameId = career.CompanyNames.First(n => bolsa.ListedCompany(n) == null && session.World.Companies.All(c => c.NameId != n));
            }
            JobCallTests.NextWeek(session);
            Assert.True(session.Events.StartNow(session.World, JobMeetingRules.MeetingEventId));
            Assert.True(session.MeetingDue);
            return session;
        }

        /// <summary>Va a la entrevista respondiendo lo que más suma, y en la renta pide <paramref name="renta"/>. Devuelve si quedó.</summary>
        private static bool Attend(LifeSession session, string renta = "llamada.respuesta.renta.aviso")
        {
            JobCallInterview interview = session.StartMeeting();
            while (interview.Current != null)
            {
                JobCallQuestion question = interview.Current;
                int pick = question.Raises != null
                    ? question.OptionKeys.ToList().IndexOf(renta)
                    : question.Points.Select((p, i) => (p, i)).OrderByDescending(x => x.p).First().i;
                session.AnswerMeetingQuestion(pick);
            }

            return session.FinishMeeting();
        }

        /// <summary>Busca una partida donde quede en la oficina con ese tamaño de empresa.</summary>
        private static LifeSession Selected(string sizeId, string renta = "llamada.respuesta.renta.aviso")
        {
            for (ulong from = 1; from < 120; from += 7)
            {
                LifeSession session = MeetingDay(sizeId, from);
                if (Attend(session, renta))
                {
                    return session;
                }
            }

            throw new InvalidOperationException("Nunca quedó en la entrevista en persona.");
        }

        private static int Option(LifeSession session, string textKey)
        {
            EventDefinition definition = session.Content.GetEvent(session.Pending!.EventId);
            return session.Pending.AvailableOptions.First(i => definition.Options[i].TextKey == textKey);
        }

        private static bool Holds(LifeSession session, string eventId) =>
            session.Content.GetEvent(eventId).CompiledConditions!.IsTrue(new EventScope(session.World, session.Content, session.World.Player, null, readOnly: true));

        [Fact]
        public void VidasConCitaEnLaOficina_VivenLaEntrevista_YLaOfertaEnPersonaYPorCorreo()
        {
            // Las vidas que usa la prueba de muchas vidas para ver que estos momentos se pueden vivir.
            System.Collections.Generic.HashSet<string> seen = CareerAreaLives.JobMeetingEvents(RepoPacks.Content, lives: 2);
            Assert.Contains(JobMeetingRules.MeetingEventId, seen);
        }

        [Fact]
        public void LlamadaPorUnPuestoConTitulo_SiSaleBien_TeCitanALaOficina_ConQuienSeriaTuJefatura()
        {
            LifeSession session = Cited(out JobCallOutcome outcome);
            Character player = session.World.Player;
            JobSearch search = player.JobSearch!;

            Assert.Equal(JobCallOutcome.Meeting, outcome);
            Assert.Equal(JobSearchStage.Interview, search.Stage);
            Assert.Null(search.Call);
            Assert.Null(session.Pending);
            JobMeeting meeting = search.Meeting!;
            Assert.Equal(session.World.Date.TotalWeeks + 1, meeting.Week);
            Assert.InRange(meeting.Day, 0, 4);
            Assert.InRange(meeting.MinuteOfDay, JobMeetingRules.FirstMinute, JobMeetingRules.LastMinute);
            Assert.Contains(session.Content.GetCountry("pais.chile").Economy!.Companies!.Sizes, s => s.Id == meeting.SizeId);

            // Quien te entrevista es una persona del juego que todavía no es tu colega.
            Character interviewer = JobMeetingRules.Interviewer(session.World, player)!;
            Assert.InRange(interviewer.AgeInYears(session.World.Date), WorkRules.MinBossAge, WorkRules.MaxBossAge);
            Assert.NotEqual(RelationshipBond.Colleague, player.RelationshipWith(interviewer.Id)?.Bond ?? RelationshipBond.None);

            // Te enteras por correo y tu gente te escribe para desearte suerte.
            Assert.Contains(session.World.Journal, e => e.TextKey == JobMeetingRules.CitedJournal);
            Assert.NotEmpty(session.Content.MailsForJournal(JobMeetingRules.CitedJournal));
            Assert.Contains(session.Content.Chats, c => c.OnJournal.Contains(JobMeetingRules.CitedJournal) && c.From == "madre");

            // Esta semana no pasa el momento de la cita ni el de la entrevista de siempre.
            Assert.False(Holds(session, JobMeetingRules.MeetingEventId));
            Assert.False(Holds(session, "evento.busqueda.entrevista"));
            Assert.False(string.IsNullOrEmpty(new LifePresenter(session).CallEnding(outcome)));
        }

        [Fact]
        public void LlamadaPorCualquierTrabajo_LaOfertaSigueEnLaLlamada_SinCita()
        {
            JobSearch search = new JobSearch(JobSearch.AnyJob);
            Assert.False(JobMeetingRules.NeedsMeeting(RepoPacks.Content, search));

            ContentDatabase content = RepoPacks.Content;
            CareerDefinition trade = content.Careers.First(c => c.IsOccupation && c.Areas.Count > 0);
            CareerAreaDefinition area = trade.Areas[0];
            Assert.False(JobMeetingRules.NeedsMeeting(content, new JobSearch(area.Id) { PositionId = area.EntryPosition.Id }));
            if (area.EntryPosition.NextPositions.Count > 0)
            {
                Assert.True(JobMeetingRules.NeedsMeeting(content, new JobSearch(area.Id) { PositionId = area.EntryPosition.NextPositions[0].Id }));
            }

            CareerAreaDefinition software = content.GetCareerArea("carrera.software.area.desarrollo");
            Assert.True(JobMeetingRules.NeedsMeeting(content, new JobSearch(software.Id) { PositionId = software.EntryPosition.Id }));
        }

        [Fact]
        public void DiaDeLaCita_ElMomentoPasaEnLaSalaDeReuniones_ConQuienTeEntrevista()
        {
            LifeSession session = MeetingDay(Micro);
            EventDefinition moment = session.Content.GetEvent(JobMeetingRules.MeetingEventId);

            Assert.Equal(JobMeetingRules.MeetingPlace, moment.Place);
            Assert.Equal("entrevistador", moment.With);
            Assert.True(Holds(session, JobMeetingRules.MeetingEventId));
            Assert.Equal(JobMeetingRules.Interviewer(session.World, session.World.Player)!.Id, session.Pending!.PersonId);

            var presenter = new LifePresenter(session);
            MeetingView view = presenter.Meeting()!;
            Assert.Equal(MeetingStage.Arriving, view.Stage);
            Assert.Matches(@"^(Lunes|Martes|Miércoles|Jueves|Viernes) \d{1,2}:\d\d$", view.When);
            Assert.Matches("^Sería tu jef[ae]$", view.InterviewerRole);
            Assert.Contains(session.World.Player.FirstName, Assert.Single(view.Lines).Text);
        }

        [Fact]
        public void Entrevista_TresPreguntas_LaUltimaEsLaPretensionDeRenta_ConLasCifrasDelAviso()
        {
            LifeSession session = MeetingDay(Micro);
            var presenter = new LifePresenter(session);

            presenter.StartMeeting();
            JobCallInterview interview = session.MeetingInterview!;
            Assert.Equal(3, interview.Questions.Count);
            Assert.Contains(session.Content.CallQuestionsOfKind(CallQuestionDefinition.InPerson), q => q.Id == interview.Questions[0].AskKey);
            JobCallQuestion renta = interview.Questions[2];
            Assert.Equal("llamada.pregunta.renta", renta.AskKey);
            Assert.Equal(new[] { 0, 0.10, 0.25, -0.07 }, renta.Raises!.ToArray());
            Assert.True(renta.Points[3] > renta.Points[0] && renta.Points[0] > renta.Points[2]);

            Assert.Equal("ENTREVISTA · PREGUNTA 1 DE 3", presenter.Meeting()!.Question!.Header);
            presenter.AnswerMeetingQuestion(0);
            presenter.AnswerMeetingQuestion(0);
            CallQuestionView question = presenter.Meeting()!.Question!;
            Assert.StartsWith("El aviso dice $", question.Remembered);
            Assert.All(question.Answers, a => Assert.StartsWith("$", a.Amount));
            Assert.All(question.Answers, a => Assert.NotNull(a.Hint));
        }

        [Fact]
        public void EmpresaChica_LaOfertaEsEnPersona_ConLoQuePediste_YQuienTeEntrevistoEsTuJefatura()
        {
            LifeSession session = Selected(Micro, "llamada.respuesta.renta.diez");
            Character player = session.World.Player;
            JobSearch search = player.JobSearch!;
            int interviewer = search.Meeting!.InterviewerId;
            decimal posted = search.PostingSalary!.Value;

            Assert.Equal(JobMeetingRules.OfferInPersonEventId, session.Pending!.EventId);
            Assert.True(search.OfferInPerson);
            Assert.Equal(0.10, search.Raise, 6);
            MeetingView view = new LifePresenter(session).Meeting()!;
            Assert.Equal(MeetingStage.Offer, view.Stage);
            Assert.Equal("TE OFRECEN LA PEGA · EN PERSONA", view.Offer!.Stamp);

            session.Choose(Option(session, "opcion.busqueda.oferta_en_persona.aceptar"));

            Assert.NotNull(player.Job);
            Assert.Null(player.JobSearch);
            Assert.Equal(Math.Round(posted * 1.10m, MidpointRounding.AwayFromZero), player.Job!.BaseSalary);
            Assert.Equal(Micro, session.World.CompanyById(player.Job.CompanyId)!.SizeId);
            Assert.Equal(interviewer, player.Team!.BossId);
            Assert.Equal(RelationshipBond.Colleague, player.RelationshipWith(interviewer)!.Bond);
        }

        [Fact]
        public void EmpresaChica_PedirMasEnPersona_LaRespuestaEsAhiMismo()
        {
            LifeSession session = Selected(Micro);

            session.Choose(Option(session, "opcion.busqueda.oferta_en_persona.negociar"));

            JobSearch? search = session.World.Player.JobSearch;
            if (search?.Stage == JobSearchStage.Offer)
            {
                Assert.Equal(JobSearchRules.Improved(search) ? JobMeetingRules.BetterInPersonEventId : JobMeetingRules.SameInPersonEventId, session.Pending!.EventId);
            }
            else
            {
                Assert.Contains(session.World.Journal, e => e.TextKey == JobSearchRules.WithdrawnJournal);
            }
        }

        [Fact]
        public void EmpresaChica_PensarloPasaACartaOfertaPorCorreo()
        {
            LifeSession session = Selected(Micro);

            session.Choose(Option(session, "opcion.busqueda.oferta_en_persona.pensar"));

            JobSearch search = session.World.Player.JobSearch!;
            Assert.Null(session.Pending);
            Assert.True(search.OfferByMail);
            Assert.True(search.MailPending);
            JobCallTests.NextWeek(session);
            Assert.Contains(session.World.Journal, e => e.TextKey == JobMeetingRules.LetterJournal);
        }

        [Fact]
        public void EmpresaGrande_LlegaLaCartaOfertaPorCorreo_LaSemanaSiguiente_YSeNegociaPorCorreo()
        {
            LifeSession session = Selected(Grande);
            Character player = session.World.Player;
            JobSearch search = player.JobSearch!;

            // Al salir de la entrevista todavía no hay oferta que responder: viene en camino.
            Assert.Null(session.Pending);
            Assert.True(search.OfferByMail && search.MailPending);
            Assert.False(Holds(session, JobMeetingRules.LetterEventId));
            Assert.Null(new LifePresenter(session).OfferLetter());

            JobCallTests.NextWeek(session);

            Assert.Contains(session.World.Journal, e => e.TextKey == JobMeetingRules.LetterJournal);
            MailDefinition mail = Assert.Single(session.Content.MailsForJournal(JobMeetingRules.LetterJournal));
            Assert.Equal(MailDefinition.OfferLetterAttachment, mail.Attachment);
            Assert.True(Holds(session, JobMeetingRules.LetterEventId));
            Assert.True(session.Events.StartNow(session.World, JobMeetingRules.LetterEventId));
            OfferLetterView letter = new LifePresenter(session).OfferLetter()!;
            Assert.True(letter.CanReply);
            Assert.StartsWith("$", letter.Gross);
            Assert.True(Money(letter.Net) < Money(letter.Gross));

            session.Choose(Option(session, "opcion.busqueda.carta_oferta.pedir_mas"));

            Assert.True(search.MailPending);
            Assert.False(Holds(session, JobMeetingRules.BetterLetterEventId) || Holds(session, JobMeetingRules.SameLetterEventId));
            JobCallTests.NextWeek(session);
            Assert.False(search.MailPending);
            bool replied = session.World.Journal.Any(e => e.TextKey == JobMeetingRules.ReplyJournal);
            bool withdrawn = session.World.Journal.Any(e => e.TextKey == JobSearchRules.WithdrawnJournal);
            Assert.True(replied ^ withdrawn);
            if (replied)
            {
                Assert.True(Holds(session, JobSearchRules.Improved(search) ? JobMeetingRules.BetterLetterEventId : JobMeetingRules.SameLetterEventId));
            }
        }

        [Fact]
        public void Faltar_LaEmpresaSigueConOtraPersona_YLlegaUnCorreo()
        {
            LifeSession session = MeetingDay(Micro);

            session.Choose(Option(session, JobMeetingRules.MissOptionKey));

            JobSearch search = session.World.Player.JobSearch!;
            Assert.Equal(JobSearchStage.Searching, search.Stage);
            Assert.Null(search.Meeting);
            Assert.Contains(session.World.Journal, e => e.TextKey == JobMeetingRules.MissedJournal);
            Assert.NotEmpty(session.Content.MailsForJournal(JobMeetingRules.MissedJournal));
        }

        [Fact]
        public void SinIrALaCita_PasadoElPlazo_LaEmpresaSigueConOtraPersona()
        {
            LifeSession session = Cited(out _);
            JobSearch search = session.World.Player.JobSearch!;
            int week = search.Meeting!.Week;

            while (session.World.Date.TotalWeeks <= week + JobMeetingRules.GraceWeeks)
            {
                Assert.Equal(JobSearchStage.Interview, search.Stage);
                JobCallTests.NextWeek(session);
            }

            Assert.Equal(JobSearchStage.Searching, search.Stage);
            Assert.Contains(session.World.Journal, e => e.TextKey == JobMeetingRules.MissedJournal);
        }

        [Fact]
        public void Guardado_ConservaLaCita_LoQuePidio_YLaCartaEnCamino()
        {
            LifeSession session = Selected(Grande, "llamada.respuesta.renta.menos");
            JobSearch search = session.World.Player.JobSearch!;

            JobSearch loaded = LifeSession.Load(session.Content, session.SaveToText()).World.Player.JobSearch!;

            Assert.Equal(search.Meeting!.InterviewerId, loaded.Meeting!.InterviewerId);
            Assert.Equal(search.Meeting.Week, loaded.Meeting.Week);
            Assert.Equal(search.Meeting.MinuteOfDay, loaded.Meeting.MinuteOfDay);
            Assert.Equal(Grande, loaded.Meeting.SizeId);
            Assert.Equal(-0.07, loaded.Meeting.AskedRaise!.Value, 6);
            Assert.True(loaded.Meeting.Attended);
            Assert.True(loaded.OfferByMail);
            Assert.True(loaded.MailPending);
            Assert.False(loaded.OfferInPerson);

            // Una partida guardada antes (v68) carga sin cita.
            JObject save = JObject.Parse(new LifeSession(RepoPacks.Content, 5, "pais.chile").SaveToText());
            save["version"] = 68;
            Assert.Null(LifeSession.Load(RepoPacks.Content, save.ToString()).World.Player.JobSearch?.Meeting);
        }

        private static decimal Money(string label) =>
            decimal.Parse(new string(label.Where(char.IsDigit).ToArray()), System.Globalization.CultureInfo.InvariantCulture);
    }
}
