#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// D15-3f (bocetos aprobados el 01-12-2026): la entrevista en persona en la oficina. La escena
    /// 3D es la sala de reuniones con quien sería tu jefa o jefe; en la hoja va la ficha de la cita,
    /// lo que te pregunta (escrito, sin apuro) con tus respuestas y sus pistas, la pretensión de renta
    /// con las cifras del aviso y, si te la ofrecen ahí mismo, la oferta. La carta oferta que llega por
    /// correo se ve como un documento, con el líquido calculado, arriba de las respuestas.
    /// </summary>
    public sealed partial class LifeScreen
    {
        /// <summary>Lo que te dijeron al salir de la entrevista (si no quedó una oferta en la sala), hasta que tocas "Listo".</summary>
        private string? _meetingEnding;

        /// <summary>Si el momento es de la entrevista en la oficina, la dibuja en vez de la carta del momento.</summary>
        private bool DrawMeetingCard(LifePresenter presenter, EventView pending)
        {
            MeetingView? meeting = presenter.Meeting();
            if (meeting == null)
            {
                return false;
            }

            _shownEvent = pending;
            RectTransform card = UiFactory.Column(_sheetBody, "Entrevista", 0, 18);
            switch (meeting.Stage)
            {
                case MeetingStage.Arriving:
                    DrawMeetingArrival(card, presenter, meeting, pending);
                    break;
                case MeetingStage.Talking:
                    DrawMeetingQuestion(card, presenter, meeting);
                    break;
                default:
                    DrawMeetingOffer(card, presenter, meeting, pending);
                    break;
            }

            return true;
        }

        /// <summary>El día de la cita: la ficha (cuándo, dónde, con quién) y entrar o no ir.</summary>
        private void DrawMeetingArrival(RectTransform card, LifePresenter presenter, MeetingView meeting, EventView pending)
        {
            UiFactory.Label(card, meeting.Position, TextSize.Note, Theme.FadedInk, FontStyles.Normal, Face.Mono);
            UiFactory.Label(card, pending.Text, TextSize.Subtitle, Theme.Ink, FontStyles.Normal, Face.Title);
            var lines = new List<(string Label, string Value)>
            {
                (presenter.Text("ui.ficha.cuando"), meeting.When),
                (presenter.Text("ui.ficha.lugar"), meeting.Company),
            };
            if (meeting.InterviewerName.Length > 0)
            {
                lines.Add((presenter.Text("ui.ficha.con"), meeting.InterviewerName + " · " + meeting.InterviewerRole));
            }

            Pieces.CaseFile(card, lines);
            Pieces.Option(card, presenter.Text("ui.entrevista.entrar"), null, ButtonKind.Primary, () =>
            {
                Sounds.Play(Sound.PageTurn);
                presenter.StartMeeting();
                Refresh();
            });
            Pieces.Option(card, presenter.Text(JobMeetingRules.MissOptionKey), null, ButtonKind.Secondary, () =>
            {
                LifeSnapshot before = presenter.Snapshot();
                presenter.MissMeeting();
                RememberStep(before, 0);
                MeetingChanged();
            });
        }

        /// <summary>La pregunta que va, con lo que se dijo antes y lo que puedes contestar (con su pista y, en la renta, su monto).</summary>
        private void DrawMeetingQuestion(RectTransform card, LifePresenter presenter, MeetingView meeting)
        {
            CallQuestionView question = meeting.Question!;
            UiFactory.Label(card, question.Header, TextSize.Note, Theme.FadedInk, FontStyles.Normal, Face.Mono);

            // Lo último que se dijo (tu respuesta anterior), para no perder el hilo.
            CallLineView? last = meeting.Lines.Count >= 2 ? meeting.Lines[meeting.Lines.Count - 2] : null;
            if (last != null && last.Mine)
            {
                UiFactory.Label(card, last.Speaker + " · " + last.Text, TextSize.Note, Theme.MutedInk, FontStyles.Italic);
            }

            string who = meeting.Lines.Count > 0 ? meeting.Lines[meeting.Lines.Count - 1].Speaker : string.Empty;
            UiFactory.Label(card, who, TextSize.Note, Theme.Ink, FontStyles.Bold, Face.Mono);
            UiFactory.Label(card, "«" + question.Ask + "»", TextSize.Subtitle, Theme.Ink, FontStyles.Normal, Face.Title);
            if (question.Remembered != null)
            {
                UiFactory.Label(card, question.Remembered, TextSize.Note, Theme.MutedInk, FontStyles.Bold, Face.Mono);
            }

            for (int i = 0; i < question.Answers.Count; i++)
            {
                int position = i;
                CallAnswerView answer = question.Answers[i];
                string text = answer.Amount == null ? answer.Text : answer.Text + " · " + answer.Amount;
                Pieces.Option(card, text, answer.Hint, ButtonKind.Secondary, () => AnswerMeeting(presenter, position));
            }

            UiFactory.Label(card, presenter.Text("ui.entrevista.sin_apuro"), TextSize.Note, Theme.FadedInk, FontStyles.Italic);
        }

        private void AnswerMeeting(LifePresenter presenter, int position)
        {
            Sounds.Play(Sound.WoodKnock);
            presenter.AnswerMeetingQuestion(position);
            MeetingView? meeting = presenter.Meeting();
            if (meeting?.Question != null)
            {
                Refresh();
                return;
            }

            LifeSnapshot before = presenter.Snapshot();
            bool selected = presenter.FinishMeeting();
            RememberStep(before, 0);
            if (presenter.Meeting() == null)
            {
                // Sin oferta en la sala: se despide y te dice qué viene (el correo de rechazo o la carta oferta).
                _meetingEnding = presenter.MeetingEnding(selected);
            }

            MeetingChanged();
        }

        /// <summary>La oferta en persona: lo que te dice, el sueldo, el contrato y cuándo partes, y tus respuestas.</summary>
        private void DrawMeetingOffer(RectTransform card, LifePresenter presenter, MeetingView meeting, EventView pending)
        {
            CallOfferView offer = meeting.Offer!;
            Pieces.Band(card, offer.Stamp, BandKind.Good);
            string who = meeting.InterviewerName.Split(' ')[0].ToUpperInvariant();
            UiFactory.Label(card, who, TextSize.Note, Theme.Ink, FontStyles.Bold, Face.Mono);
            UiFactory.Label(card, "«" + offer.Said + "»", TextSize.Subtitle, Theme.Ink, FontStyles.Normal, Face.Title);
            Pieces.CaseFile(card, new List<(string Label, string Value)>
            {
                (presenter.Text("ui.carta.sueldo"), offer.Salary),
                (presenter.Text("ui.carta.contrato"), offer.Contract),
                (presenter.Text("ui.carta.empiezas"), offer.Start),
            });
            DrawMeetingOptions(card, presenter, pending);
        }

        /// <summary>Las opciones del momento como botones rectos (aceptar va primero y en amarillo).</summary>
        private void DrawMeetingOptions(RectTransform card, LifePresenter presenter, EventView pending)
        {
            for (int i = 0; i < pending.Options.Count; i++)
            {
                int option = i;
                ButtonKind kind = i == 0 ? ButtonKind.Primary : ButtonKind.Secondary;
                Pieces.Option(card, pending.Options[i], pending.NoticedBy[i].Length > 0 ? pending.NoticedBy[i] : null, kind, () =>
                {
                    LifeSnapshot before = presenter.Snapshot();
                    presenter.Choose(option);
                    RememberStep(before, 0);
                    MeetingChanged();
                });
            }
        }

        /// <summary>Lo que te dijeron al salir, con "Listo" para volver a la semana.</summary>
        private void DrawMeetingEnding(LifePresenter presenter)
        {
            RectTransform card = UiFactory.Column(_sheetBody, "Salida de la entrevista", 0, 18);
            UiFactory.Label(card, presenter.Text("ui.entrevista.entrevista"), TextSize.Note, Theme.FadedInk, FontStyles.Normal, Face.Mono);
            UiFactory.Label(card, "«" + _meetingEnding + "»", TextSize.Subtitle, Theme.Ink, FontStyles.Normal, Face.Title);
            Pieces.Button(card, presenter.Text("ui.llamada.cerrar"), ButtonKind.Primary, () =>
            {
                _meetingEnding = null;
                Refresh();
            });
        }

        /// <summary>La carta oferta que llegó por correo, como documento: sueldo, líquido, contrato, cuándo empiezas y quién firma.</summary>
        private static void DrawOfferLetter(RectTransform card, LifePresenter presenter, OfferLetterView letter)
        {
            UiFactory.Label(card, letter.Title.ToUpperInvariant(), TextSize.Note, Theme.FadedInk, FontStyles.Normal, Face.Mono);
            UiFactory.Label(card, letter.Company + " · " + letter.Position, TextSize.Body, Theme.Ink, FontStyles.Bold);
            Pieces.CaseFile(card, new List<(string Label, string Value)>
            {
                (presenter.Text("ui.carta.sueldo"), letter.Gross),
                (presenter.Text("ui.carta.liquido"), letter.Net),
                (presenter.Text("ui.carta.contrato"), letter.Contract),
                (presenter.Text("ui.carta.empiezas"), letter.Start),
            });
            UiFactory.Label(card, letter.Signer, TextSize.Note, Theme.MutedInk, FontStyles.Italic);
            if (letter.Note != null)
            {
                UiFactory.Label(card, letter.Note, TextSize.Note, Theme.Ink, FontStyles.Bold, Face.Mono);
            }

            if (letter.CanReply)
            {
                UiFactory.Label(card, presenter.Text("ui.carta.por_correo"), TextSize.Note, Theme.MutedInk, FontStyles.Normal);
            }
        }

        /// <summary>La entrevista o su oferta cambió la vida: se pone al día y se guarda.</summary>
        private void MeetingChanged()
        {
            _checkMonth = true;
            _monthWeeks = 0;
            Refresh();
            Save();
        }
    }
}
