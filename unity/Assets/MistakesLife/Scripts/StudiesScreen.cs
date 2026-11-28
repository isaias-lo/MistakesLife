#nullable enable

using System.Collections.Generic;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Tus estudios (docs/archivo/diseno-app.md, versión 4): la libreta de notas, tu curso (o tu sección en
    /// la U) y, si estudias una carrera, tu malla. Arriba una franja de color con el título y las
    /// pestañas; abajo, en tarjetas de papel derechas, lo que da el núcleo, tal cual:
    /// <list type="bullet">
    /// <item>Notas: cada ramo con su nota final en una ficha (roja bajo la nota de aprobar).</item>
    /// <item>Curso: cada compañero con su cara, su nombre, qué son y lo último que vivieron juntos.</item>
    /// <item>Malla: los semestres aprobados en verde, el que cursas con borde amarillo, el que repites en rojo.</item>
    /// </list>
    /// Cada acción suena (<see cref="Sounds"/>). Regla: aquí no se decide nada.
    /// </summary>
    public sealed class StudiesScreen
    {
        private enum Tab
        {
            Notes,
            Class,
            Plan,
        }

        private readonly Transform _parent;
        private RectTransform? _layer;
        private Image _band = null!;
        private TextMeshProUGUI _title = null!;
        private TextMeshProUGUI _subtitle = null!;
        private RectTransform _tabs = null!;
        private RectTransform _body = null!;
        private TextMeshProUGUI _closeLabel = null!;
        private LifePresenter? _presenter;
        private Tab _tab;

        public StudiesScreen(Transform parent)
        {
            _parent = parent;
        }

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        /// <summary>Si hay algo que mostrar: notas, un curso o una carrera.</summary>
        public static bool HasStudies(LifePresenter presenter) =>
            presenter.ReportCard() != null || presenter.SchoolClass() != null || presenter.StudyPlan() != null;

        public void Show(LifePresenter presenter)
        {
            Show(presenter, presenter.ReportCard() != null ? 0 : presenter.SchoolClass() != null ? 1 : 2);
        }

        /// <summary>Abre en una hoja: 0 las notas, 1 el curso o la sección, 2 la malla.</summary>
        public void Show(LifePresenter presenter, int page)
        {
            Ensure();
            _presenter = presenter;
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            _tab = page <= 0 ? Tab.Notes : page == 1 ? Tab.Class : Tab.Plan;
            Draw();
            Sounds.Play(Sound.PageTurn);
        }

        public void Close()
        {
            if (_layer != null)
            {
                _layer.gameObject.SetActive(false);
            }
        }

        /// <summary>Arma una sola vez: fondo noche, la franja con título y pestañas, la lista con scroll y el botón amarillo.</summary>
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

            RectTransform band = UiFactory.Child(_layer, "Franja");
            _band = band.gameObject.AddComponent<Image>();
            VerticalLayoutGroup bandLayout = band.gameObject.AddComponent<VerticalLayoutGroup>();
            bandLayout.padding = new RectOffset(56, 56, 56, 40);
            bandLayout.spacing = 12;
            bandLayout.childControlWidth = true;
            bandLayout.childControlHeight = true;
            bandLayout.childForceExpandWidth = true;
            bandLayout.childForceExpandHeight = false;
            _title = UiFactory.Label(band, string.Empty, TextSize.ScreenTitle, Theme.Ink, FontStyles.Normal, Face.Title);
            _subtitle = UiFactory.Label(band, string.Empty, TextSize.Body, Theme.MutedInk);
            _tabs = UiFactory.Child(band, "Pestanas");
            HorizontalLayoutGroup tabs = _tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
            tabs.spacing = 16;
            tabs.padding = new RectOffset(0, 0, 20, 0);
            tabs.childControlWidth = true;
            tabs.childControlHeight = true;
            tabs.childForceExpandWidth = false;
            tabs.childForceExpandHeight = false;

            _body = UiFactory.ScrollColumn(_layer, "Hojas", 40, 28);
            ((RectTransform)_body.parent!.parent!).GetComponent<Image>().color = Color.clear;

            RectTransform footer = UiFactory.Column(_layer, "Abajo", 40, 0);
            footer.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(40, 40, 8, 40);
            Button close = UiFactory.MakeButton(footer, string.Empty, Theme.Accent, Theme.AccentText, () =>
            {
                Sounds.Play(Sound.WoodKnock);
                Close();
            });
            close.GetComponent<LayoutElement>().minHeight = 156;
            _closeLabel = close.GetComponentInChildren<TextMeshProUGUI>();
        }

        private void Draw()
        {
            LifePresenter presenter = _presenter!;
            _closeLabel.text = presenter.Text("ui.boton.cerrar");
            UiFactory.Clear(_body);
            _body.anchoredPosition = Vector2.zero;
            DrawTabs(presenter);
            switch (_tab)
            {
                case Tab.Notes:
                    DrawNotes(presenter, presenter.ReportCard());
                    break;
                case Tab.Class:
                    DrawClass(presenter, presenter.SchoolClass());
                    break;
                default:
                    DrawPlan(presenter, presenter.StudyPlan());
                    break;
            }
        }

        /// <summary>Las pestañas que tienen algo: notas, curso (o sección) y malla.</summary>
        private void DrawTabs(LifePresenter presenter)
        {
            UiFactory.Clear(_tabs);
            SchoolClassView? cls = presenter.SchoolClass();
            bool university = presenter.StudyPlan() != null;
            if (presenter.ReportCard() != null)
            {
                TabButton(presenter.Text("ui.estudios.pestana.notas"), Tab.Notes);
            }

            if (cls != null)
            {
                TabButton(presenter.Text(cls.Section ? "ui.estudios.pestana.seccion" : "ui.estudios.pestana.curso"), Tab.Class);
            }

            if (university)
            {
                TabButton(presenter.Text("ui.estudios.pestana.malla"), Tab.Plan);
            }

            _band.color = _tab == Tab.Class ? Theme.ClassBand : university ? Theme.UniversityBand : Theme.SchoolBand;
        }

        private void TabButton(string text, Tab tab)
        {
            bool selected = _tab == tab;
            Button button = UiFactory.MakeButton(_tabs, text, selected ? Theme.Paper : Theme.TabIdle, selected ? Theme.PaperInk : Theme.Ink, () =>
            {
                if (_tab != tab)
                {
                    _tab = tab;
                    Draw();
                    Sounds.Play(Sound.PageTurn);
                }
            }, TextSize.Body, 104, 30);
            button.GetComponent<LayoutElement>().minWidth = 200;
        }

        /// <summary>La libreta: una tarjeta de papel con cada ramo y su nota final en una ficha.</summary>
        private void DrawNotes(LifePresenter presenter, ReportCardView? card)
        {
            _title.text = presenter.Text("ui.notas.titulo");
            if (card == null)
            {
                _subtitle.text = presenter.Text("ui.notas.sin_notas");
                return;
            }

            _subtitle.text = presenter.Text(card.Semester
                ? (card.Finals ? "ui.notas.fin_semestre" : "ui.notas.ramos_semestre")
                : (card.Finals ? "ui.notas.fin_ano" : "ui.notas.titulo"));

            RectTransform sheet = UiFactory.Column(_body, "Libreta", 36, 0, Theme.Paper);
            bool anyRed = false;
            for (int i = 0; i < card.Subjects.Count; i++)
            {
                SubjectGradesView subject = card.Subjects[i];
                anyRed |= subject.Failing;
                if (i > 0)
                {
                    Line(sheet);
                }

                SubjectRow(sheet, subject);
            }

            if (card.Subjects.Count == 0)
            {
                UiFactory.Label(sheet, presenter.Text("ui.notas.sin_notas"), TextSize.Body, Theme.PaperMutedInk);
            }

            if (card.General != null)
            {
                Line(sheet);
                UiFactory.Label(sheet, presenter.Text("ui.notas.promedio", card.General), TextSize.Title, Theme.PaperInk, FontStyles.Normal, Face.Title)
                    .margin = new Vector4(0f, 24f, 0f, 8f);
            }

            if (card.Semester)
            {
                RectTransform note = UiFactory.Column(sheet, "Aviso", 28, 0, Theme.BadTint);
                UiFactory.Label(note, presenter.Text("ui.notas.aviso_u"), TextSize.Note, Theme.BadPaperInk);
            }

            if (card.Finals && card.Subjects.Count > 0)
            {
                Sounds.Play(anyRed ? Sound.RedMark : Sound.PencilTap);
            }
        }

        /// <summary>Un ramo: su nombre (y sus notas del año, si hay) a la izquierda y la nota final en una ficha.</summary>
        private static void SubjectRow(RectTransform sheet, SubjectGradesView subject)
        {
            RectTransform row = HorizontalRow(sheet, "Ramo", 20);
            if (subject.Failing)
            {
                UiFactory.RoundedImage(row.gameObject, Theme.BadTint).pixelsPerUnitMultiplier = 2f;
            }

            row.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(16, 16, 22, 22);
            RectTransform text = UiFactory.Column(row, "Nombre", 0, 4);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(text, subject.Name, TextSize.Emphasis, Theme.PaperInk, FontStyles.Bold);
            if (subject.Marks.Count > 0)
            {
                UiFactory.Label(text, string.Join("   ", subject.Marks), TextSize.Note, Theme.PaperMutedInk, FontStyles.Normal, Face.Mono);
            }

            if (subject.Average.Length == 0)
            {
                return;
            }

            RectTransform chip = UiFactory.Child(row, "Ficha");
            LayoutElement size = chip.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = 150;
            size.minHeight = size.preferredHeight = 92;
            UiFactory.RoundedImage(chip.gameObject, subject.Failing ? Theme.FailRed : Theme.MarkChip).pixelsPerUnitMultiplier = 1.6f;
            TextMeshProUGUI mark = UiFactory.Label(chip, subject.Average, TextSize.Subtitle, subject.Failing ? Color.white : Theme.PaperInk, FontStyles.Bold, Face.Title);
            UiFactory.Stretch(mark.rectTransform);
            mark.alignment = TextAlignmentOptions.Center;
        }

        /// <summary>Tu curso o tu sección: el profe arriba y cada compañero en una fila con su cara.</summary>
        private void DrawClass(LifePresenter presenter, SchoolClassView? cls)
        {
            if (cls == null)
            {
                _title.text = string.Empty;
                _subtitle.text = string.Empty;
                return;
            }

            _title.text = cls.Name;
            _subtitle.text = cls.Teacher == null ? string.Empty : presenter.Text(cls.Section ? "ui.seccion.profe" : "ui.curso.profe_jefe", cls.Teacher);
            RectTransform sheet = UiFactory.Column(_body, "Curso", 28, 0, Theme.Paper);
            UiFactory.Label(sheet, presenter.Text(cls.Section ? "ui.seccion.titulo" : "ui.curso.titulo", cls.Name, cls.Students), TextSize.Note, Theme.PaperMutedInk)
                .margin = new Vector4(16f, 8f, 16f, 16f);
            foreach (ClassmateView mate in cls.Classmates)
            {
                Line(sheet);
                PersonRow(sheet, mate, false);
            }

            // Quienes dejaron la sección el último semestre, al final y en gris.
            foreach (ClassmateView mate in cls.Left)
            {
                Line(sheet);
                PersonRow(sheet, mate, true);
            }
        }

        /// <summary>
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

        /// <summary>La malla: cada semestre en una tarjeta, del primero al último.</summary>
        private void DrawPlan(LifePresenter presenter, StudyPlanView? plan)
        {
            _title.text = presenter.Text("ui.malla.titulo");
            if (plan == null)
            {
                _subtitle.text = string.Empty;
                return;
            }

            _subtitle.text = plan.Career + "\n" + plan.Progress;
            foreach (PlanSemesterView semester in plan.Semesters)
            {
                SemesterCard(presenter, semester);
            }
        }

        /// <summary>
        /// Un semestre: aprobado en verde, el que cursas en papel con borde amarillo, el que repites
        /// en rojo suave (con los ramos que quedaron rojos) y los que faltan apagados, sin rellenar.
        /// </summary>
        private void SemesterCard(LifePresenter presenter, PlanSemesterView semester)
        {
            Color background = semester.State switch
            {
                PlanSemesterState.Approved => Theme.GoodTint,
                PlanSemesterState.Retaking => Theme.BadTint,
                PlanSemesterState.Current => Theme.Paper,
                _ => Color.clear,
            };
            bool future = semester.State == PlanSemesterState.Future;
            Color ink = future ? Theme.MutedInk : Theme.PaperInk;
            RectTransform card = UiFactory.Column(_body, semester.Name, 32, 10, background);
            if (semester.State == PlanSemesterState.Current)
            {
                Outline border = card.gameObject.AddComponent<Outline>();
                border.effectColor = Theme.Accent;
                border.effectDistance = new Vector2(5f, -5f);
            }
            else if (future)
            {
                // Lo que falta: sin rellenar, solo el borde.
                Outline border = card.gameObject.AddComponent<Outline>();
                border.effectColor = new Color(Theme.MutedInk.r, Theme.MutedInk.g, Theme.MutedInk.b, 0.45f);
                border.effectDistance = new Vector2(3f, -3f);
                border.useGraphicAlpha = false;
            }

            RectTransform top = HorizontalRow(card, "Semestre", 16);
            TextMeshProUGUI name = UiFactory.Label(top, semester.Name, TextSize.Subtitle, ink, FontStyles.Normal, Face.Title);
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            switch (semester.State)
            {
                case PlanSemesterState.Approved:
                    Tag(top, presenter.Text("ui.malla.aprobado"), Theme.PassGreen, Color.white);
                    break;
                case PlanSemesterState.Current:
                    Tag(top, presenter.Text("ui.malla.cursando"), Theme.Accent, Theme.AccentText);
                    break;
                case PlanSemesterState.Retaking:
                    Tag(top, presenter.Text("ui.malla.repites"), Theme.FailRed, Color.white);
                    break;
            }

            UiFactory.Label(card, string.Join(" · ", semester.Courses), TextSize.Note, future ? Theme.MutedInk : Theme.PaperMutedInk);
            if (semester.FailedCourses.Count > 0)
            {
                UiFactory.Label(card, presenter.Text("ui.malla.rojos", string.Join(", ", semester.FailedCourses)), TextSize.Note, Theme.BadPaperInk, FontStyles.Bold);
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
