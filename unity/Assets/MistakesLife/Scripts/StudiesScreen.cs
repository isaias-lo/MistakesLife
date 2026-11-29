#nullable enable

using System.Collections.Generic;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Tus estudios con la forma nueva (D15-3b; Isaias aprobó los bocetos el 29-11-2026: "me
    /// encantó"). Tres páginas, cada una con la franja Pacífico arriba y armada con las piezas
    /// comunes (<see cref="Pieces"/>):
    /// <list type="bullet">
    /// <item>Tu libreta: el promedio en número grande, el timbre de cómo cerró el año (solo con
    /// notas finales) y cinco notas a la vista; el resto detrás de "Ver las N notas".</item>
    /// <item>Tu curso (o tu sección): cuántos son en número grande y cada compañero en una fila con
    /// su foto carnet, como en Tu gente. Se toca para abrir su ficha.</item>
    /// <item>Tu malla: en qué semestre vas en grande y cada semestre en una fila: aprobado en
    /// verde, el que cursas con la raya amarilla, el que repites en rojo y los que faltan apagados.</item>
    /// </list>
    /// Abajo de cada página están las puertas a las otras dos. Todo lo que dice lo da el núcleo.
    /// Regla: aquí no se decide nada.
    /// </summary>
    public sealed class StudiesScreen
    {
        private enum Tab
        {
            Notes,
            Class,
            Plan,
        }

        /// <summary>Cuántas notas se ven antes de "Ver las N notas" (regla de forma 4: listas de cuatro o cinco).</summary>
        private const int MarksShown = 5;

        /// <summary>Cuántos compañeros se ven al abrir, y de a cuántos se suman.</summary>
        private const int MatesShown = 4;
        private const int MatesStep = 5;

        private readonly Transform _parent;
        private readonly PeoplePhotos _photos;
        private RectTransform? _layer;
        private RectTransform _top = null!;
        private RectTransform _body = null!;
        private LifePresenter? _presenter;
        private Tab _tab;
        private bool _allMarks;
        private int _matesShown = MatesShown;

        public StudiesScreen(Transform parent)
        {
            _parent = parent;
            _photos = new PeoplePhotos(parent);
        }

        /// <summary>La ficha completa de un compañero, en Tu gente.</summary>
        public System.Action<int>? OpenCard { get; set; }

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        /// <summary>Si hay algo que mostrar: notas, un curso o una carrera.</summary>
        public static bool HasStudies(LifePresenter presenter) =>
            presenter.ReportCard() != null || presenter.SchoolClass() != null || presenter.StudyPlan() != null;

        public void Show(LifePresenter presenter)
        {
            Show(presenter, presenter.ReportCard() != null ? 0 : presenter.SchoolClass() != null ? 1 : 2);
        }

        /// <summary>Abre en una página: 0 la libreta, 1 el curso o la sección, 2 la malla.</summary>
        public void Show(LifePresenter presenter, int page)
        {
            Ensure();
            _presenter = presenter;
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            Open(page <= 0 ? Tab.Notes : page == 1 ? Tab.Class : Tab.Plan);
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

            _layer = UiFactory.Overlay(_parent, "Estudios", Theme.Background);
            VerticalLayoutGroup page = _layer.gameObject.AddComponent<VerticalLayoutGroup>();
            page.childControlWidth = true;
            page.childControlHeight = true;
            page.childForceExpandWidth = true;
            page.childForceExpandHeight = false;

            _top = UiFactory.Column(_layer, "Arriba", 0, 0);
            _body = UiFactory.ScrollColumn(_layer, "Hojas", 48, 20);
            ((RectTransform)_body.parent!.parent!).GetComponent<Image>().color = Color.clear;
        }

        /// <summary>Pasa a una página desde su principio (con las listas otra vez cortas).</summary>
        private void Open(Tab tab)
        {
            _tab = tab;
            _allMarks = false;
            _matesShown = MatesShown;
            Draw();
            Sounds.Play(Sound.PageTurn);
        }

        private void Draw()
        {
            LifePresenter presenter = _presenter!;
            _photos.Trim();
            UiFactory.Clear(_top);
            UiFactory.Clear(_body);
            _body.anchoredPosition = Vector2.zero;
            SchoolClassView? cls = presenter.SchoolClass();
            string title = _tab switch
            {
                Tab.Notes => presenter.Text("ui.notas.titulo"),
                Tab.Class => presenter.Text(cls != null && cls.Section ? "ui.seccion.pagina" : "ui.curso.pagina"),
                _ => presenter.Text("ui.malla.titulo"),
            };
            Pieces.TopBar(_top, title, () =>
            {
                Sounds.Play(Sound.WoodKnock);
                Close();
            });
            switch (_tab)
            {
                case Tab.Notes:
                    DrawNotes(presenter, presenter.ReportCard());
                    break;
                case Tab.Class:
                    DrawClass(presenter, cls);
                    break;
                default:
                    DrawPlan(presenter, presenter.StudyPlan());
                    break;
            }

            DrawDoors(presenter, cls);
        }

        /// <summary>Las puertas a las otras páginas que tienen algo: libreta, curso (o sección) y malla.</summary>
        private void DrawDoors(LifePresenter presenter, SchoolClassView? cls)
        {
            if (_tab != Tab.Notes && presenter.ReportCard() != null)
            {
                Door(presenter.Text("ui.notas.titulo"), null, Tab.Notes);
            }

            if (_tab != Tab.Class && cls != null)
            {
                Door(presenter.Text(cls.Section ? "ui.seccion.pagina" : "ui.curso.pagina"), cls.Students.ToString(), Tab.Class);
            }

            if (_tab != Tab.Plan && presenter.StudyPlan() != null)
            {
                Door(presenter.Text("ui.malla.titulo"), null, Tab.Plan);
            }
        }

        private void Door(string text, string? count, Tab tab)
        {
            Pieces.Row(_body, text, count == null ? "›" : count + " ›", null, RowTone.Normal, () => Open(tab));
        }

        /// <summary>
        /// La libreta: el promedio en grande con el timbre de cómo cerró (si son notas finales) y
        /// cada ramo en una fila con su nota; en rojo la que va bajo la nota de aprobar.
        /// </summary>
        private void DrawNotes(LifePresenter presenter, ReportCardView? card)
        {
            if (card == null || card.Subjects.Count == 0)
            {
                UiFactory.Label(_body, presenter.Text("ui.notas.sin_notas"), TextSize.Body, Theme.MutedInk);
                return;
            }

            string when = presenter.Text(card.Semester
                ? (card.Finals ? "ui.notas.fin_semestre" : "ui.notas.ramos_semestre")
                : (card.Finals ? "ui.notas.fin_ano" : "ui.notas.titulo"));
            if (card.General != null)
            {
                string label = presenter.Text(card.Finals ? "ui.notas.promedio_final" : "ui.notas.promedio_va").ToUpperInvariant();
                RectTransform big = Pieces.BigNumber(_body, label, card.General, card.VerdictNote.Length > 0 ? card.VerdictNote : when,
                    card.Verdict.Length == 0 ? RowTone.Normal : card.VerdictGood ? RowTone.Good : RowTone.Bad);
                if (card.Verdict.Length > 0)
                {
                    Pieces.Stamp(big, card.Verdict, new Vector2(1f, 0.5f), new Vector2(-8f, 0f));
                }
            }
            else
            {
                UiFactory.Label(_body, when, TextSize.Body, Theme.MutedInk);
            }

            Pieces.Section(_body, presenter.Text(card.Finals ? "ui.notas.finales" : "ui.notas.ramos"), card.Subjects.Count.ToString());
            int shown = _allMarks ? card.Subjects.Count : Mathf.Min(MarksShown, card.Subjects.Count);
            bool anyRed = false;
            for (int i = 0; i < card.Subjects.Count; i++)
            {
                SubjectGradesView subject = card.Subjects[i];
                anyRed |= subject.Failing;
                if (i < shown)
                {
                    Pieces.Row(_body, subject.Name, subject.Average.Length > 0 ? subject.Average : null,
                        subject.Marks.Count > 0 ? string.Join("   ", subject.Marks) : null, subject.Failing ? RowTone.Bad : RowTone.Normal);
                }
            }

            if (card.Subjects.Count > MarksShown)
            {
                Pieces.Row(_body, _allMarks ? presenter.Text("ui.notas.ver_menos") : presenter.Text("ui.notas.ver_todas", card.Subjects.Count), "›", null, RowTone.Normal, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    _allMarks = !_allMarks;
                    Draw();
                });
            }

            if (card.Semester)
            {
                UiFactory.Label(_body, presenter.Text("ui.notas.aviso_u"), TextSize.Note, Theme.MutedInk);
            }

            if (card.Finals)
            {
                Sounds.Play(anyRed ? Sound.RedMark : Sound.PencilTap);
            }
        }

        /// <summary>Tu curso o tu sección: cuántos son, quién les hace clases y cada compañero en una fila con su foto carnet.</summary>
        private void DrawClass(LifePresenter presenter, SchoolClassView? cls)
        {
            if (cls == null)
            {
                return;
            }

            Pieces.BigNumber(_body, cls.Name.ToUpperInvariant(), cls.Students.ToString(),
                cls.Teacher == null ? null : presenter.Text(cls.Section ? "ui.seccion.profe" : "ui.curso.profe_jefe", cls.Teacher));
            int shown = Mathf.Min(_matesShown, cls.Classmates.Count);
            for (int i = 0; i < shown; i++)
            {
                Mate(presenter, cls.Classmates[i]);
            }

            if (shown < cls.Classmates.Count)
            {
                Pieces.Row(_body, presenter.Text("ui.curso.ver_mas"), (cls.Classmates.Count - shown) + " ›", null, RowTone.Normal, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    _matesShown += MatesStep;
                    Draw();
                });
            }
            else if (cls.Left.Count > 0)
            {
                // Quienes dejaron la sección el último semestre, al final.
                Pieces.Section(_body, presenter.Text("ui.curso.se_fueron"), cls.Left.Count.ToString());
                foreach (ClassmateView mate in cls.Left)
                {
                    Mate(presenter, mate);
                }
            }
        }

        /// <summary>Un compañero: su foto carnet, su nombre, qué son y la barra de lo unidos que están. Se toca para abrir su ficha.</summary>
        private void Mate(LifePresenter presenter, ClassmateView mate)
        {
            int id = mate.Id;
            RowTone tone = LifeBarView.LevelOf(mate.Affection) == LifeBarLevel.Good ? RowTone.Good : RowTone.Normal;
            Pieces.PersonRow(_body, _photos.Of(presenter, id), false, mate.Name, mate.Bond ?? string.Empty, Mathf.Clamp01(mate.Affection / 100f), tone,
                OpenCard == null ? (UnityEngine.Events.UnityAction?)null : () =>
                {
                    Sounds.Play(Sound.PhotoClick);
                    OpenCard?.Invoke(id);
                });
        }

        /// <summary>
        /// (Forma antigua, la usa todavía Tu equipo hasta que le toque su rediseño en D15.)
        /// Una persona: su cara (con sus iniciales), su nombre, qué son (en una ficha) y lo último
        /// que vivieron juntos. Nunca barras ni números. Al tocarla se lee completo lo que vivieron.
        /// </summary>
        internal static void PersonRow(RectTransform sheet, ClassmateView mate, bool gone)
        {
            RectTransform row = HorizontalRow(sheet, mate.Name, 24);
            row.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(16, 16, 20, 20);
            Image hit = row.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            Button button = row.gameObject.AddComponent<Button>();

            RectTransform face = UiFactory.Child(row, "Cara");
            LayoutElement faceSize = face.gameObject.AddComponent<LayoutElement>();
            faceSize.minWidth = faceSize.preferredWidth = 112;
            faceSize.minHeight = faceSize.preferredHeight = 112;
            UiFactory.RoundedImage(face.gameObject, gone ? Theme.PaperFaded : Theme.ClassmateFaces[Mathf.Abs(mate.Id) % Theme.ClassmateFaces.Length]).pixelsPerUnitMultiplier = 0.5f;
            TextMeshProUGUI initials = UiFactory.Label(face, Initials(mate.Name), TextSize.Emphasis, Color.white, FontStyles.Bold);
            UiFactory.Stretch(initials.rectTransform);
            initials.alignment = TextAlignmentOptions.Center;

            RectTransform text = UiFactory.Column(row, "Nombre y recuerdo", 0, 6);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(text, mate.Name, TextSize.Emphasis, gone ? Theme.PaperMutedInk : Theme.PaperInk, FontStyles.Bold);
            TextMeshProUGUI? memory = null;
            if (!string.IsNullOrEmpty(mate.Memory))
            {
                memory = UiFactory.Label(text, mate.Memory!, TextSize.Note, Theme.PaperMutedInk);
                memory.maxVisibleLines = 1;
                memory.overflowMode = TextOverflowModes.Ellipsis;
            }

            if (mate.Bond != null)
            {
                Tag(row, mate.Bond, gone ? Theme.PaperRule : Theme.PaperOption, gone ? Theme.PaperMutedInk : Theme.PaperInk);
            }

            button.onClick.AddListener(() =>
            {
                Sounds.Play(gone ? Sound.DoorFar : Sound.PhotoClick);
                if (memory != null)
                {
                    memory.maxVisibleLines = memory.maxVisibleLines == 1 ? 99 : 1;
                }
            });
        }

        /// <summary>La malla: en qué semestre vas en grande y cada semestre en una fila, del primero al último.</summary>
        private void DrawPlan(LifePresenter presenter, StudyPlanView? plan)
        {
            if (plan == null)
            {
                return;
            }

            int current = plan.Semesters.Count;
            foreach (PlanSemesterView semester in plan.Semesters)
            {
                if (semester.State == PlanSemesterState.Current || semester.State == PlanSemesterState.Retaking)
                {
                    current = semester.Number;
                }
            }

            Pieces.BigNumber(_body, plan.Career.ToUpperInvariant(), presenter.Text("ui.malla.n_de_m", current, plan.Semesters.Count), plan.Progress);
            foreach (PlanSemesterView semester in plan.Semesters)
            {
                string state = presenter.Text(semester.State switch
                {
                    PlanSemesterState.Approved => "ui.malla.estado.aprobado",
                    PlanSemesterState.Current => "ui.malla.estado.cursando",
                    PlanSemesterState.Retaking => "ui.malla.estado.repites",
                    _ => "ui.malla.estado.falta",
                }).ToUpperInvariant();
                string courses = string.Join(" · ", semester.Courses);
                if (semester.FailedCourses.Count > 0)
                {
                    courses += "\n" + presenter.Text("ui.malla.rojos", string.Join(", ", semester.FailedCourses));
                }

                RowTone tone = semester.State == PlanSemesterState.Approved ? RowTone.Good
                    : semester.State == PlanSemesterState.Retaking ? RowTone.Bad
                    : RowTone.Normal;
                RectTransform row = Pieces.Row(_body, semester.Name, state, courses, tone);
                if (semester.State == PlanSemesterState.Current || semester.State == PlanSemesterState.Retaking)
                {
                    Pieces.MarkYours(row);
                }
                else if (semester.State == PlanSemesterState.Future)
                {
                    Pieces.Dim(row);
                }
            }
        }

        /// <summary>Una ficha chica con una palabra (el lazo, el estado de un semestre).</summary>
        internal static void Tag(RectTransform parent, string text, Color background, Color ink)
        {
            RectTransform tag = UiFactory.Child(parent, "Ficha");
            HorizontalLayoutGroup layout = tag.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(26, 26, 12, 12);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childAlignment = TextAnchor.MiddleCenter;
            UiFactory.RoundedImage(tag.gameObject, background).pixelsPerUnitMultiplier = 1.2f;
            TextMeshProUGUI label = UiFactory.Label(tag, text, TextSize.Note, ink, FontStyles.Bold);
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private static RectTransform HorizontalRow(Transform parent, string name, int spacing)
        {
            RectTransform row = UiFactory.Child(parent, name);
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return row;
        }

        /// <summary>Una raya fina entre filas.</summary>
        internal static void Line(RectTransform parent)
        {
            RectTransform line = UiFactory.Child(parent, "Raya");
            line.gameObject.AddComponent<Image>().color = Theme.PaperRule;
            LayoutElement size = line.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = 3;
        }

        /// <summary>Las iniciales de un nombre ("Camila Rojas" → "CR").</summary>
        private static string Initials(string name)
        {
            var letters = new List<char>();
            foreach (string part in name.Split(' '))
            {
                if (part.Length > 0 && letters.Count < 2)
                {
                    letters.Add(char.ToUpperInvariant(part[0]));
                }
            }

            return new string(letters.ToArray());
        }
    }
}
