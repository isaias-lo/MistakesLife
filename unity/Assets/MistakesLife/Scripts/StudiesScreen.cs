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
    /// Tus estudios con la forma nueva (D15-3b; Isaias aprobó los bocetos el 29-11-2026: "me
    /// encantó"). Tres páginas, cada una con la franja Pacífico arriba y armada con las piezas
    /// comunes (<see cref="Pieces"/>):
    /// <list type="bullet">
    /// <item>Tu libreta, de papel (D16c): el promedio, cada ramo con sus notas, el timbre de cómo cerró el año (solo
    /// con notas finales), tu asistencia y qué hacer con el ramo en rojo.</item>
    /// <item>Tu curso (o tu sección): cuántos son en número grande y cada compañero en una fila con
    /// su foto carnet, como en Tu gente. Se toca para abrir su ficha.</item>
    /// <item>Tu malla: en qué semestre vas en grande y cada semestre en una fila: aprobado en
    /// verde, el que cursas con la raya amarilla, el que repites en rojo y los que faltan apagados.</item>
    /// </list>
    /// Abajo de cada página están las puertas a las otras dos. Todo lo que dice lo da el núcleo.
    /// </summary>
    public sealed class StudiesScreen
    {
        private enum Tab
        {
            Notes,
            Class,
            Plan,
        }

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
        private int _matesShown = MatesShown;

        public StudiesScreen(Transform parent)
        {
            _parent = parent;
            _photos = new PeoplePhotos(parent);
        }

        /// <summary>La ficha completa de un compañero, en Tu gente.</summary>
        public System.Action<int>? OpenCard { get; set; }

        /// <summary>Empieza a repasar un ramo con esa persona (o sin nadie).</summary>
        public System.Action<string, StudyPartnerView>? StartStudy { get; set; }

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
            _body = UiFactory.ScrollColumn(_layer, "Hojas", 38, 26);
            ((RectTransform)_body.parent!.parent!).GetComponent<Image>().color = Color.clear;
        }

        /// <summary>Pasa a una página desde su principio (con las listas otra vez cortas).</summary>
        private void Open(Tab tab)
        {
            _tab = tab;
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
            Pieces.SoftTop(_top, title, () =>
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
        /// La libreta de papel (D16c, boceto B aprobado el 27-12-2026): el promedio grande, cada ramo con sus notas y su
        /// timbre si va en rojo, tu asistencia con la raya del mínimo y, abajo, qué hacer con el ramo que va mal.
        /// </summary>
        private void DrawNotes(LifePresenter presenter, ReportCardView? card)
        {
            if (card == null || card.Subjects.Count == 0)
            {
                UiFactory.Label(_body, presenter.Text("ui.notas.sin_notas"), TextSize.Body, Theme.MutedInk);
                return;
            }

            string when = card.Semester ? presenter.Text(card.Finals ? "ui.notas.fin_semestre" : "ui.notas.ramos_semestre")
                : card.Finals ? presenter.Text("ui.notas.fin_ano")
                : presenter.SchoolClass()?.Name ?? string.Empty;
            RectTransform book = Pieces.GradeBook(_body);
            Pieces.GradeBookHead(book, presenter.Text("ui.notas.libreta"), when, presenter.Text(card.Finals ? "ui.notas.promedio_final" : "ui.notas.promedio_va"), card.General);
            if (card.Verdict.Length > 0)
            {
                Pieces.Verdict(book, card.Verdict, card.VerdictNote, card.VerdictGood);
            }

            foreach (SubjectGradesView subject in card.Subjects)
            {
                Pieces.GradeBookRow(book, subject.Name, subject.Marks, subject.Average, subject.Failing, presenter.Text(card.Finals ? "ui.notas.rojo.palabra" : "ui.notas.rojo.timbre"));
            }

            if (card.Attendance is int attendance)
            {
                Pieces.Attendance(book, presenter.Text("ui.notas.asistencia"), attendance, card.MinAttendance, presenter.Text("ui.notas.asistencia.nota", card.MinAttendance));
            }

            if (card.Red.Count > 0)
            {
                RedCard(presenter, card);
            }

            if (card.Semester)
            {
                UiFactory.Label(_body, presenter.Text("ui.notas.aviso_u"), TextSize.Note, Theme.MutedInk);
            }

            if (card.Finals)
            {
                Sounds.Play(card.Subjects.Any(s => s.Failing) ? Sound.RedMark : Sound.PencilTap);
            }
        }

        /// <summary>El ramo que va en rojo: qué pasa si el año cierra así y dos formas de repasarlo ahora.</summary>
        private void RedCard(LifePresenter presenter, ReportCardView card)
        {
            // Si hay varios, el que se puede estudiar con preguntas.
            StudyFocusView? focus = null;
            SubjectGradesView red = card.Red[0];
            foreach (SubjectGradesView subject in card.Red)
            {
                if (subject.SubjectId != null && presenter.StudiesHome(subject.SubjectId)?.Focus is StudyFocusView found && found.SubjectId == subject.SubjectId)
                {
                    focus = found;
                    red = subject;
                    break;
                }
            }

            RectTransform box = Pieces.SoftCard(_body, "Ramo en rojo", 14);
            RectTransform why = Pieces.Line(box, "Por qué");
            HorizontalLayoutGroup whyLayout = why.GetComponent<HorizontalLayoutGroup>();
            whyLayout.spacing = 28;
            whyLayout.childAlignment = TextAnchor.MiddleLeft;
            Icons.Place(why, Icons.Action("libro"), 84f, Theme.Bad);
            RectTransform text = Pieces.Stack(why, "Texto", 6);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UiFactory.Label(text, presenter.Text("ui.notas.rojo.titulo", red.Name), TextSize.Subtitle, Theme.Ink, FontStyles.Bold);
            UiFactory.Label(text, card.RedNote, TextSize.Body, Theme.MutedInk);
            if (focus == null || StartStudy == null)
            {
                return;
            }

            if (focus.Blocked != null)
            {
                UiFactory.Label(box, focus.Blocked, TextSize.Body, Theme.MutedInk, FontStyles.Bold);
                return;
            }

            string id = focus.SubjectId;
            RectTransform buttons = Pieces.Line(box, "Repasar");
            buttons.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
            StudyPartnerView alone = focus.Partners[focus.Partners.Count - 1];
            Pieces.SoftButton(buttons, presenter.Text("ui.notas.rojo.repasar", red.Name), true, () => Study(id, alone), focus.FreeTimeCost, icon: Icons.Action("libro"));
            if (focus.Partners.Count > 1)
            {
                StudyPartnerView with = focus.Partners[0];
                Pieces.SoftButton(buttons, presenter.Text("ui.notas.rojo.con", with.Name), false, () => Study(id, with), focus.FreeTimeCost, icon: Icons.Action("manos"));
            }
        }

        /// <summary>Empieza a repasar: la libreta se cierra y, al terminar, se vuelve a la sala.</summary>
        private void Study(string subjectId, StudyPartnerView partner)
        {
            Sounds.Play(Sound.PencilTap);
            Close();
            StartStudy?.Invoke(subjectId, partner);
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
    }
}
