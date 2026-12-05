using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Las llamadas del celular (D15-3e): la llamada en curso y la app Llamadas.</summary>
    public sealed partial class LifePresenter
    {
        /// <summary>
        /// La llamada de una empresa que hay que mostrar ahora (suena, están hablando o te ofrecen
        /// la pega); null si no hay ninguna. Mientras exista, la pantalla de llamada reemplaza a la
        /// del momento.
        /// </summary>
        public PhoneCallView? Call()
        {
            Character player = Session.World.Player;
            JobSearch? search = player.JobSearch;
            JobCall? call = search?.Call;
            PendingEvent? pending = Session.Pending;
            if (search == null || call == null || call.Missed || pending == null || !JobCallRules.CallEvents.Contains(pending.EventId))
            {
                return null;
            }

            PhoneCallStage stage = pending.EventId == JobCallRules.CallEventId
                ? (Session.CallInterview != null ? PhoneCallStage.Talking : PhoneCallStage.Ringing)
                : PhoneCallStage.Offer;
            string company = search.CompanyNameId == null ? string.Empty : T(search.CompanyNameId);
            string title = PostingTitle(search.Target, search.PositionId);
            int ago = Session.World.Date.TotalWeeks - call.AppliedWeek;
            string applied = call.Returned ? T("ui.llamada.devuelves")
                : ago <= 0 ? T("ui.llamada.postulaste_hoy")
                : ago == 1 ? T("ui.llamada.postulaste_semana")
                : Text("ui.llamada.postulaste_semanas", ago);
            string clock = Text(stage == PhoneCallStage.Offer ? "ui.llamada.terminada" : "ui.llamada.en_llamada", CallClock(call.Seconds));
            return new PhoneCallView(
                stage,
                call.CallerName,
                NameInitials(call.CallerName),
                Text("ui.llamada.seleccion", company),
                Text("ui.llamada.por_aviso", title),
                applied,
                CallTime(call.Day, call.MinuteOfDay),
                clock,
                call.Returned,
                stage == PhoneCallStage.Offer ? Array.Empty<CallLineView>() : Transcript(player, call, company, title),
                stage == PhoneCallStage.Talking ? CallQuestion(player) : null,
                stage == PhoneCallStage.Offer ? CallOffer(search, pending.EventId) : null);
        }

        /// <summary>Contesta la llamada que suena: empiezan las tres preguntas.</summary>
        public void AnswerCall() => Session.StartCall();

        /// <summary>Responde la pregunta que va con la respuesta en esa posición.</summary>
        public void AnswerCallQuestion(int position) => Session.AnswerCallQuestion(position);

        /// <summary>Termina las preguntas: dice si te ofrecen la pega, siguen con otros o ya quedaste.</summary>
        public JobCallOutcome FinishCall() => Session.FinishCall();

        /// <summary>
        /// Elige una opción de la oferta dentro de la llamada (aceptar, pedir más o no): dice si
        /// la llamada sigue con otra oferta, si quedaste, si dijiste que no o si retiraron la oferta.
        /// </summary>
        public JobCallOutcome ChooseInCall(int optionPosition)
        {
            Character player = Session.World.Player;
            int journal = Session.World.Journal.Count;
            Choose(optionPosition);
            if (Call() != null)
            {
                return JobCallOutcome.Offer;
            }

            if (player.JobSearch == null && player.Job != null)
            {
                return JobCallOutcome.Hired;
            }

            bool withdrawn = Session.World.Journal.Skip(journal).Any(e => e.CharacterId == player.Id && e.TextKey == JobSearchRules.WithdrawnJournal);
            return withdrawn ? JobCallOutcome.Withdrawn : JobCallOutcome.Declined;
        }

        /// <summary>Corta la llamada que suena: queda perdida.</summary>
        public void HangUpCall() => Session.HangUpCall();

        /// <summary>Devuelve la llamada perdida desde la app Llamadas. Devuelve si se pudo.</summary>
        public bool CallBack() => Session.CallBack();

        /// <summary>Lo que dice quien llama al terminar, según cómo terminó.</summary>
        public string CallEnding(JobCallOutcome outcome) => T(outcome switch
        {
            JobCallOutcome.Hired => "ui.llamada.contratado_dicho",
            JobCallOutcome.Declined => "ui.llamada.rechazaste_dicho",
            JobCallOutcome.Withdrawn => "ui.llamada.retirada_dicho",
            JobCallOutcome.Meeting => "ui.llamada.citacion_dicho",
            _ => "ui.llamada.rechazo_dicho",
        });

        /// <summary>La app Llamadas: el historial (la más nueva primero) y la que puedes devolver.</summary>
        public CallLogView CallLog()
        {
            Character player = Session.World.Player;
            IReadOnlyList<PhoneCall> calls = player.Phone?.Calls ?? (IReadOnlyList<PhoneCall>)Array.Empty<PhoneCall>();
            bool canCallBack = JobCallRules.CanCallBack(Session.World, player);
            JobCall? missed = canCallBack ? player.JobSearch!.Call : null;
            int week = Session.World.Date.TotalWeeks;
            var entries = new List<CallLogEntryView>();
            bool offered = false;
            foreach (PhoneCall call in calls.Reverse())
            {
                // Solo la llamada perdida más nueva de esa persona se puede devolver.
                bool back = !offered && missed != null && call.Status == PhoneCallStatus.Missed && call.CallerName == missed.CallerName && call.Week == missed.Week;
                offered |= back;
                string status = call.Status == PhoneCallStatus.Missed ? T("ui.llamadas.perdida")
                    : Text(call.Status == PhoneCallStatus.Returned ? "ui.llamadas.devuelta" : "ui.llamadas.contestada", CallClock(call.Seconds));
                string company = T(call.CompanyNameId);
                string about = call.PositionId == null ? company : company + " · " + T(call.PositionId);
                int ago = week - call.Week;
                string when = CallTime(call.Day, call.MinuteOfDay)
                    + (ago <= 0 ? string.Empty : " · " + (ago == 1 ? T("ui.vacante.hace_una_semana") : Text("ui.vacante.hace_semanas", ago)));
                entries.Add(new CallLogEntryView(call.CallerName, NameInitials(call.CallerName), about, when, status, call.Status, back));
            }

            string? deadline = missed == null ? null
                : T(missed.CallbackUntilWeek <= week ? "ui.llamadas.plazo_esta" : "ui.llamadas.plazo_proxima");
            return new CallLogView(T(JobCallRules.AppId), entries, entries.Count == 0 ? T("ui.llamadas.vacio") : null, deadline);
        }

        private IReadOnlyList<CallLineView> Transcript(Character player, JobCall call, string company, string title)
        {
            string caller = call.CallerName.Split(' ')[0].ToUpper(CultureInfo.InvariantCulture);
            string you = T("ui.llamada.tu");
            var lines = new List<CallLineView>
            {
                new CallLineView(caller, call.Returned ? Text("ui.llamada.saludo_devuelta", title) : Text("ui.llamada.saludo", player.FirstName, company, title), false),
            };
            JobCallInterview? interview = Session.CallInterview;
            if (interview == null)
            {
                return lines;
            }

            lines.Add(new CallLineView(you, T("ui.llamada.si_claro"), true));
            for (int i = 0; i < interview.Answers.Count; i++)
            {
                JobCallQuestion question = interview.Questions[i];
                lines.Add(new CallLineView(caller, T(question.AskKey), false));
                lines.Add(new CallLineView(you, T(question.OptionKeys[interview.Answers[i]]), true));
            }

            if (interview.Current != null)
            {
                lines.Add(new CallLineView(caller, T(interview.Current.AskKey), false));
            }

            return lines;
        }

        private CallQuestionView? CallQuestion(Character player)
        {
            JobCallInterview? interview = Session.CallInterview;
            JobCallQuestion? question = interview?.Current;
            if (question == null)
            {
                return null;
            }

            int number = interview!.Answers.Count + 1;
            string header = question.SubjectId == null
                ? Text("ui.llamada.pregunta_n", number, interview.Questions.Count)
                : Text("ui.llamada.pregunta_ramo", number, interview.Questions.Count, T(question.SubjectId));
            QuestionDefinitionOptions(question, out int shown, out int total);
            string? remembered = question.SubjectId != null && shown < total ? T("ui.llamada.recuerdas") : null;
            var answers = question.OptionKeys
                .Select((key, i) => new CallAnswerView(T(key), question.HintKeys[i] is string hint && HasText(hint) ? T(hint) : null))
                .ToList();
            return new CallQuestionView(header, T(question.AskKey), remembered, answers);
        }

        /// <summary>Cuántas alternativas se ven y cuántas tiene la pregunta del ramo (si se ven menos, la recordaba).</summary>
        private void QuestionDefinitionOptions(JobCallQuestion question, out int shown, out int total)
        {
            shown = question.OptionKeys.Count;
            total = shown;
            if (question.SubjectId == null)
            {
                return;
            }

            string id = question.AskKey;
            Content.QuestionDefinition? definition = Session.Content.QuestionSets
                .Where(s => s.SubjectId == question.SubjectId)
                .SelectMany(s => s.Units)
                .SelectMany(u => u.Questions)
                .FirstOrDefault(q => q.Id == id);
            total = definition?.Options ?? shown;
        }

        private CallOfferView CallOffer(JobSearch search, string eventId)
        {
            double index = Session.World.Player.Residence == null ? 1 : Session.World.EconomyOf(Session.World.Player.Residence.CountryId)?.PriceIndex ?? 1;
            decimal basis = search.PostingSalary ?? 0;
            decimal salary = Math.Round(basis * (1 + (decimal)search.Raise), MidpointRounding.AwayFromZero);
            string said = eventId == JobCallRules.BetterOfferEventId ? T("ui.llamada.mejor_dicho")
                : eventId == JobCallRules.SameOfferEventId ? T("ui.llamada.igual_dicho")
                : T("ui.llamada.oferta_dicho");
            string stamp = T(eventId == JobCallRules.OfferEventId ? "ui.llamada.te_ofrecen" : "ui.llamada.nueva_oferta");
            string contract = T("ui.llamada.contrato." + search.Kind.ToString().ToLowerInvariant());
            return new CallOfferView(said, stamp, MoneyLabel(PayrollCalculator.ToToday(salary, index)), contract, T("ui.llamada.el_lunes"));
        }

        /// <summary>"Martes 14:20".</summary>
        private string CallTime(int day, int minuteOfDay)
        {
            // Sin día ni hora exacta (regla de Isaias del 05-12-2026): la parte del día, con mayúscula.
            string part = DayPartLabel(string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", minuteOfDay / 60, minuteOfDay % 60)) ?? string.Empty;
            return Text("ui.llamada.hora", part.Length > 0 ? char.ToUpperInvariant(part[0]) + part.Substring(1) : part);
        }

        /// <summary>"3:40".</summary>
        private static string CallClock(int seconds) =>
            string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}", seconds / 60, seconds % 60);

        /// <summary>Las iniciales de un nombre y apellido ("Marcela Pino" → "MP").</summary>
        private static string NameInitials(string name) =>
            string.Concat(name.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Take(2).Select(w => char.ToUpperInvariant(w[0])));
    }
}
