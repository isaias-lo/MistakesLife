using System;
using System.Collections.Generic;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Las llamadas del celular (D15-3e, bocetos aprobados el 01-12-2026): cuando una empresa te
    /// llama, el celular se abre solo en la pantalla de llamada. No hay voz ni timbre: todo lo que
    /// dice la persona va escrito, en letra impresa grande. Nada parpadea y no hay apuro: la llamada
    /// espera a que contestes o cortes. Y la app Llamadas, con el historial y "Devolver la llamada".
    /// Verde azulado oscuro (o claro, según el modo del juego); tus globos en el Damasco de Vacante.
    /// </summary>
    public sealed partial class PhoneScreen
    {
        /// <summary>La marca de las letras de la llamada (Figtree, como Vacante).</summary>
        private const string CallFont = "llamadas";

        private const float CallerPhoto = 220f;
        private const float SmallPhoto = 96f;

        /// <summary>Se llama cuando la llamada cambia la vida (contestaste, cortaste, aceptaste): la vida se pone al día y se guarda.</summary>
        public Action? CallChanged { get; set; }

        /// <summary>Abre el celular en la llamada que está sonando (o en la que vas).</summary>
        public void ShowCall(LifePresenter presenter)
        {
            _presenter = presenter;
            Ensure();
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            DrawCall();
        }

        /// <summary>Abre el celular en la app Llamadas (para las capturas).</summary>
        public void ShowCallLog(LifePresenter presenter)
        {
            _presenter = presenter;
            Ensure();
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            DrawCallLog();
        }

        /// <summary>La llamada según en qué va: suena, conversan o te ofrecen la pega.</summary>
        private void DrawCall()
        {
            LifePresenter presenter = _presenter!;
            PhoneCallView? call = presenter.Call();
            if (call == null)
            {
                DrawHome();
                return;
            }

            switch (call.Stage)
            {
                case PhoneCallStage.Ringing:
                    DrawRinging(call);
                    break;
                case PhoneCallStage.Talking:
                    DrawTalking(call);
                    break;
                default:
                    DrawCallOffer(call);
                    break;
            }
        }

        /// <summary>Los colores de la llamada: sin barra de la app ni dock, todo el celular es la llamada.</summary>
        private void CallTheme(string clock)
        {
            Prepare(home: false, title: string.Empty, back: null);
            _appBar.gameObject.SetActive(false);
            _screenImage.color = Theme.CallBack;
            _scrollImage.color = Theme.CallBack;
            _clock.text = clock;
            _clock.color = Theme.CallInk;
            foreach ((Image Mark, Color Normal) entry in _statusMarks)
            {
                entry.Mark.color = Theme.CallInk;
            }
        }

        /// <summary>
        /// A · Te llaman: la foto con iniciales, el nombre, de dónde llama y por qué aviso. Abajo
        /// "Cortar" y "Contestar" en palabras (el color solo acompaña).
        /// </summary>
        private void DrawRinging(PhoneCallView call)
        {
            LifePresenter presenter = _presenter!;
            CallTheme(call.When);
            BodyLayout(40, 24);
            _body.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;

            Space(_body, 60f);
            // En una fila centrada, para que la foto quede redonda y no se estire a lo ancho.
            CallerCircle(HRow(_body, "Fila de la foto", 0, TextAnchor.MiddleCenter), call.CallerInitials, CallerPhoto);
            CallText(_body, call.CallerName, TextSize.ScreenTitle, Theme.CallInk, true).alignment = TextAlignmentOptions.Center;
            CallText(_body, call.Role, TextSize.Body, Theme.CallMuted, false).alignment = TextAlignmentOptions.Center;
            TextMeshProUGUI about = UiFactory.Label(_body, call.About, TextSize.Note, Theme.CallMuted, FontStyles.Normal, Face.Mono);
            about.alignment = TextAlignmentOptions.Center;
            Space(_body, 30f);
            TextMeshProUGUI applied = UiFactory.Label(_body, call.Applied, TextSize.Note, Theme.CallMuted, FontStyles.Normal, Face.Mono);
            applied.alignment = TextAlignmentOptions.Center;
            TextMeshProUGUI written = UiFactory.Label(_body, presenter.Text("ui.llamada.sin_voz"), TextSize.Note, Theme.CallMuted, FontStyles.Normal, Face.Mono);
            written.alignment = TextAlignmentOptions.Center;
            Space(_body, 60f);

            RectTransform buttons = HRow(_body, "Cortar y contestar", 28, TextAnchor.MiddleCenter);
            HorizontalLayoutGroup row = buttons.GetComponent<HorizontalLayoutGroup>();
            row.childForceExpandWidth = true;
            CallButton(buttons, "×  " + presenter.Text("ui.llamada.cortar"), Theme.CallHangUp, Theme.CallHangUpInk, () =>
            {
                Sounds.Play(Sound.PencilTap);
                presenter.HangUpCall();
                CallChanged?.Invoke();
                Close();
            });
            CallButton(buttons, "✓  " + presenter.Text("ui.llamada.contestar"), Theme.CallAnswer, Theme.CallAnswerInk, () =>
            {
                Sounds.Play(Sound.PageTurn);
                presenter.AnswerCall();
                DrawCall();
            });
        }

        /// <summary>
        /// B y C · La conversación escrita: arriba quién llama y cuánto lleva; los globos con el
        /// nombre de quien habla (no solo el color); abajo la pregunta que va y lo que puedes
        /// contestar, del tamaño de un botón, con su pista corta.
        /// </summary>
        private void DrawTalking(PhoneCallView call)
        {
            LifePresenter presenter = _presenter!;
            CallTheme(call.When);
            BodyLayout(0, 0);
            CallHeader(call);

            RectTransform talk = UiFactory.Column(_body, "Conversacion", 28, 16);
            foreach (CallLineView line in call.Transcript)
            {
                CallBubble(talk, line);
            }

            CallQuestionView? question = call.Question;
            if (question == null)
            {
                return;
            }

            RectTransform options = UiFactory.Column(_body, "Lo que puedes contestar", 28, 16, Theme.CallTop);
            CallText(options, question.Header, TextSize.Note, Theme.CallQuestion, true);
            if (question.Remembered != null)
            {
                CallText(options, question.Remembered, TextSize.Note, Theme.CallMuted, false);
            }

            for (int i = 0; i < question.Answers.Count; i++)
            {
                int position = i;
                AnswerCard(options, question.Answers[i], () => Answer(position));
            }

            TextMeshProUGUI calm = UiFactory.Label(options, presenter.Text("ui.llamada.sin_apuro"), TextSize.Note, Theme.CallMuted, FontStyles.Normal, Face.Mono);
            calm.alignment = TextAlignmentOptions.Center;
            // Lo nuevo de la conversación queda a la vista: se baja hasta la pregunta. Antes se arma
            // la pantalla entera (también el alto de la parte que se desliza, que cambia al esconder
            // la barra de la app) y después la conversación: si no, el scroll queda corrido y la
            // pregunta se ve cortada arriba.
            LayoutRebuilder.ForceRebuildLayoutImmediate(_screen);
            Canvas.ForceUpdateCanvases();
            ScrollToBottom();
        }

        /// <summary>Responde y sigue: la siguiente pregunta o, después de la tercera, cómo terminó.</summary>
        private void Answer(int position)
        {
            LifePresenter presenter = _presenter!;
            Sounds.Play(Sound.PencilTap);
            presenter.AnswerCallQuestion(position);
            PhoneCallView? call = presenter.Call();
            if (call?.Question != null)
            {
                DrawCall();
                return;
            }

            string clock = call?.Clock ?? string.Empty;
            JobCallOutcome outcome = presenter.FinishCall();
            CallChanged?.Invoke();
            if (outcome == JobCallOutcome.Offer)
            {
                DrawCall();
                return;
            }

            DrawCallEnded(call, outcome, clock);
        }

        /// <summary>
        /// D · La oferta en la misma llamada: lo que dice quien llama, el timbre "TE OFRECEN LA
        /// PEGA", el sueldo, el contrato y cuándo empiezas; abajo aceptar, pedir más o no.
        /// </summary>
        private void DrawCallOffer(PhoneCallView call)
        {
            LifePresenter presenter = _presenter!;
            CallOfferView offer = call.Offer!;
            CallTheme(call.When);
            BodyLayout(28, 20);
            CallText(_body, call.Clock, TextSize.Subtitle, Theme.CallInk, true);
            CallText(_body, call.CallerName + " · " + call.Role, TextSize.Note, Theme.CallMuted, false);

            RectTransform box = UiFactory.Column(_body, "La oferta", 30, 14, Theme.CallTop);
            CallText(box, "«" + offer.Said + "»", TextSize.Body, Theme.CallInk, false);
            // El timbre va en su propio espacio, para no tapar el sueldo.
            RectTransform stampPlace = UiFactory.Child(box, "Lugar del timbre");
            LayoutElement stampSize = stampPlace.gameObject.AddComponent<LayoutElement>();
            stampSize.minHeight = stampSize.preferredHeight = 160f;
            Pieces.Stamp(stampPlace, offer.Stamp, new Vector2(0f, 0.5f), new Vector2(10f, -12f), Theme.CallAnswer, Theme.CallTop, Face.Title);
            OfferRow(box, presenter.Text("ui.llamada.sueldo"), offer.Salary);
            OfferRow(box, presenter.Text("ui.llamada.contrato"), offer.Contract);
            OfferRow(box, presenter.Text("ui.llamada.empiezas"), offer.Start);

            EventView? pending = presenter.Snapshot().PendingEvent;
            if (pending == null)
            {
                return;
            }

            for (int i = 0; i < pending.Options.Count; i++)
            {
                int position = i;
                bool first = i == 0;
                // Las otras respuestas llevan borde, para que se vean como botón y no como texto suelto.
                RectTransform holder = first ? _body : UiFactory.Column(_body, "Borde de la opción", 4, 0, Theme.CallOptionBorder);
                Button button = UiFactory.MakeButton(holder, pending.Options[i], first ? Theme.CallMine : Theme.CallOption, first ? Theme.CallMineInk : Theme.CallInk, () =>
                {
                    Sounds.Play(Sound.PencilTap);
                    string clock = presenter.Call()?.Clock ?? call.Clock;
                    JobCallOutcome outcome = presenter.ChooseInCall(position);
                    CallChanged?.Invoke();
                    if (outcome == JobCallOutcome.Offer)
                    {
                        DrawCall();
                    }
                    else
                    {
                        DrawCallEnded(call, outcome, clock);
                    }
                }, TextSize.Body, 0, 24);
                BrandButton(button);
            }
        }

        /// <summary>Cómo terminó: lo que dice quien llama al despedirse y el botón para volver.</summary>
        private void DrawCallEnded(PhoneCallView? call, JobCallOutcome outcome, string clock)
        {
            LifePresenter presenter = _presenter!;
            CallTheme(call?.When ?? string.Empty);
            BodyLayout(28, 20);
            CallText(_body, presenter.Text("ui.llamada.terminada", ClockOnly(clock)), TextSize.Subtitle, Theme.CallInk, true);
            if (call != null)
            {
                CallText(_body, call.CallerName + " · " + call.Role, TextSize.Note, Theme.CallMuted, false);
            }

            RectTransform box = UiFactory.Column(_body, "Despedida", 30, 14, Theme.CallTop);
            CallText(box, "«" + presenter.CallEnding(outcome) + "»", TextSize.Body, Theme.CallInk, false);
            Space(_body, 20f);
            Button back = UiFactory.MakeButton(_body, presenter.Text("ui.llamada.cerrar"), Theme.CallOption, Theme.CallInk, () =>
            {
                Close();
                CallChanged?.Invoke();
            }, TextSize.Body, 0, 24);
            BrandButton(back);
        }

        /// <summary>
        /// E · La app Llamadas: el historial, la más nueva primero. Las perdidas dicen PERDIDA (con
        /// su flecha y su círculo rojo, pero siempre con la palabra) y la que todavía puedes devolver
        /// trae el botón "Devolver la llamada" y hasta cuándo.
        /// </summary>
        private void DrawCallLog()
        {
            LifePresenter presenter = _presenter!;
            CallLogView log = presenter.CallLog();
            Prepare(home: false, title: log.Title, back: DrawHome, logoId: "llamadas");
            _screenImage.color = Theme.CallTop;
            _scrollImage.color = Theme.CallBack;
            _appBarImage.color = Theme.CallTop;
            _appTitle.color = Theme.CallInk;
            _clock.color = Theme.CallInk;
            foreach ((Image Mark, Color Normal) entry in _statusMarks)
            {
                entry.Mark.color = Theme.CallInk;
            }

            _back.GetComponentInChildren<TextMeshProUGUI>().color = Theme.CallInk;
            ApplyBrandFont(_appTitle, CallBrand, true);

            if (log.Empty != null)
            {
                Space(_body, 60f);
                CallText(_body, log.Empty, TextSize.Body, Theme.CallMuted, false).alignment = TextAlignmentOptions.Center;
                return;
            }

            foreach (CallLogEntryView entry in log.Calls)
            {
                CallLogRow(entry, log.Deadline);
            }
        }

        private void CallLogRow(CallLogEntryView entry, string? deadline)
        {
            LifePresenter presenter = _presenter!;
            bool missed = entry.Kind == PhoneCallStatus.Missed;
            RectTransform card = UiFactory.Column(_body, "Llamada", 24, 14, Theme.CallTop);
            RectTransform row = HRow(card, "Quien", 22, TextAnchor.MiddleLeft);

            // La flecha dice si te llamaron (↙) o llamaste tú (↗); el círculo rojo acompaña a la palabra PERDIDA.
            RectTransform arrow = UiFactory.Child(row, "Flecha");
            LayoutElement arrowSize = arrow.gameObject.AddComponent<LayoutElement>();
            arrowSize.minWidth = arrowSize.preferredWidth = SmallPhoto;
            arrowSize.minHeight = arrowSize.preferredHeight = SmallPhoto;
            Circle(arrow.gameObject, missed ? Theme.CallMissedBack : Theme.CallAvatar, SmallPhoto);
            TextMeshProUGUI sign = UiFactory.Label(arrow, entry.Kind == PhoneCallStatus.Returned ? "↗" : "↙", TextSize.Subtitle,
                missed ? Theme.CallMissed : Theme.CallAvatarInk, FontStyles.Bold, Face.Mono);
            sign.alignment = TextAlignmentOptions.Center;
            UiFactory.Stretch(sign.rectTransform);
            sign.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            RectTransform text = UiFactory.Column(row, "Texto", 0, 4);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            CallText(text, entry.Name, TextSize.Body, Theme.CallInk, true);
            CallText(text, entry.Company, TextSize.Note, Theme.CallMuted, false);
            UiFactory.Label(text, entry.When, TextSize.Note, Theme.CallMuted, FontStyles.Normal, Face.Mono);
            UiFactory.Label(text, entry.Status, TextSize.Note, missed ? Theme.CallMissed : Theme.CallAnswer, FontStyles.Bold, Face.Mono);

            if (!entry.CanCallBack)
            {
                return;
            }

            if (deadline != null)
            {
                UiFactory.Label(card, deadline, TextSize.Note, Theme.CallMuted, FontStyles.Normal, Face.Mono);
            }

            Button callBack = UiFactory.MakeButton(card, presenter.Text("ui.llamadas.devolver"), Theme.CallAnswer, Theme.CallAnswerInk, () =>
            {
                Sounds.Play(Sound.PageTurn);
                if (presenter.CallBack())
                {
                    CallChanged?.Invoke();
                    ShowCall(presenter);
                }
                else
                {
                    DrawCallLog();
                }
            }, TextSize.Body, 0, 24);
            BrandButton(callBack);
        }

        /// <summary>Arriba de la conversación: la foto chica, el nombre y "En llamada · 3:40".</summary>
        private void CallHeader(PhoneCallView call)
        {
            RectTransform top = HRow(_body, "Quien llama", 22, TextAnchor.MiddleLeft);
            HorizontalLayoutGroup layout = top.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(28, 28, 20, 20);
            top.gameObject.AddComponent<Image>().color = Theme.CallTop;
            CallerCircle(top, call.CallerInitials, SmallPhoto);
            RectTransform text = UiFactory.Column(top, "Nombre", 0, 4);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            CallText(text, call.CallerName, TextSize.Body, Theme.CallInk, true);
            UiFactory.Label(text, call.Clock, TextSize.Note, Theme.CallMuted, FontStyles.Normal, Face.Mono);
        }

        /// <summary>Un globo: el nombre de quien habla arriba (en mayúsculas) y lo que dice.</summary>
        private static void CallBubble(RectTransform parent, CallLineView line)
        {
            RectTransform holder = HRow(parent, "Globo", 0, line.Mine ? TextAnchor.UpperRight : TextAnchor.UpperLeft);
            RectTransform bubble = UiFactory.Column(holder, line.Mine ? "Tu globo" : "Su globo", 26, 6, line.Mine ? Theme.CallMine : Theme.CallBubble);
            LayoutElement size = bubble.gameObject.AddComponent<LayoutElement>();
            size.preferredWidth = 760;
            UiFactory.Label(bubble, line.Speaker, TextSize.Note, line.Mine ? Theme.CallMineLabel : Theme.CallBubbleLabel, FontStyles.Bold, Face.Mono);
            CallText(bubble, line.Text, TextSize.Body, line.Mine ? Theme.CallMineInk : Theme.CallInk, false);
        }

        /// <summary>Una respuesta posible: el texto y, si tiene, la pista corta de qué transmite. Todo es el botón.</summary>
        private static void AnswerCard(RectTransform parent, CallAnswerView answer, Action choose)
        {
            RectTransform border = UiFactory.Column(parent, "Borde de la respuesta", 4, 0, Theme.CallOptionBorder);
            RectTransform card = UiFactory.Column(border, "Respuesta", 24, 6, Theme.CallOption);
            card.gameObject.AddComponent<LayoutElement>().minHeight = 120;
            Button button = border.gameObject.AddComponent<Button>();
            button.targetGraphic = border.GetComponent<Image>();
            button.onClick.AddListener(() => choose());
            CallText(card, answer.Text, TextSize.Body, Theme.CallInk, true);
            if (answer.Hint != null)
            {
                CallText(card, answer.Hint, TextSize.Note, Theme.CallMuted, false);
            }
        }

        private static void OfferRow(RectTransform parent, string label, string value)
        {
            RectTransform row = HRow(parent, label, 16, TextAnchor.MiddleLeft);
            TextMeshProUGUI name = UiFactory.Label(row, label, TextSize.Note, Theme.CallMuted, FontStyles.Normal, Face.Mono);
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TextMeshProUGUI amount = UiFactory.Label(row, value, TextSize.Body, Theme.CallInk, FontStyles.Bold, Face.Mono);
            amount.alignment = TextAlignmentOptions.Right;
        }

        /// <summary>El círculo con las iniciales de quien llama.</summary>
        private static void CallerCircle(RectTransform parent, string initials, float size)
        {
            RectTransform photo = UiFactory.Child(parent, "Foto");
            LayoutElement layout = photo.gameObject.AddComponent<LayoutElement>();
            layout.minWidth = layout.preferredWidth = size;
            layout.minHeight = layout.preferredHeight = size;
            Circle(photo.gameObject, Theme.CallAvatar, size);
            TextMeshProUGUI letters = UiFactory.Label(photo, initials, size >= CallerPhoto ? TextSize.Amount : TextSize.Subtitle, Theme.CallAvatarInk, FontStyles.Bold, Face.Title);
            letters.alignment = TextAlignmentOptions.Center;
            UiFactory.Stretch(letters.rectTransform);
            letters.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        }

        /// <summary>Uno de los dos botones grandes de la llamada (Cortar o Contestar).</summary>
        private static void CallButton(RectTransform parent, string text, Color fill, Color ink, Action press)
        {
            Button button = UiFactory.MakeButton(parent, text, fill, ink, () => press(), TextSize.Subtitle, 150, 24);
            button.GetComponent<LayoutElement>().flexibleWidth = 1;
            BrandButton(button);
        }

        /// <summary>Un texto con la letra de la llamada (Figtree): <paramref name="title"/> en la gruesa.</summary>
        private static TextMeshProUGUI CallText(Transform parent, string text, int size, Color color, bool title) =>
            BrandText(parent, text, size, color, CallBrand, Face.Body, title);

        private static void BrandButton(Button button) =>
            ApplyBrandFont(button.GetComponentInChildren<TextMeshProUGUI>(), CallBrand, true);

        /// <summary>"Llamada terminada · 6:15" → "6:15" (para volver a ponerlo con su texto).</summary>
        private static string ClockOnly(string clock)
        {
            int dot = clock.LastIndexOf('·');
            return dot < 0 ? clock : clock.Substring(dot + 1).Trim();
        }

        /// <summary>La "marca" de la llamada para las letras (solo su id; los colores van en Theme.Call*).</summary>
        private static readonly AppBrand CallBrand = new AppBrand { Id = CallFont };
    }
}
