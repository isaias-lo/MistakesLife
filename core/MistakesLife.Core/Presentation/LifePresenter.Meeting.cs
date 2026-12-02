using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;

namespace MistakesLife.Core.Presentation
{
    /// <summary>La entrevista en persona en la oficina y la carta oferta por correo (D15-3f).</summary>
    public sealed partial class LifePresenter
    {
        /// <summary>
        /// La entrevista en la oficina que hay que mostrar ahora (es el día de la cita, están en las
        /// preguntas o te ofrecen la pega ahí mismo); null si no. Mientras exista, la hoja de la
        /// entrevista reemplaza a la del momento, sobre la escena de la sala de reuniones.
        /// </summary>
        public MeetingView? Meeting()
        {
            Character player = Session.World.Player;
            JobSearch? search = player.JobSearch;
            JobMeeting? meeting = search?.Meeting;
            PendingEvent? pending = Session.Pending;
            if (search == null || meeting == null || pending == null || !JobMeetingRules.InPersonEvents.Contains(pending.EventId))
            {
                return null;
            }

            MeetingStage stage = pending.EventId == JobMeetingRules.MeetingEventId
                ? (Session.MeetingInterview != null ? MeetingStage.Talking : MeetingStage.Arriving)
                : MeetingStage.Offer;
            Character? interviewer = JobMeetingRules.Interviewer(Session.World, player);
            string name = interviewer == null ? string.Empty : interviewer.FirstName + " " + interviewer.LastName;
            string role = interviewer == null ? string.Empty : T("ui.entrevista.seria_tu_jefatura." + (interviewer.Sex == Sex.Female ? "f" : "m"));
            string company = search.CompanyNameId == null ? string.Empty : T(search.CompanyNameId);
            string title = PostingTitle(search.Target, search.PositionId);
            return new MeetingView(
                stage,
                company,
                name,
                role,
                interviewer?.Id,
                CallTime(meeting.Day, meeting.MinuteOfDay),
                Text("ui.entrevista.por_aviso", title),
                stage == MeetingStage.Offer ? Array.Empty<CallLineView>() : MeetingTranscript(player, interviewer, company),
                stage == MeetingStage.Talking ? MeetingQuestion(search) : null,
                stage == MeetingStage.Offer ? MeetingOffer(search, pending.EventId) : null);
        }

        /// <summary>Entra a la sala: empiezan las tres preguntas.</summary>
        public void StartMeeting() => Session.StartMeeting();

        /// <summary>Responde la pregunta que va con la respuesta en esa posición.</summary>
        public void AnswerMeetingQuestion(int position) => Session.AnswerMeetingQuestion(position);

        /// <summary>
        /// Termina las preguntas. Devuelve si quedaste: si te la ofrecen en persona, la oferta sigue
        /// en la sala (<see cref="Meeting"/>); si es por correo, la carta llega la semana siguiente.
        /// </summary>
        public bool FinishMeeting() => Session.FinishMeeting();

        /// <summary>No vas a la entrevista: la empresa sigue con otra persona (llega un correo).</summary>
        public void MissMeeting() => Session.MissMeeting();

        /// <summary>Lo que te dice quien te entrevista al despedirse, según cómo terminó.</summary>
        public string MeetingEnding(bool selected)
        {
            JobSearch? search = Session.World.Player.JobSearch;
            if (!selected)
            {
                return T("ui.entrevista.rechazo_dicho");
            }

            return search?.OfferByMail == true ? T("ui.entrevista.carta_dicho") : T("ui.entrevista.oferta_dicho");
        }

        /// <summary>
        /// La carta oferta de la oferta abierta por correo (D15-3f), o null si no hay. Se puede
        /// responder si el momento de la carta está pendiente.
        /// </summary>
        public OfferLetterView? OfferLetter()
        {
            Character player = Session.World.Player;
            JobSearch? search = player.JobSearch;
            if (search == null || search.Stage != JobSearchStage.Offer || !search.OfferByMail || search.MailPending || search.PostingSalary == null)
            {
                return null;
            }

            PendingEvent? pending = Session.Pending;
            bool canReply = pending != null && JobMeetingRules.LetterEvents.Contains(pending.EventId);
            decimal salary = OfferSalary(search, out double index);
            Character? boss = JobMeetingRules.Interviewer(Session.World, player);
            string signer = boss == null ? T("remitente.recursos_humanos")
                : boss.FirstName + " " + boss.LastName + " · " + T("ui.entrevista.seria_tu_jefatura." + (boss.Sex == Sex.Female ? "f" : "m"));
            string? note = !search.Negotiated ? T("ui.carta.plazo")
                : JobSearchRules.Improved(search) ? T("ui.carta.mejor") : T("ui.carta.igual");
            return new OfferLetterView(
                T(search.Negotiated ? "ui.carta.titulo_actualizada" : "ui.carta.titulo"),
                search.CompanyNameId == null ? string.Empty : T(search.CompanyNameId),
                PostingTitle(search.Target, search.PositionId),
                MoneyLabel(salary),
                MoneyLabel(NetOf(player, search.Kind, salary, index)),
                T("ui.llamada.contrato." + search.Kind.ToString().ToLowerInvariant()),
                T("ui.llamada.el_lunes"),
                signer,
                note,
                canReply);
        }

        /// <summary>
        /// La carta oferta adjunta a un correo (su <see cref="MailView.Index"/>): la de la oferta que
        /// sigue abierta; null si ese correo no trae carta o la oferta ya se cerró.
        /// </summary>
        public OfferLetterView? MailOfferLetter(int index)
        {
            Character player = Session.World.Player;
            if (player.Mail == null || index < 0 || index >= player.Mail.Messages.Count)
            {
                return null;
            }

            MailMessage message = player.Mail.Messages[index];
            return Session.Content.Mail(message.MailId)?.Attachment == MailDefinition.OfferLetterAttachment ? OfferLetter() : null;
        }

        private IReadOnlyList<CallLineView> MeetingTranscript(Character player, Character? interviewer, string company)
        {
            string who = interviewer == null ? T("ui.entrevista.entrevista") : interviewer.FirstName.ToUpper(CultureInfo.InvariantCulture);
            string you = T("ui.llamada.tu");
            var lines = new List<CallLineView>
            {
                new CallLineView(who, Text("ui.entrevista.saludo", player.FirstName, interviewer?.FirstName ?? string.Empty, company), false),
            };
            JobCallInterview? interview = Session.MeetingInterview;
            if (interview == null)
            {
                return lines;
            }

            lines.Add(new CallLineView(you, T("ui.entrevista.gracias"), true));
            for (int i = 0; i < interview.Answers.Count; i++)
            {
                JobCallQuestion question = interview.Questions[i];
                int answer = interview.Answers[i];
                string said = T(question.OptionKeys[answer]);
                if (question.Raises != null && RaiseAmount(question.Raises[answer]) is string amount)
                {
                    said += " · " + amount;
                }

                lines.Add(new CallLineView(who, T(question.AskKey), false));
                lines.Add(new CallLineView(you, said, true));
            }

            if (interview.Current != null)
            {
                lines.Add(new CallLineView(who, T(interview.Current.AskKey), false));
            }

            return lines;
        }

        private CallQuestionView? MeetingQuestion(JobSearch search)
        {
            JobCallInterview? interview = Session.MeetingInterview;
            JobCallQuestion? question = interview?.Current;
            if (question == null)
            {
                return null;
            }

            int number = interview!.Answers.Count + 1;
            string header = question.SubjectId == null
                ? Text("ui.entrevista.pregunta_n", number, interview.Questions.Count)
                : Text("ui.entrevista.pregunta_ramo", number, interview.Questions.Count, T(question.SubjectId));
            string? note;
            if (question.Raises != null)
            {
                note = Text("ui.entrevista.el_aviso_dice", RaiseAmount(0) ?? string.Empty);
            }
            else
            {
                QuestionDefinitionOptions(question, out int shown, out int total);
                note = question.SubjectId != null && shown < total ? T("ui.llamada.recuerdas") : null;
            }

            var answers = question.OptionKeys
                .Select((key, i) => new CallAnswerView(
                    T(key),
                    question.HintKeys[i] is string hint && HasText(hint) ? T(hint) : null,
                    question.Raises == null ? null : RaiseAmount(question.Raises[i])))
                .ToList();
            return new CallQuestionView(header, T(question.AskKey), note, answers);
        }

        private CallOfferView MeetingOffer(JobSearch search, string eventId)
        {
            decimal salary = OfferSalary(search, out _);
            string said = eventId == JobMeetingRules.BetterInPersonEventId ? T("ui.entrevista.mejor_dicho")
                : eventId == JobMeetingRules.SameInPersonEventId ? T("ui.entrevista.igual_dicho")
                : Text("ui.entrevista.te_ofrezco", MoneyLabel(salary));
            string stamp = T(eventId == JobMeetingRules.OfferInPersonEventId ? "ui.entrevista.te_ofrecen" : "ui.llamada.nueva_oferta");
            string contract = T("ui.llamada.contrato." + search.Kind.ToString().ToLowerInvariant());
            return new CallOfferView(said, stamp, MoneyLabel(salary), contract, T("ui.llamada.el_lunes"));
        }

        /// <summary>El sueldo bruto de la oferta abierta, a precios de hoy (el del aviso más lo conseguido).</summary>
        private decimal OfferSalary(JobSearch search, out double index)
        {
            Character player = Session.World.Player;
            index = player.Residence == null ? 1 : Session.World.EconomyOf(player.Residence.CountryId)?.PriceIndex ?? 1;
            decimal basis = search.PostingSalary ?? 0;
            return PayrollCalculator.ToToday(Math.Round(basis * (1 + (decimal)search.Raise), MidpointRounding.AwayFromZero), index);
        }

        /// <summary>Lo que pides en la pretensión de renta, a precios de hoy ("$935.000"); null sin sueldo del aviso.</summary>
        private string? RaiseAmount(double raise)
        {
            Character player = Session.World.Player;
            decimal? basis = player.JobSearch?.PostingSalary;
            if (basis == null)
            {
                return null;
            }

            double index = player.Residence == null ? 1 : Session.World.EconomyOf(player.Residence.CountryId)?.PriceIndex ?? 1;
            return MoneyLabel(PayrollCalculator.ToToday(Math.Round(basis.Value * (1 + (decimal)raise), MidpointRounding.AwayFromZero), index));
        }

        /// <summary>El líquido aproximado de ese sueldo bruto, con los descuentos de la ley del país.</summary>
        private decimal NetOf(Character player, JobKind kind, decimal gross, double index)
        {
            PayrollDefinition? payroll = player.Residence == null ? null : Session.Content.GetCountry(player.Residence.CountryId).Economy?.Payroll;
            return payroll == null ? gross : PayrollCalculator.Compute(Session.World.Date, kind, gross, payroll, index).Net;
        }
    }
}
