#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Estudiar un ramo (D5a) con la forma nueva: tu cuaderno (D15-3b; Isaias eligió la opción
    /// B, "tu cuaderno", el 29-11-2026). Con el tiempo parado, en Estudios:
    /// <list type="bullet">
    /// <item>Tus ramos: la prueba que viene en un recorte y cada ramo en una fila con su barra.</item>
    /// <item>Antes de estudiar: lo que vas a estudiar en un recorte y con quién estudias, cada
    /// persona con su foto carnet.</item>
    /// <item>Las preguntas: arriba con quién estudias; la pregunta escrita a mano en una hoja
    /// de tu cuaderno con líneas, y las alternativas también a mano. Al responder se corrige como
    /// un cuaderno: lo malo tachado en rojo, lo bueno en verde, y lo que dice quien te ayuda en
    /// su propia tinta.</item>
    /// <item>El resultado: tu hoja con lo que anotaste en cada pregunta y, abajo, lo que cambió.</item>
    /// </list>
    /// Todo lo que dice lo da el núcleo (<see cref="LifePresenter.StudySubjects"/> y los demás);
    /// aquí solo se dibuja, con las piezas comunes (<see cref="Pieces"/>).
    /// </summary>
    public sealed class StudyScreen
    {
        private const string Letters = "abcd";

        private readonly Transform _parent;
        private readonly PeoplePhotos _photos;
        private RectTransform? _layer;
        private RectTransform _top = null!;
        private RectTransform _body = null!;
        private LifePresenter _presenter = null!;
        private System.Action? _openReport;
        private System.Action? _openOthers;

        /// <summary>Con quién se estudia esta tarde (la elegida en la lista), y su número en la lista.</summary>
        private StudyPartnerView? _partner;
        private int _chosen;

        /// <summary>Si está resolviendo una tarea de la pega con preguntas (D5b2) y no estudiando un ramo.</summary>
        private bool _taskQuiz;

        /// <summary>Lo que se hace al terminar las preguntas de la tarea.</summary>
        private System.Action? _taskDone;

        /// <summary>La última prueba por la que sonó la campanita (suena una sola vez por prueba).</summary>
        private static string? _bellFor;

        public StudyScreen(Transform parent)
        {
            _parent = parent;
            _photos = new PeoplePhotos(parent);
        }

        /// <summary>Se llama después de estudiar, para que la pantalla principal muestre las barras y las tardes nuevas.</summary>
        public System.Action? Changed { get; set; }

        /// <summary>Se llama al pedir un momento desde "Lo que decides tú", para que la pantalla principal lo muestre.</summary>
        public System.Action? Requested { get; set; }

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        /// <summary>
        /// Abre tus ramos. <paramref name="openReport"/> abre tu libreta, tu curso y tus notas;
        /// <paramref name="openOthers"/>, lo demás que puedes hacer en Estudios (null si no hay nada más).
        /// </summary>
        public void Show(LifePresenter presenter, System.Action openReport, System.Action? openOthers)
        {
            _direct = false;
            _taskQuiz = false;
            _presenter = presenter;
            _openReport = openReport;
            _openOthers = openOthers;
            Ensure();
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            DrawList();
        }

        /// <summary>Si se entró directo a un ramo desde la sala (D16c): al salir o terminar se vuelve a la sala, no a la lista.</summary>
        private bool _direct;

        /// <summary>
        /// Entra directo a un ramo desde la sala: con <paramref name="partner"/>, a las preguntas con esa persona; sin
        /// nadie elegido, a leer lo que se está pasando.
        /// </summary>
        public void ShowSubject(LifePresenter presenter, string subjectId, StudyPartnerView? partner)
        {
            _direct = true;
            _taskQuiz = false;
            _presenter = presenter;
            Ensure();
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            if (partner == null)
            {
                DrawIntro(subjectId, false);
                return;
            }

            string name = presenter.StudyIntro(subjectId).Name;
            _partner = partner;
            StudyQuestionView question = presenter.StartStudy(subjectId, partner.PersonId, partner.Teacher);
            Changed?.Invoke();
            DrawQuestion(name, question);
        }

        /// <summary>Vuelve a tus ramos o, si se entró directo desde la sala, a la sala.</summary>
        private void Back()
        {
            if (!_direct)
            {
                DrawList();
                return;
            }

            Close();
            Changed?.Invoke();
        }

        /// <summary>
        /// Resolver una tarea de la pega con lo que sabes (D5b2): las mismas preguntas de una tarde
        /// de estudio, pero de los temas de la tarea, y al final cómo salió y cómo te ve tu jefa.
        /// </summary>
        public void ShowTaskQuiz(LifePresenter presenter, System.Action done)
        {
            _presenter = presenter;
            _taskQuiz = true;
            _taskDone = done;
            _partner = null;
            Ensure();
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            StudyQuestionView first = presenter.StartTaskQuiz();
            DrawQuestion(presenter.Text("ui.tarea.saber.titulo"), first);
        }

        /// <summary>
        /// Para las capturas: 0 tus ramos, 1 con quién estudias, 2 una pregunta ya respondida (mal,
        /// para ver la corrección) y 3 el resultado de la tarde. Elige el primer ramo que se puede
        /// estudiar y, si hay, a alguien del curso. Falso si no hay ramo que estudiar.
        /// </summary>
        public bool ShowForCapture(LifePresenter presenter, int stage, System.Action openReport)
        {
            Show(presenter, openReport, null);
            StudySubjectView? subject = presenter.StudySubjects().FirstOrDefault(s => s.CanStudy);
            if (stage == 0 || subject == null)
            {
                return subject != null;
            }

            StudyIntroView intro = presenter.StudyIntro(subject.SubjectId);
            int mate = intro.Partners.ToList().FindIndex(p => p.PersonId != null);
            _chosen = mate < 0 ? 0 : mate;
            _partner = intro.Partners[_chosen];
            if (stage == 1)
            {
                DrawIntro(subject.SubjectId, true);
                return true;
            }

            StudyQuestionView question = presenter.StartStudy(subject.SubjectId, _partner.PersonId, _partner.Teacher);
            if (stage == 2)
            {
                List<Button> options = DrawQuestion(intro.Name, question);
                Answer(intro.Name, options, (presenter.Session.Study!.Current!.CorrectPosition + 1) % question.Options.Count);
                return true;
            }

            StudyQuestionView? next = question;
            for (int i = 0; next != null; i++)
            {
                int right = presenter.Session.Study!.Current!.CorrectPosition;
                presenter.AnswerStudy(i == 1 ? (right + 1) % next.Options.Count : right);
                next = presenter.StudyQuestion();
            }

            DrawResult(presenter.FinishStudy());
            return true;
        }

        public void Close()
        {
            if (_layer != null)
            {
                _layer.gameObject.SetActive(false);
                _photos.Clear();
            }
        }

        private void Ensure()
        {
            if (_layer != null)
            {
                return;
            }

            _layer = UiFactory.Overlay(_parent, "Estudiar", Theme.Background);
            VerticalLayoutGroup page = _layer.gameObject.AddComponent<VerticalLayoutGroup>();
            page.childControlWidth = true;
            page.childControlHeight = true;
            page.childForceExpandWidth = true;
            page.childForceExpandHeight = false;

            _top = UiFactory.Column(_layer, "Arriba", 0, 0);
            _body = UiFactory.ScrollColumn(_layer, "Ramos", 48, 20);
            ((RectTransform)_body.parent!.parent!).GetComponent<Image>().color = Color.clear;
        }

        /// <summary>Deja la página en blanco con su franja de arriba. Sin <paramref name="back"/> no hay Volver (a la mitad de las preguntas no se sale).</summary>
        private void StartPage(string title, System.Action? back)
        {
            _photos.Trim();
            UiFactory.Clear(_top);
            Pieces.TopBar(_top, title, back == null ? (UnityEngine.Events.UnityAction?)null : () =>
            {
                Sounds.Play(Sound.PageTurn);
                back();
            });
            UiFactory.Clear(_body);
            _body.anchoredPosition = Vector2.zero;
        }

        // ---------- Tus ramos ----------

        private void DrawList()
        {
            LifePresenter presenter = _presenter;
            StartPage(presenter.Text("ui.grupo.estudios"), Close);
            IReadOnlyList<StudySubjectView> subjects = presenter.StudySubjects();
            string? bell = null;
            foreach (StudySubjectView subject in subjects)
            {
                if (subject.Upcoming != null && bell == null)
                {
                    bell = subject.SubjectId + subject.Upcoming;
                    string id = subject.SubjectId;
                    Pieces.Clipping(_body, subject.Upcoming.ToUpperInvariant(), presenter.Text("ui.lugar.prueba_recorte", subject.Name, subject.Topic, subject.MasteryLabel),
                        subject.CanStudy ? () => OpenIntro(id) : (UnityEngine.Events.UnityAction?)null);
                }
            }

            Pieces.Section(_body, presenter.Text("ui.estudio.tus_ramos"), presenter.FreeTime()?.Label);
            foreach (StudySubjectView subject in subjects)
            {
                string id = subject.SubjectId;
                RowTone tone = subject.Level == LifeBarLevel.Good ? RowTone.Good : subject.Level == LifeBarLevel.Middle ? RowTone.Normal : RowTone.Bad;
                RectTransform row = Pieces.MeterRow(_body, subject.Name, subject.Average, subject.Topic, subject.MasteryLabel, subject.Mastery / 100f, tone,
                    subject.CanStudy ? () => OpenIntro(id) : (UnityEngine.Events.UnityAction?)null);
                if (!subject.CanStudy)
                {
                    Pieces.Dim(row);
                }
            }

            UiFactory.Label(_body, presenter.Text("ui.estudio.explica_barra"), TextSize.Note, Theme.MutedInk);
            DrawDecisions(presenter);
            Door(presenter.Text("ui.estudio.ver_libreta"), _openReport);
            if (_openOthers != null)
            {
                Door(presenter.Text("ui.estudio.otras"), _openOthers);
            }

            if (bell != null && bell != _bellFor)
            {
                _bellFor = bell;
                Sounds.Play(Sound.SchoolBell);
            }
        }

        /// <summary>Una fila que cierra los ramos y lleva a otra pantalla.</summary>
        private void Door(string text, System.Action? open)
        {
            Pieces.Row(_body, text, "›", null, RowTone.Normal, () =>
            {
                Sounds.Play(Sound.PageTurn);
                Close();
                open?.Invoke();
            });
        }

        /// <summary>
        /// Lo que decides tú en el colegio (D5a3): copiar en la prueba que viene, hacer la
        /// cimarra... Al tocar uno pasa ahí mismo como momento, y se cierra Estudios para verlo.
        /// </summary>
        private void DrawDecisions(LifePresenter presenter)
        {
            var actions = presenter.StudyActions();
            if (actions.Count == 0)
            {
                return;
            }

            Pieces.Section(_body, presenter.Text("ui.estudio.decides_tu"));
            foreach (ActionView action in actions)
            {
                string eventId = action.EventId;
                Pieces.Row(_body, action.Label, "›", null, RowTone.Normal, () =>
                {
                    Sounds.Play(Sound.PencilTap);
                    if (presenter.Session.Request(eventId))
                    {
                        Close();
                        Requested?.Invoke();
                    }
                });
            }
        }

        // ---------- Antes de estudiar ----------

        private void OpenIntro(string subjectId)
        {
            Sounds.Play(Sound.PageTurn);
            DrawIntro(subjectId, false);
        }

        /// <summary>Lo que vas a estudiar en un recorte, cuánto lo dominas y con quién estudias (la elegida con la raya amarilla).</summary>
        private void DrawIntro(string subjectId, bool keepChoice)
        {
            LifePresenter presenter = _presenter;
            StudyIntroView intro = presenter.StudyIntro(subjectId);
            if (!keepChoice || _chosen >= intro.Partners.Count)
            {
                _chosen = 0;
            }

            StartPage(intro.Name, Back);
            Pieces.Clipping(_body, presenter.Text("ui.estudio.lo_que_vas").ToUpperInvariant(), intro.Reading);
            Pieces.Section(_body, presenter.Text("ui.estudio.dominio_corto"), intro.Mastery + "%");
            Pieces.Meter(_body, intro.Mastery / 100f, intro.Level == LifeBarLevel.Good ? RowTone.Good : intro.Level == LifeBarLevel.Middle ? RowTone.Normal : RowTone.Bad);

            Pieces.Section(_body, presenter.Text("ui.estudio.con_quien"));
            for (int i = 0; i < intro.Partners.Count; i++)
            {
                StudyPartnerView partner = intro.Partners[i];
                int index = i;
                UnityEngine.Events.UnityAction choose = () =>
                {
                    Sounds.Play(Sound.PhotoClick);
                    _chosen = index;
                    DrawIntro(subjectId, true);
                };
                RectTransform row = partner.PersonId is int personId
                    ? Pieces.PersonRow(_body, _photos.Of(presenter, personId), false, partner.Name, partner.Caption, -1f, RowTone.Normal, choose)
                    : Pieces.Row(_body, partner.Name, null, partner.Caption, RowTone.Normal, choose);
                if (i == _chosen)
                {
                    Pieces.MarkYours(row);
                }
            }

            UiFactory.Label(_body, intro.Note, TextSize.Note, Theme.MutedInk);
            Pieces.Button(_body, presenter.Text("ui.estudio.empezar"), ButtonKind.Primary, () =>
            {
                _partner = intro.Partners[_chosen];
                StudyQuestionView question = presenter.StartStudy(subjectId, _partner.PersonId, _partner.Teacher);
                Changed?.Invoke();
                DrawQuestion(intro.Name, question);
            });
        }

        // ---------- Las preguntas, en tu cuaderno ----------

        /// <summary>Con quién estudias, arriba de la hoja: su foto carnet y su nombre. Nada si estudias sin nadie o con tu profe.</summary>
        private void Company(string key)
        {
            if (_partner?.PersonId is int personId)
            {
                Pieces.PersonRow(_body, _photos.Of(_presenter, personId), false, _presenter.Text(key, _partner.Name), _partner.Caption, -1f, RowTone.Normal, null);
            }
        }

        /// <summary>La pregunta impresa en tu cuaderno, con sus alternativas impresas (lo que se anota encima va a mano). Devuelve las alternativas.</summary>
        private List<Button> DrawQuestion(string subjectName, StudyQuestionView question)
        {
            StartPage(subjectName, null);
            if (!_taskQuiz)
            {
                Company("ui.estudio.estudias_con");
            }

            RectTransform sheet = Pieces.Notebook(_body, question.Caption);
            Pieces.Printed(sheet, question.Text, Theme.PaperInk);
            var options = new List<Button>();
            for (int i = 0; i < question.Options.Count; i++)
            {
                int position = i;
                options.Add(Pieces.NotebookOption(sheet, Letters.Substring(i, 1), question.Options[i], () => Answer(subjectName, options, position)));
            }

            return options;
        }

        /// <summary>Responde: corrige la hoja como un cuaderno, escribe por qué y lo que dice quien te ayuda, y deja el botón para seguir.</summary>
        private void Answer(string subjectName, List<Button> options, int position)
        {
            LifePresenter presenter = _presenter;
            if (options.Count == 0 || !options[0].interactable)
            {
                return;
            }

            StudyAnswerView answer = _taskQuiz ? presenter.AnswerTaskQuiz(position) : presenter.AnswerStudy(position);
            Sounds.Play(answer.Correct ? Sound.Correct : Sound.RedMark);
            Changed?.Invoke();
            for (int i = 0; i < options.Count; i++)
            {
                bool chosen = i == answer.Chosen;
                bool correct = i == answer.CorrectPosition;
                string? note = !correct ? null : presenter.Text(chosen ? "ui.estudio.marca.bien" : "ui.estudio.marca.era");
                Pieces.MarkNotebookOption(options[i], chosen, correct, note);
            }

            Transform sheet = options[0].transform.parent;
            Pieces.Handwriting(sheet, answer.Verdict + " " + answer.Explanation, answer.Correct ? Theme.NotebookGoodNote : Theme.NotebookBadNote);
            if (answer.PartnerLine != null)
            {
                Pieces.Handwriting(sheet, answer.PartnerLine, Theme.NotebookHelper);
            }

            if (!answer.Correct && !_taskQuiz)
            {
                UiFactory.Label(_body, presenter.Text("ui.estudio.error_no_baja"), TextSize.Note, Theme.MutedInk);
            }

            string next = presenter.Text(answer.HasNext ? "ui.estudio.siguiente" : "ui.estudio.terminar");
            Pieces.Button(_body, next, ButtonKind.Primary, () =>
            {
                StudyQuestionView? following = !answer.HasNext ? null : _taskQuiz ? presenter.TaskQuizQuestion() : presenter.StudyQuestion();
                if (following != null)
                {
                    Sounds.Play(Sound.PageTurn);
                    DrawQuestion(subjectName, following);
                    return;
                }

                if (_taskQuiz)
                {
                    TaskQuizResultView outcome = presenter.FinishTaskQuiz();
                    Sounds.Play(outcome.Change > 0 ? Sound.Approved : Sound.RedMark);
                    DrawTaskResult(outcome);
                    return;
                }

                StudyResultView result = presenter.FinishStudy();
                Sounds.Play(result.MasteryAfter > result.MasteryBefore ? Sound.Approved : Sound.PageTurn);
                Changed?.Invoke();
                DrawResult(result);
            });
        }

        // ---------- El resultado ----------

        /// <summary>Tu hoja con lo que anotaste (lo bueno en verde, lo malo tachado con la respuesta correcta) y abajo lo que cambió.</summary>
        private void DrawResult(StudyResultView result)
        {
            LifePresenter presenter = _presenter;
            StartPage(result.Title, null);
            if (result.PartnerId != null)
            {
                Company("ui.estudio.estudiaste_con");
            }

            RectTransform sheet = Pieces.Notebook(_body, presenter.Text("ui.estudio.anotaste"));
            for (int i = 0; i < result.Notes.Count; i++)
            {
                StudyNoteView note = result.Notes[i];
                Pieces.Printed(sheet, (i + 1) + ". " + note.Question, Theme.PaperMutedInk, TextSize.Body, FontStyles.Normal);
                if (note.IsCorrect)
                {
                    Pieces.Handwriting(sheet, note.Chosen + "   " + presenter.Text("ui.estudio.marca.bien"), Theme.NotebookGoodNote);
                }
                else
                {
                    Pieces.Handwriting(sheet, "<s>" + note.Chosen + "</s>   " + presenter.Text("ui.estudio.era", note.Correct), Theme.NotebookBadNote);
                }
            }

            Pieces.Handwriting(sheet, result.Score, Theme.PaperInk, TextSize.HandwritingQuestion);

            Pieces.Section(_body, presenter.Text("ui.estudio.lo_que_cambio"), result.FreeTime.Label);
            UiFactory.Label(_body, result.MasteryText, TextSize.Body, result.MasteryAfter > result.MasteryBefore ? Theme.Good : Theme.MutedInk);
            Pieces.Meter(_body, result.MasteryAfter / 100f, result.Level == LifeBarLevel.Good ? RowTone.Good : result.Level == LifeBarLevel.Middle ? RowTone.Normal : RowTone.Bad);
            Pieces.Changes(_body, result.Changes.Select(c => (c.Label, c.IsGood)));
            if (result.TestTitle != null)
            {
                Pieces.Clipping(_body, result.TestTitle.ToUpperInvariant(), result.TestText ?? string.Empty);
            }

            UiFactory.Label(_body, result.Note, TextSize.Note, Theme.MutedInk);
            Pieces.Button(_body, presenter.Text("ui.estudio.listo"), ButtonKind.Primary, Back);
        }

        /// <summary>Cómo salió la tarea resuelta con lo que sabes: aciertos y la frase en tu hoja, y la barra de tu jefa.</summary>
        private void DrawTaskResult(TaskQuizResultView result)
        {
            LifePresenter presenter = _presenter;
            StartPage(result.Title, null);
            RectTransform sheet = Pieces.Notebook(_body, string.Empty);
            Pieces.Handwriting(sheet, result.Score, Theme.PaperInk, TextSize.HandwritingQuestion);
            Pieces.Handwriting(sheet, result.Verdict, result.Change > 0 ? Theme.NotebookGoodNote : Theme.NotebookBadNote);

            LifeBarLevel level = LifeBarView.LevelOf(result.Performance);
            RowTone tone = level == LifeBarLevel.Good ? RowTone.Good : level == LifeBarLevel.Middle ? RowTone.Normal : RowTone.Bad;
            Pieces.Section(_body, result.BarTitle, result.Performance + "%");
            Pieces.Meter(_body, result.Performance / 100f, tone);
            UiFactory.Label(_body, result.Phrase, TextSize.Body, Theme.MutedInk);
            Pieces.Button(_body, presenter.Text("ui.estudio.listo"), ButtonKind.Primary, () =>
            {
                _taskQuiz = false;
                Close();
                _taskDone?.Invoke();
                _taskDone = null;
            });
        }
    }
}
