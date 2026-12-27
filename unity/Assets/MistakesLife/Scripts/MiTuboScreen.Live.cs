#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// MiTubo parte 4, el directo (boceto v3, sección 4, aprobado por Isaias el 11-12-2026), en tres
    /// momentos. Antes: tu set en 3D como vista previa, de qué es, la meta que se ve en pantalla,
    /// quién de tu gente saca a los pesados y dos interruptores. En vivo: el chat avanza solo (o una
    /// línea por toque, si el movimiento está apagado) y se puede pausar cuando quieras; la meta se
    /// llena, hay encuesta, gracias y pedir que se suscriban; lo que hay que resolver (alguien
    /// pesado, un curioso que quiere ver tu calle) detiene el chat y sale como carta al centro. Al
    /// terminar: el resumen con el recibo de aportes, quiénes estuvieron y guardarlo como video.
    /// Aquí no se decide nada: se dibuja <see cref="LifePresenter.MiTuboLive"/> y se pasan los toques.
    /// </summary>
    public static partial class MiTuboScreen
    {
        /// <summary>Cuánto chat cabe a la vez sin tapar los botones, contado en líneas con caja (las viejas salen por arriba).</summary>
        private const float ChatRoom = 4f;

        /// <summary>El alto fijo del chat: así los botones no se mueven mientras llegan líneas.</summary>
        private const float ChatHeight = 540f;

        /// <summary>Desde cuántas letras una línea del chat ocupa dos renglones.</summary>
        private const int LongLine = 38;

        /// <summary>Cada cuántos segundos llega una línea cuando el chat avanza solo.</summary>
        private const float ChatSeconds = 2.8f;

        /// <summary>Lo que el jugador va preparando.</summary>
        private static MiTuboLiveDraft _liveDraft = new MiTuboLiveDraft();

        /// <summary>Si el chat avanza solo (Iniciar) o está en pausa.</summary>
        private static bool _livePlaying;

        /// <summary>Por qué no se pudo empezar (se muestra una vez).</summary>
        private static string _liveRefusal = string.Empty;

        /// <summary>El reloj de la próxima línea del chat.</summary>
        private static GameObject? _liveClock;

        /// <summary>Para las capturas: deja preparado un directo.</summary>
        public static void LiveForCapture(MiTuboLiveDraft draft)
        {
            _liveDraft = draft;
            _livePlaying = false;
            _liveRefusal = string.Empty;
            _cardChoice = string.Empty;
        }

        /// <summary>Se deja de contar para la próxima línea (al volver a dibujar o salir de la página).</summary>
        private static void StopLive()
        {
            if (_liveClock != null)
            {
                Object.Destroy(_liveClock);
                _liveClock = null;
            }
        }

        /// <summary>El nombre de la página según en qué va el directo.</summary>
        private static string LiveTitle(LifePresenter presenter)
        {
            MiTuboLiveView? live = presenter.MiTuboLive();
            return presenter.Text(live == null ? "ui.mitubo.vivo.preparar" : live.Finished ? "ui.mitubo.vivo.resumen" : "ui.mitubo.vivo");
        }

        /// <summary>En tu canal, junto a Grabar: hacer un directo, o volver al que quedó abierto.</summary>
        private static void LiveEntry(Frame frame)
        {
            LifePresenter presenter = frame.Presenter;
            MiTuboLiveView? live = presenter.MiTuboLive();
            string text = presenter.Text(live == null ? "ui.mitubo.vivo.hacer" : live.Finished ? "ui.mitubo.vivo.volver" : "ui.mitubo.vivo.seguir_en");
            Color line = live == null ? Theme.MiTuboAccent : Theme.MiTuboMineInk;
            Stretch(Outlined(frame.Body, text + "  ›", null, line, Theme.MiTuboCard, live == null ? Theme.MiTuboInk : Theme.MiTuboMineInk, Border, 40f, 30, true, () =>
            {
                if (live == null)
                {
                    _liveDraft = new MiTuboLiveDraft();
                }

                _livePlaying = false;
                _liveRefusal = string.Empty;
                frame.Open(Page.Live, string.Empty);
            }, "mitubo.cortos").transform);
        }

        private static void DrawLive(Frame frame)
        {
            MiTuboLiveView? live = frame.Presenter.MiTuboLive();
            if (live == null)
            {
                PrepareLive(frame);
            }
            else if (live.Finished)
            {
                LiveSummary(frame, live);
            }
            else
            {
                OnAir(frame, live);
            }
        }

        // ─── Antes ───

        private static void PrepareLive(Frame frame)
        {
            LifePresenter presenter = frame.Presenter;
            MiTuboLiveSetupView? setup = presenter.MiTuboLiveSetup(_liveDraft.CategoryId);
            if (setup == null || setup.Player == null || setup.CategoryId.Length == 0)
            {
                Muted(frame.Body, presenter.Text("ui.mitubo.vivo.no.otro"));
                return;
            }

            _liveDraft.CategoryId = setup.CategoryId;
            RectTransform thumb = OwnThumb(frame, frame.Body, setup.CategoryId, setup.Player, setup.Adult?.Figure, 0, false, string.Empty, WideHeight * 0.72f, null);
            Corner(thumb, presenter.Text("ui.mitubo.vivo.vista_previa"), new Vector2(0f, 1f), new Vector2(14f, -14f));
            if (setup.Best.Length > 0)
            {
                Corner(thumb, setup.Best, new Vector2(0f, 0f), new Vector2(14f, 14f));
            }

            UiFactory.Label(frame.Body, setup.Title, TextSize.Emphasis, Theme.MiTuboInk, FontStyles.Bold);
            if (setup.AgeNote.Length > 0)
            {
                Muted(frame.Body, setup.AgeNote);
            }

            // Empezar va arriba, a un toque: lo de abajo ya viene elegido y es para quien quiera cambiarlo.
            string blocked = _liveRefusal.Length > 0 ? _liveRefusal : setup.Blocked;
            _liveRefusal = string.Empty;
            if (blocked.Length > 0)
            {
                // No se puede: el botón queda apagado con lo que falta, nunca desaparece.
                RectTransform bad = Card(frame.Body, "Falta", Theme.MiTuboSoft, Theme.MiTuboBack, 24);
                RectTransform row = Row(bad, "Fila", 16);
                row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
                row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
                Icons.Place(row, "mitubo.candado", 44f, Theme.MiTuboMuted);
                UiFactory.Label(row, blocked, TextSize.Body, Theme.MiTuboInk, FontStyles.Bold);
            }
            else
            {
                Big(frame.Body, "mitubo.cortos", presenter.Text("ui.mitubo.vivo.empezar"), () =>
                {
                    _liveRefusal = presenter.StartMiTuboLive(_liveDraft);
                    _livePlaying = _liveRefusal.Length == 0;
                    Sounds.Play(_livePlaying ? Sound.GoodNews : Sound.RedMark);
                    frame.Changed();
                    frame.Open(Page.Live, string.Empty);
                });
            }

            Muted(frame.Body, setup.Cost);

            Kicker(frame.Body, presenter.Text("ui.mitubo.vivo.de_que"));
            RectTransform topics = Pieces.SideRow(frame.Body, TapHeight, 12);
            topics.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            foreach (MiTuboCategoryOptionView category in setup.Categories.OrderByDescending(c => c.Id == setup.CategoryId))
            {
                string id = category.Id;
                Pill(topics, null, category.Name, id == setup.CategoryId, () => Prepared(frame, () => _liveDraft.CategoryId = id));
            }

            Kicker(frame.Body, presenter.Text("ui.mitubo.vivo.meta"));
            foreach (MiTuboChoiceView goal in setup.Goals)
            {
                string id = goal.Id;
                bool on = _liveDraft.Goal == id;
                RectTransform box = Box(frame.Body, goal.Open ? Theme.MiTuboCard : Theme.MiTuboBack, on ? Theme.MiTuboAccent : Theme.MiTuboSoft);
                RectTransform head = Row(box, "Cabeza", 14);
                head.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
                head.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
                Icons.Place(head, !goal.Open ? "mitubo.candado" : on ? "mitubo.listo" : "mitubo.suscripciones", 44f, on ? Theme.MiTuboAccent : Theme.MiTuboMuted);
                UiFactory.Label(head, goal.Name, TextSize.Body, goal.Open ? Theme.MiTuboInk : Theme.MiTuboMuted, FontStyles.Bold);
                Muted(box, goal.Note);
                if (goal.Open)
                {
                    TapWhole(box, () => Prepared(frame, () => _liveDraft.Goal = id));
                }
            }

            Kicker(frame.Body, presenter.Text("ui.mitubo.vivo.modera"));
            if (setup.Moderators.Count > 0)
            {
                RectTransform people = Pieces.SideRow(frame.Body, TapHeight, 12);
                people.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
                Pill(people, null, presenter.Text("ui.mitubo.vivo.modera.nadie"), !_liveDraft.ModeratorId.HasValue, () => Prepared(frame, () => _liveDraft.ModeratorId = null));
                foreach (MiTuboCompanionView person in setup.Moderators)
                {
                    int id = person.Id;
                    bool on = _liveDraft.ModeratorId == id;
                    Outlined(people, person.Name + " · " + person.Relation, person.Figure == null ? null : frame.Photo(person.Figure), on ? Theme.MiTuboInk : Theme.MiTuboSoft,
                        on ? Theme.MiTuboInk : Theme.MiTuboCard, on ? Theme.MiTuboBack : Theme.MiTuboInk, Border, 40f, 26, on, () => Prepared(frame, () => _liveDraft.ModeratorId = id));
                }
            }

            Muted(frame.Body, presenter.Text(setup.Moderators.Count > 0 ? "ui.mitubo.vivo.modera.nota" : "ui.mitubo.vivo.modera.sin_gente"));
            Toggle(frame, setup.NotifyLabel, presenter.Text("ui.mitubo.vivo.avisar.nota"), _liveDraft.Notify, true, on => _liveDraft.Notify = on, Page.Live);
            Toggle(frame, presenter.Text("ui.mitubo.vivo.lento"), presenter.Text("ui.mitubo.vivo.lento.nota"), _liveDraft.SlowChat, true, on => _liveDraft.SlowChat = on, Page.Live);

            Space(frame.Body, 30f);
        }

        /// <summary>Cambia algo de lo preparado y vuelve a dibujar.</summary>
        private static void Prepared(Frame frame, System.Action change)
        {
            change();
            Sounds.Play(Sound.PencilTap);
            frame.Open(Page.Live, string.Empty);
        }

        // ─── En vivo ───

        private static void OnAir(Frame frame, MiTuboLiveView live)
        {
            LifePresenter presenter = frame.Presenter;
            RectTransform thumb = OwnThumb(frame, frame.Body, live.CategoryId, live.Player!, live.Adult, 0, false, string.Empty, WideHeight * 0.66f, null);
            Corner(thumb, presenter.Text("ui.mitubo.vivo.en_vivo") + " · " + live.Time, new Vector2(0f, 1f), new Vector2(14f, -14f), Theme.MiTuboAccent, Theme.MiTuboAccentInk);
            Corner(thumb, presenter.Text("ui.mitubo.vivo.viendo", live.Viewers), new Vector2(1f, 1f), new Vector2(-14f, -14f));

            RectTransform goal = Card(frame.Body, "Meta", Theme.MiTuboSoft, Theme.MiTuboCard, 22);
            Goal(goal, live.Goal + " · " + live.GoalProgress, live.GoalShare);

            RectTransform chat = UiFactory.Column(frame.Body, "Chat", 0, 12);
            chat.gameObject.AddComponent<LayoutElement>().minHeight = ChatHeight;
            if (live.Lines.Count == 0)
            {
                Muted(chat, presenter.Text("ui.mitubo.vivo.chat_vacio"));
            }

            List<MiTuboLiveLineView> shown = LastLines(presenter, live);
            foreach (MiTuboLiveLineView line in shown)
            {
                RectTransform drawn = ChatLine(frame, chat, line, live);
                if (line == shown[shown.Count - 1])
                {
                    Moves.FadeIn(drawn.gameObject, 0.3f);
                }
            }

            // El alto que sobra se lo lleva un espacio vacío: si no, los avisos y la encuesta se estiran.
            UiFactory.Child(chat, "Sobra").gameObject.AddComponent<LayoutElement>().flexibleHeight = 1000f;

            RectTransform actions = Pieces.SideRow(frame.Body, TapHeight, 12);
            actions.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            foreach (MiTuboChoiceView action in live.Actions)
            {
                string id = action.Id;
                Outlined(actions, action.Name, null, action.Open ? Theme.MiTuboAccent : Theme.MiTuboSoft, action.Open ? Theme.MiTuboCard : Theme.MiTuboBack,
                    action.Open ? Theme.MiTuboInk : Theme.MiTuboMuted, Border, 40f, 26, action.Open, () =>
                    {
                        if (!action.Open)
                        {
                            return;
                        }

                        presenter.ActMiTuboLive(id);
                        Sounds.Play(Sound.Correct);
                        frame.Changed();
                        frame.Open(Page.Live, string.Empty);
                    });
            }

            LiveButtons(frame, live);
            if (live.AskLine != null)
            {
                _livePlaying = _livePlaying && AutoChat;
                AskLive(frame, live);
                return;
            }

            if (_livePlaying && AutoChat)
            {
                // La próxima línea llega sola; el reloj se bota al volver a dibujar o al salir.
                _liveClock = new GameObject("Reloj del chat");
                _liveClock.transform.SetParent(frame.Body, false);
                _liveClock.AddComponent<LayoutElement>().ignoreLayout = true;
                bool done = false;
                Moves.Run(_liveClock, ChatSeconds, t =>
                {
                    if (t >= 1f && !done)
                    {
                        done = true;
                        NextLine(frame);
                    }
                });
            }
        }

        /// <summary>Si el chat puede avanzar solo; con el movimiento apagado, cada toque trae una línea.</summary>
        private static bool AutoChat => Moves.Enabled && Application.isPlaying;

        private static void NextLine(Frame frame)
        {
            // El directo se pudo cerrar mientras corría el reloj (al avanzar el tiempo).
            if (frame.Presenter.MiTuboLive()?.Finished != false)
            {
                return;
            }

            frame.Presenter.NextMiTuboLive();
            frame.Changed();
            frame.Open(Page.Live, string.Empty);
        }

        /// <summary>Iniciar o Pausa, y Terminar; al final, solo despedirse.</summary>
        private static void LiveButtons(Frame frame, MiTuboLiveView live)
        {
            LifePresenter presenter = frame.Presenter;
            void Finish()
            {
                _livePlaying = false;
                presenter.FinishMiTuboLive();
                Sounds.Play(Sound.Stamp);
                frame.Changed();
                frame.Open(Page.Live, string.Empty);
            }

            if (live.LastStep)
            {
                _livePlaying = false;
                Big(frame.Body, "mitubo.listo", presenter.Text("ui.mitubo.vivo.despedirte"), Finish);
                return;
            }

            RectTransform row = Row(frame.Body, "Botones", 18);
            string play = _livePlaying && AutoChat ? "ui.mitubo.vivo.pausa" : live.JustStarted ? "ui.mitubo.vivo.iniciar" : "ui.mitubo.vivo.seguir";
            Stretch(Outlined(row, presenter.Text(play), null, Theme.MiTuboAccent, Theme.MiTuboAccent, Theme.MiTuboAccentInk, Border, 40f, 30, true, () =>
            {
                if (_livePlaying && AutoChat)
                {
                    _livePlaying = false;
                    frame.Open(Page.Live, string.Empty);
                    return;
                }

                _livePlaying = true;
                NextLine(frame);
            }).transform);
            Stretch(Outlined(row, presenter.Text("ui.mitubo.vivo.terminar"), null, Theme.MiTuboSoft, Theme.MiTuboCard, Theme.MiTuboInk, Border, 40f, 30, true, Finish).transform);
        }

        /// <summary>Lo que hay que resolver: la carta al centro. El chat espera y no se puede dejar para después.</summary>
        private static void AskLive(Frame frame, MiTuboLiveView live)
        {
            MiTuboLiveLineView line = live.AskLine!;
            DecisionCard(
                frame,
                live.AskTitle,
                row => Avatar(frame, row, line.Figure, line.Author.TrimStart('@'), 88f),
                line.Author,
                line.Text,
                line.Kind == MiTuboLiveRules.LineTroll,
                live.Answers,
                null,
                choice =>
                {
                    frame.Presenter.AnswerMiTuboLive(choice);
                    frame.Changed();
                    frame.Open(Page.Live, string.Empty);
                });
        }

        /// <summary>Las últimas líneas que caben: la encuesta ocupa como dos, un aviso menos que una.</summary>
        private static List<MiTuboLiveLineView> LastLines(LifePresenter presenter, MiTuboLiveView live)
        {
            var shown = new List<MiTuboLiveLineView>();
            float used = 0f;
            for (int i = live.Lines.Count - 1; i >= 0; i--)
            {
                MiTuboLiveLineView line = live.Lines[i];
                float room = IsPoll(presenter, line, live) ? 2f : line.Kind == MiTuboLiveRules.LineNote ? 0.7f : 1f;
                used += room + (line.Text.Length > LongLine ? 0.4f : 0f);
                if (used > ChatRoom && shown.Count > 0)
                {
                    break;
                }

                shown.Insert(0, line);
            }

            return shown;
        }

        /// <summary>Si esa línea es la encuesta (se dibuja con sus barras).</summary>
        private static bool IsPoll(LifePresenter presenter, MiTuboLiveLineView line, MiTuboLiveView live) =>
            line.Kind == MiTuboLiveRules.LineNote && live.Poll.Count == 2 && line.Text == presenter.Text("mitubo.vivo.nota.encuesta");

        /// <summary>
        /// Una línea del chat, cada tipo con su forma: tu gente con su cara, un desconocido con su
        /// inicial, un aporte en amarillo con su monto, el canal que te manda gente con su "+42", lo
        /// feo con ▲, lo tuyo a la derecha y los avisos de la app en su caja (la encuesta con barras).
        /// </summary>
        private static RectTransform ChatLine(Frame frame, RectTransform parent, MiTuboLiveLineView line, MiTuboLiveView live)
        {
            LifePresenter presenter = frame.Presenter;
            if (IsPoll(presenter, line, live))
            {
                RectTransform vote = Card(parent, "Encuesta", Theme.MiTuboAccent, Theme.MiTuboCard, 20);
                UiFactory.Label(vote, line.Text, TextSize.Body, Theme.MiTuboInk, FontStyles.Bold);
                foreach (MiTuboShareView idea in live.Poll)
                {
                    Goal(vote, (idea.Highlight ? "✓ " : string.Empty) + idea.Percent + " %  " + idea.Label, idea.Percent / 100f);
                }

                return (RectTransform)vote.parent;
            }

            if (line.Kind == MiTuboLiveRules.LineNote)
            {
                RectTransform note = Card(parent, "Aviso", Theme.MiTuboSoft, Theme.MiTuboBack, 16);
                UiFactory.Label(note, line.Text, TextSize.Note, Theme.MiTuboMuted, FontStyles.Bold);
                return (RectTransform)note.parent;
            }

            bool boxed = line.Kind == MiTuboLiveRules.LineSupport || line.Kind == MiTuboLiveRules.LineVisit || line.Kind == MiTuboLiveRules.LineTroll || line.Kind == MiTuboLiveRules.LineYou;
            Color fill = line.Kind == MiTuboLiveRules.LineSupport ? Theme.MiTuboMine : line.Kind == MiTuboLiveRules.LineTroll ? Theme.MiTuboBad : line.Kind == MiTuboLiveRules.LineVisit ? Theme.MiTuboGood : Theme.MiTuboSoft;
            Color ink = line.Kind == MiTuboLiveRules.LineSupport ? Theme.MiTuboMineInk : line.Kind == MiTuboLiveRules.LineTroll ? Theme.MiTuboBadInk : line.Kind == MiTuboLiveRules.LineVisit ? Theme.MiTuboGoodInk : Theme.MiTuboInk;
            RectTransform row = Row(parent, "Línea", 16);
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            if (boxed)
            {
                Image back = UiFactory.RoundedImage(row.gameObject, fill);
                back.pixelsPerUnitMultiplier = 28f / 20f;
                back.raycastTarget = false;
                layout.padding = new RectOffset(16, 16, 12, 12);
            }

            Avatar(frame, row, line.Kind == MiTuboLiveRules.LineYou ? live.Player : line.Figure, line.Author.TrimStart('@'), 68f);
            RectTransform text = UiFactory.Column(row, "Texto", 0, 0);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            string who = line.Relation.Length > 0 ? line.Author + " (" + line.Relation + ")" : line.Author;
            UiFactory.Label(text, who, TextSize.Note, boxed ? ink : Theme.MiTuboMuted, FontStyles.Bold);
            UiFactory.Label(text, (line.Kind == MiTuboLiveRules.LineTroll ? "▲ " : string.Empty) + line.Text, TextSize.Body, ink);
            if (line.Amount.Length > 0)
            {
                TextMeshProUGUI amount = UiFactory.Label(row, line.Amount, TextSize.Emphasis, ink, FontStyles.Bold, Face.Mono);
                amount.textWrappingMode = TextWrappingModes.NoWrap;
            }

            return row;
        }

        // ─── El resumen ───

        private static void LiveSummary(Frame frame, MiTuboLiveView live)
        {
            LifePresenter presenter = frame.Presenter;
            RectTransform thumb = OwnThumb(frame, frame.Body, live.CategoryId, live.Player!, live.Adult, 1, false, string.Empty, WideHeight * 0.62f, null);
            if (live.GoalMet)
            {
                RectTransform stamp = Pieces.Stamp(thumb, presenter.Text("ui.mitubo.vivo.meta_lograda"), new Vector2(1f, 0f), new Vector2(-30f, 30f), Theme.MiTuboAccent, Theme.MiTuboCard, Face.Mono);
                Moves.StampHit(stamp);
            }

            UiFactory.Label(frame.Body, live.Title, TextSize.Emphasis, Theme.MiTuboInk, FontStyles.Bold);
            RectTransform tiles = Row(frame.Body, "Cuadros", 16);
            SummaryTile(tiles, presenter.Text("ui.mitubo.vivo.mas_gente"), live.Peak);
            SummaryTile(tiles, presenter.Text("ui.mitubo.vivo.duro"), live.Time);
            SummaryTile(tiles, presenter.Text("ui.mitubo.vivo.nuevos"), live.NewSubscribers);
            EqualTiles(tiles);

            if (live.PollWinner.Length > 0)
            {
                RectTransform winner = Card(frame.Body, "Encuesta", Theme.MiTuboMineInk, Theme.MiTuboMine, 24);
                UiFactory.Label(winner, presenter.Text("ui.mitubo.vivo.gano"), TextSize.Note, Theme.MiTuboMineInk, FontStyles.Bold);
                UiFactory.Label(winner, live.PollWinner, TextSize.Emphasis, Theme.MiTuboMineInk, FontStyles.Bold);
                UiFactory.Label(winner, presenter.Text("ui.mitubo.vivo.gano.nota"), TextSize.Note, Theme.MiTuboMineInk);
            }

            if (live.Raised.Length > 0)
            {
                Pieces.Receipt(frame.Body, presenter.Text("ui.mitubo.vivo.aportes"), null, new (string, string, bool, UnityAction?)[]
                {
                    (presenter.Text("ui.mitubo.vivo.te_dieron"), live.Raised, true, null),
                    (presenter.Text("ui.mitubo.vivo.se_queda"), live.AppShare, false, null),
                }, (presenter.Text("ui.mitubo.vivo.para_ti"), live.Yours, true), null);
            }
            else if (live.NoSupport.Length > 0)
            {
                RectTransform locked = Card(frame.Body, "Aportes cerrados", Theme.MiTuboSoft, Theme.MiTuboBack, 24);
                RectTransform row = Row(locked, "Fila", 16);
                row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
                row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
                Icons.Place(row, "mitubo.candado", 44f, Theme.MiTuboMuted);
                Muted(row, live.NoSupport);
            }

            if (live.Microphone.Length > 0)
            {
                Stretch(Outlined(frame.Body, presenter.Text("ui.mitubo.vivo.comprar", live.Microphone), null, live.CanBuyMicrophone ? Theme.MiTuboAccent : Theme.MiTuboSoft,
                    live.CanBuyMicrophone ? Theme.MiTuboCard : Theme.MiTuboBack, live.CanBuyMicrophone ? Theme.MiTuboInk : Theme.MiTuboMuted, Border, 40f, 30, true, () =>
                    {
                        if (!live.CanBuyMicrophone)
                        {
                            return;
                        }

                        presenter.BuyMiTuboMicrophone();
                        Sounds.Play(Sound.Register);
                        frame.Changed();
                        frame.Open(Page.Live, string.Empty);
                    }).transform);
                Muted(frame.Body, presenter.Text(live.CanBuyMicrophone ? "ui.mitubo.vivo.comprar.nota" : "ui.mitubo.no_alcanza"));
            }

            if (live.Present.Count > 0)
            {
                Kicker(frame.Body, presenter.Text("ui.mitubo.vivo.estuvieron"));
                RectTransform people = Pieces.SideRow(frame.Body, 150f, 22);
                foreach (MiTuboContactView person in live.Present)
                {
                    RectTransform one = UiFactory.Column(people, person.Name, 0, 6);
                    one.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;
                    one.GetComponent<VerticalLayoutGroup>().childForceExpandWidth = false;
                    Avatar(frame, one, person.Figure, person.Name, 96f);
                    UiFactory.Label(one, person.Name, TextSize.Note, Theme.MiTuboInk).textWrappingMode = TextWrappingModes.NoWrap;
                }
            }

            if (live.Best.Count > 0)
            {
                Kicker(frame.Body, presenter.Text("ui.mitubo.vivo.lo_mejor"));
                RectTransform best = UiFactory.Column(frame.Body, "Lo mejor", 0, 12);
                foreach (MiTuboLiveLineView line in live.Best)
                {
                    ChatLine(frame, best, line, live);
                }
            }

            Big(frame.Body, "mitubo.listo", presenter.Text("ui.mitubo.vivo.guardar"), () => CloseLive(frame, true));
            Muted(frame.Body, presenter.Text("ui.mitubo.vivo.guardar.nota"));
            Stretch(Outlined(frame.Body, presenter.Text("ui.mitubo.vivo.borrar"), null, Theme.MiTuboSoft, Theme.MiTuboCard, Theme.MiTuboInk, Border, 40f, 30, true, () => CloseLive(frame, false)).transform);
            Space(frame.Body, 30f);
        }

        /// <summary>Un cuadro del resumen: el número en grande y qué es, debajo.</summary>
        private static void SummaryTile(RectTransform row, string name, string big)
        {
            RectTransform tile = Card(row, name, Theme.MiTuboSoft, Theme.MiTuboCard, 18);
            UiFactory.Label(tile, big, TextSize.Emphasis, Theme.MiTuboInk, FontStyles.Bold, Face.Mono).textWrappingMode = TextWrappingModes.NoWrap;
            Muted(tile, name);
        }

        private static void CloseLive(Frame frame, bool save)
        {
            frame.Presenter.CloseMiTuboLive(save);
            Sounds.Play(save ? Sound.Approved : Sound.PageTurn);
            frame.Changed();
            _scrollGoal = "arriba";
            frame.Open(Page.Profile, string.Empty);
        }
    }
}
