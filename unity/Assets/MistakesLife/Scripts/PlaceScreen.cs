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
    /// Cada sección es un lugar que se toca (D5c, bocetos BEstudios y BTrabajo, docs/diseno-juego.md).
    /// Al abrir Estudios o Trabajo, la escena 3D crece y es el menú: tu sala, tu aula o tu pega
    /// con la gente real, cada una con su nombre encima. Tocas a alguien (su figura o su nombre)
    /// y abajo sale lo que pueden hacer juntos, con lo que cuesta en tardes y lo que da; tocas
    /// tu libreta, la pizarra o tu agenda y se abre lo suyo. La lista de siempre sigue abajo,
    /// a un toque. Todo lo que dice lo da el núcleo (<see cref="LifePresenter.Place"/> y
    /// <see cref="LifePresenter.PersonCard"/>); aquí solo se dibuja.
    /// <para>
    /// Forma nueva (D15-3b; Isaias eligió el 29-11-2026 la entrada "A, sala y prueba"): la franja
    /// Pacífico arriba, la escena, y abajo, sobre el fondo de noche y con las piezas comunes
    /// (<see cref="Pieces"/>), lo que viene: la próxima prueba en un recorte y tus ramos más
    /// urgentes en filas con su barra. Al tocar a alguien, su foto carnet y lo que pueden hacer.
    /// </para>
    /// </summary>
    public sealed class PlaceScreen
    {
        /// <summary>Alto de la hoja de abajo sin nadie elegido, y con alguien elegido.</summary>
        private const float IdleSheet = 520f;
        private const float PersonSheet = 1040f;

        /// <summary>Alto de la hoja de Estudios sin nadie elegido: caben la prueba que viene y dos ramos.</summary>
        private const float StudySheet = 900f;

        /// <summary>Alto de la hoja de la pega sin nadie elegido: caben cómo te ve tu jefa, la tarea que viene y las puertas.</summary>
        private const float WorkSheet = 1000f;

        /// <summary>Cuántos ramos se ven en la entrada de Estudios (los más urgentes).</summary>
        private const int UrgentSubjects = 2;

        private readonly Transform _parent;
        private readonly HomeScene _home;
        private RectTransform? _layer;
        private readonly PeoplePhotos _photos;
        private RectTransform _top = null!;
        private TextMeshProUGUI _hint = null!;
        private RectTransform _hole = null!;
        private RectTransform _tags = null!;
        private LayoutElement _sheetSize = null!;
        private RectTransform _body = null!;
        private PlaceTags _follow = null!;

        private LifePresenter? _presenter;
        private string _group = "estudios";
        private PlaceView? _place;
        private int? _selected;
        private SceneView _previousView;
        private RectTransform? _previousFocus;

        public PlaceScreen(Transform parent, HomeScene home)
        {
            _parent = parent;
            _home = home;
            _photos = new PeoplePhotos(parent);
        }

        /// <summary>Se hizo algo con el tiempo parado: la vida se vuelve a dibujar.</summary>
        public System.Action? Changed { get; set; }

        /// <summary>Se pidió un momento (pedir un aumento, proponer algo): se cierra el lugar para decidirlo en su carta.</summary>
        public System.Action? Requested { get; set; }

        /// <summary>Se abrió o se cerró el lugar (la vida esconde o muestra su hoja).</summary>
        public System.Action<bool>? Toggled { get; set; }

        /// <summary>La lista de siempre del grupo (el curso o el equipo).</summary>
        public System.Action<string>? OpenList { get; set; }

        /// <summary>Tu libreta de notas.</summary>
        public System.Action? OpenNotebook { get; set; }

        /// <summary>Tus ramos con preguntas (estudiar de verdad, D5a).</summary>
        public System.Action? OpenStudy { get; set; }

        /// <summary>Tu agenda de la pega, con las tareas del mes.</summary>
        public System.Action? OpenAgenda { get; set; }

        /// <summary>Lo demás que puedes hacer en el grupo con el tiempo parado (D3).</summary>
        public System.Action<string>? OpenOthers { get; set; }

        /// <summary>Abre una página de tu pega: tu equipo, la agenda o lo que decides (ver <see cref="TeamScreen"/>).</summary>
        public System.Action<int>? OpenTeam { get; set; }

        /// <summary>La ficha completa de una persona, en Tu gente.</summary>
        public System.Action<int>? OpenCard { get; set; }

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        /// <summary>Si ese grupo tiene un lugar que se toca ahora.</summary>
        public static bool Has(LifePresenter presenter, string group) => presenter.Place(group) != null;

        /// <summary>Abre el lugar de un grupo ("estudios" o "trabajo").</summary>
        public void Show(LifePresenter presenter, string group)
        {
            PlaceView? place = presenter.Place(group);
            if (place == null)
            {
                return;
            }

            Ensure();
            _presenter = presenter;
            _group = group;
            _selected = null;
            if (!IsOpen)
            {
                _previousView = _home.View;
                _previousFocus = _home.Focus;
            }

            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            _home.Focus = _hole;
            _home.View = SceneView.Place;
            Toggled?.Invoke(true);
            Draw(place, null);
            Sounds.Play(Sound.PageTurn);
        }

        /// <summary>Cierra el lugar y la escena vuelve a lo que se veía antes.</summary>
        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            _layer!.gameObject.SetActive(false);
            _photos.Clear();
            _home.Focus = _previousFocus;
            _home.View = _previousView;
            Toggled?.Invoke(false);
        }

        /// <summary>Vuelve a dibujar el lugar (después de hacer algo, o si la vida cambió debajo).</summary>
        public void Redraw()
        {
            if (!IsOpen || _presenter == null)
            {
                return;
            }

            PlaceView? place = _presenter.Place(_group);
            if (place == null)
            {
                Close();
                return;
            }

            Draw(place, null);
        }

        private void Ensure()
        {
            if (_layer != null)
            {
                return;
            }

            _layer = UiFactory.Overlay(_parent, "Lugar", Color.clear);
            VerticalLayoutGroup page = _layer.gameObject.AddComponent<VerticalLayoutGroup>();
            page.childControlWidth = true;
            page.childControlHeight = true;
            page.childForceExpandWidth = true;
            page.childForceExpandHeight = false;

            // Arriba: la franja Pacífico con Volver y el nombre del lugar.
            _top = UiFactory.Column(_layer, "Arriba", 0, 0);

            // El hueco: la escena se ve aquí; tocar sin arrastrar elige lo que está ahí, arrastrar gira.
            _hole = UiFactory.Child(_layer, "Hueco del lugar");
            LayoutElement hole = _hole.gameObject.AddComponent<LayoutElement>();
            hole.flexibleHeight = 1;
            hole.minHeight = 600;
            OrbitPad pad = OrbitPad.AddTo(_hole, _home);
            pad.Tapped = Tapped;

            RectTransform hintRow = UiFactory.Child(_hole, "Ayuda");
            // Abajo del hueco: arriba se montaba sobre los nombres de la gente.
            hintRow.anchorMin = new Vector2(0.5f, 0f);
            hintRow.anchorMax = new Vector2(0.5f, 0f);
            hintRow.pivot = new Vector2(0.5f, 0f);
            hintRow.anchoredPosition = new Vector2(0f, 24f);
            UiFactory.RoundedImage(hintRow.gameObject, Theme.OverSceneHint).raycastTarget = false;
            HorizontalLayoutGroup hintLayout = hintRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hintLayout.padding = new RectOffset(28, 28, 12, 12);
            hintLayout.childControlWidth = true;
            hintLayout.childControlHeight = true;
            hintRow.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            hintRow.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _hint = UiFactory.Label(hintRow, string.Empty, TextSize.Note, Theme.Ink, FontStyles.Bold);
            _hint.textWrappingMode = TextWrappingModes.NoWrap;

            // Los nombres van encima de la escena y la siguen cuando se gira.
            _tags = UiFactory.Child(_hole, "Nombres");
            UiFactory.Stretch(_tags);
            // Los nombres solo se ven dentro del hueco: no se montan sobre la barra de arriba ni la hoja.
            _tags.gameObject.AddComponent<RectMask2D>();
            _follow = _layer.gameObject.AddComponent<PlaceTags>();
            _follow.Home = _home;

            // Abajo, sobre el fondo de noche: lo que viene y lo que se puede hacer con lo que tocaste.
            RectTransform sheet = UiFactory.Column(_layer, "Hoja del lugar", 0, 0, Theme.Background);
            _sheetSize = sheet.gameObject.AddComponent<LayoutElement>();
            _sheetSize.preferredHeight = IdleSheet;
            _body = UiFactory.ScrollColumn(sheet, "Lo que tocaste", 48, 20);
            ((RectTransform)_body.parent!.parent!).GetComponent<Image>().color = Color.clear;
        }

        private void Draw(PlaceView place, ActionResultView? result)
        {
            LifePresenter presenter = _presenter!;
            _place = place;
            _home.ShowPlace(place);
            _photos.Trim();
            UiFactory.Clear(_top);
            Pieces.TopBar(_top, place.Title, () =>
            {
                Sounds.Play(Sound.WoodKnock);
                Close();
            });
            _hint.text = place.Hint;
            DrawTags(place);

            UiFactory.Clear(_body);
            _body.anchoredPosition = Vector2.zero;
            PersonCardView? card = _selected.HasValue ? presenter.PersonCard(_selected.Value) : null;
            if (card == null)
            {
                _selected = null;
                _sheetSize.preferredHeight = _group == "estudios" && presenter.StudySubjects().Count > 0 ? StudySheet
                    : _group == "trabajo" && presenter.Team() != null ? WorkSheet
                    : IdleSheet;
                DrawIdle(place);
            }
            else
            {
                _sheetSize.preferredHeight = PersonSheet;
                DrawPerson(place, card, result);
            }
        }

        /// <summary>Un nombre sobre cada persona y una etiqueta sobre cada cosa; se tocan igual que la figura.</summary>
        private void DrawTags(PlaceView place)
        {
            UiFactory.Clear(_tags);
            var follow = new List<(string Id, RectTransform Tag)>();
            void Add(PlacePersonView person)
            {
                bool chosen = _selected == person.Id;
                int id = person.Id;
                follow.Add((PlaceBuilder.PersonPrefix + person.Id, Tag(person.Tag, chosen ? Theme.Accent : Theme.Paper, Theme.PaperInk, () => Select(id))));
            }

            if (place.Lead != null)
            {
                Add(place.Lead);
            }

            foreach (PlacePersonView person in place.People)
            {
                Add(person);
            }

            foreach (PlaceThingView thing in place.Things)
            {
                string id = thing.Id;
                follow.Add((thing.Id, Tag(thing.Label, Theme.OverSceneHint, Theme.Ink, () => Touch(id))));
            }

            _follow.Follow(follow);
        }

        /// <summary>Una etiqueta redonda que se puede tocar (el nombre de alguien o una cosa).</summary>
        private RectTransform Tag(string text, Color back, Color ink, UnityEngine.Events.UnityAction onTap)
        {
            RectTransform tag = UiFactory.Child(_tags, text);
            tag.anchorMin = tag.anchorMax = new Vector2(0.5f, 0.5f);
            tag.pivot = new Vector2(0.5f, 0f);
            Image image = UiFactory.RoundedImage(tag.gameObject, back);
            Button button = tag.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onTap);
            HorizontalLayoutGroup layout = tag.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(20, 20, 8, 8);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            ContentSizeFitter fit = tag.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            TextMeshProUGUI label = UiFactory.Label(tag, text, TextSize.Note, ink, FontStyles.Bold);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return tag;
        }

        /// <summary>Se tocó la escena: una persona abre lo suyo; una cosa, su pantalla.</summary>
        private void Tapped(Vector2 screenPoint)
        {
            string? id = _home.Pick(screenPoint);
            if (id == null)
            {
                return;
            }

            if (id.StartsWith(PlaceBuilder.PersonPrefix, System.StringComparison.Ordinal)
                && int.TryParse(id.Substring(PlaceBuilder.PersonPrefix.Length), out int person))
            {
                Select(person);
            }
            else
            {
                Touch(id);
            }
        }

        /// <summary>Elige a alguien como si se hubiera tocado (para las capturas).</summary>
        public void SelectForCapture(int personId) => Select(personId);

        private void Select(int personId)
        {
            Sounds.Play(Sound.PhotoClick);
            _selected = personId;
            Draw(_presenter!.Place(_group) ?? _place!, null);
        }

        private void Touch(string thingId)
        {
            if (_place == null || !HasThing(_place, thingId))
            {
                return;
            }

            Sounds.Play(Sound.PageTurn);
            switch (thingId)
            {
                case PlaceView.Notebook:
                    OpenNotebook?.Invoke();
                    break;
                case PlaceView.Board:
                    OpenStudy?.Invoke();
                    break;
                case PlaceView.Agenda:
                    OpenAgenda?.Invoke();
                    break;
            }
        }

        private static bool HasThing(PlaceView place, string id)
        {
            foreach (PlaceThingView thing in place.Things)
            {
                if (thing.Id == id)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Sin nadie elegido. En Estudios: la próxima prueba en un recorte y tus ramos más urgentes
        /// en filas con su barra. Después, las puertas a lo demás (libreta, la lista, otras cosas).
        /// </summary>
        private void DrawIdle(PlaceView place)
        {
            LifePresenter presenter = _presenter!;
            if (place.Icon != null && place.IconLabel != null)
            {
                // El ícono de tu pega o tu carrera, el mismo de Vacante y Laburo (D15-3g).
                Pieces.IconLine(_body, place.Icon, place.IconLabel);
            }

            if (_group == "trabajo" && presenter.Team() is TeamView team)
            {
                DrawWork(team);
                return;
            }

            IReadOnlyList<StudySubjectView> subjects = _group == "estudios" ? presenter.StudySubjects() : (IReadOnlyList<StudySubjectView>)new List<StudySubjectView>();
            if (subjects.Count > 0)
            {
                IReadOnlyList<StudySubjectView> urgent = presenter.UrgentStudySubjects(UrgentSubjects);
                if (urgent.Count > 0 && urgent[0].Upcoming != null)
                {
                    StudySubjectView test = urgent[0];
                    Pieces.Clipping(_body, test.Upcoming!.ToUpperInvariant(), presenter.Text("ui.lugar.prueba_recorte", test.Name, test.Topic, test.MasteryLabel), () => Door(() => OpenStudy?.Invoke()));
                }

                Pieces.Section(_body, presenter.Text("ui.lugar.ramos"), presenter.FreeTime()?.Label);
                foreach (StudySubjectView subject in urgent)
                {
                    RowTone tone = subject.Level == LifeBarLevel.Good ? RowTone.Good : subject.Level == LifeBarLevel.Middle ? RowTone.Normal : RowTone.Bad;
                    Pieces.MeterRow(_body, subject.Name, subject.Average, subject.Topic, subject.MasteryLabel, subject.Mastery / 100f, tone, () => Door(() => OpenStudy?.Invoke()));
                }

                AddRow(presenter.Text("ui.lugar.ver_ramos_todos", subjects.Count), () => OpenStudy?.Invoke());
            }
            else
            {
                Pieces.Section(_body, place.Hint, presenter.FreeTime()?.Label);
            }

            if (HasThing(place, PlaceView.Notebook))
            {
                AddRow(presenter.Text("ui.lugar.libreta"), () => OpenNotebook?.Invoke());
            }

            string group = _group;
            AddRow(presenter.Text("ui.lugar.ver_lista." + _group), () => OpenList?.Invoke(group));
            if (presenter.FreeTime() != null && presenter.Actions(_group).Count > 0)
            {
                AddRow(presenter.Text("ui.lugar.mas_acciones"), () => OpenOthers?.Invoke(group));
            }
        }

        /// <summary>
        /// La entrada a tu pega (D15-3c, opción A): cómo te ve tu jefa en grande con su frase y su
        /// barra, la tarea que viene en un recorte (al tocarlo, la agenda) y tres puertas: tu
        /// equipo, la agenda del mes y lo que decides.
        /// </summary>
        private void DrawWork(TeamView team)
        {
            LifePresenter presenter = _presenter!;
            if (team.BossView is int view)
            {
                LifeBarLevel level = LifeBarView.LevelOf(view);
                RowTone tone = level == LifeBarLevel.Good ? RowTone.Good : level == LifeBarLevel.Low ? RowTone.Bad : RowTone.Normal;
                string who = team.Boss == null ? string.Empty : " · " + team.Boss.Name.Split(' ')[0];
                Pieces.BigNumber(_body, (team.BossTitle ?? string.Empty).ToUpperInvariant() + who.ToUpperInvariant(), view.ToString(), team.BossPhrase);
                Pieces.Meter(_body, view / 100f, tone);
            }

            WorkTaskView? next = team.Tasks.FirstOrDefault(t => !t.Done && !t.Late) ?? team.Tasks.FirstOrDefault(t => !t.Done);
            if (next != null)
            {
                Pieces.Clipping(_body, presenter.Text("ui.pega.tarea_recorte", next.Due).ToUpperInvariant(), next.Text + " · " + next.State,
                    () => Door(() => OpenTeam?.Invoke(TeamScreen.AgendaPage)));
            }

            Pieces.Section(_body, presenter.Text("ui.lugar.tu_pega"), presenter.FreeTime()?.Label);
            AddRow(presenter.Text("ui.pega.titulo"), TeamScreen.People(team).ToString(), () => OpenTeam?.Invoke(TeamScreen.TeamPage));
            if (team.Tasks.Count > 0)
            {
                AddRow(presenter.Text("ui.pega.agenda"), TeamScreen.AgendaWord(presenter, team), () => OpenTeam?.Invoke(TeamScreen.AgendaPage));
            }

            if (team.Actions.Count > 0 || team.Status != null)
            {
                AddRow(presenter.Text("ui.pega.decides"), team.Actions.Count > 0 ? team.Actions.Count.ToString() : null, () => OpenTeam?.Invoke(TeamScreen.DecisionsPage));
            }

            if (presenter.FreeTime() != null && presenter.Actions(_group).Count > 0)
            {
                string group = _group;
                AddRow(presenter.Text("ui.lugar.mas_acciones"), () => OpenOthers?.Invoke(group));
            }
        }

        /// <summary>
        /// Con alguien elegido: su foto carnet, quién es y la barra; lo que recién hicieron (si
        /// vienes de hacer algo); lo que pueden hacer juntos, cada cosa con su costo en tardes y
        /// lo que da; lo que le puedes pedir y, si es tu jefa, lo de la pega. Al final, su ficha.
        /// </summary>
        private void DrawPerson(PlaceView place, PersonCardView card, ActionResultView? result)
        {
            LifePresenter presenter = _presenter!;
            PersonRowView person = card.Person;
            PlacePersonView? who = Find(place, person.Id);
            string role = who?.Role ?? person.Relation;
            RowTone tone = person.Closeness == 0 ? RowTone.Normal
                : person.Level == LifeBarLevel.Good ? RowTone.Good
                : person.Level == LifeBarLevel.Middle ? RowTone.Normal
                : RowTone.Bad;
            Pieces.PersonHead(_body, _photos.Of(presenter, person.Id), false, person.Name,
                card.Subtitle.StartsWith(role, System.StringComparison.OrdinalIgnoreCase) ? card.Subtitle : role + " · " + card.Subtitle,
                Capitalized(person.Feeling), person.Closeness / 100f, tone, person.Icon);

            if (result != null)
            {
                Pieces.Clipping(_body, presenter.Text("ui.accion.cuando", result.DateLabel) + " · " + result.Title, result.Text);
                Pieces.Changes(_body, result.Changes.Select(c => (c.Label, c.IsGood)));
                if (result.TiredNote != null)
                {
                    UiFactory.Label(_body, result.TiredNote, TextSize.Note, Theme.YoursInk);
                }
            }

            Pieces.Section(_body, presenter.Text("ui.lugar.hacer"), presenter.FreeTime()?.Label);
            bool any = false;
            int personId = person.Id;
            foreach (DoableActionView action in card.Actions)
            {
                any = true;
                string id = action.Id;
                int? withId = action.PersonId;
                Pieces.ActionRow(_body, action.Title, action.Cost, action.Why.Length > 0 ? action.Why : null, action.Gives.Select(g => (g.Label, g.IsGood)), action.CanAfford, () =>
                {
                    ActionResultView done = _presenter!.DoAction(id, withId);
                    Sounds.Play(Sound.PencilTap);
                    Changed?.Invoke();
                    PlaceView? fresh = _presenter.Place(_group);
                    if (fresh == null)
                    {
                        Close();
                        return;
                    }

                    Draw(fresh, done);
                }, action.FreeTimeCost);
            }

            foreach (ActionView request in card.Requests)
            {
                any = true;
                string eventId = request.EventId;
                AddRow(request.Label, () =>
                {
                    if (presenter.Session.Request(eventId, personId))
                    {
                        Close();
                        Requested?.Invoke();
                    }
                });
            }

            if (who != null && who.Lead)
            {
                foreach (ActionView ask in place.LeadActions)
                {
                    any = true;
                    string eventId = ask.EventId;
                    AddRow(ask.Label, () =>
                    {
                        if (presenter.Session.Request(eventId))
                        {
                            Close();
                            Requested?.Invoke();
                        }
                    });
                }
            }

            if (!any)
            {
                UiFactory.Label(_body, presenter.Text("ui.lugar.nada"), TextSize.Body, Theme.MutedInk);
            }

            AddRow(presenter.Text("ui.lugar.ficha"), () => OpenCard?.Invoke(personId));
        }

        /// <summary>Una fila que lleva a otra parte, con su flecha.</summary>
        private void AddRow(string text, System.Action onTap) => AddRow(text, null, onTap);

        /// <summary>Una fila que lleva a otra parte, con lo que hay ahí (un número, una palabra) y su flecha.</summary>
        private void AddRow(string text, string? value, System.Action onTap)
        {
            Pieces.Row(_body, text, value == null ? "›" : value + " ›", null, RowTone.Normal, () => Door(onTap));
        }

        private static void Door(System.Action onTap)
        {
            Sounds.Play(Sound.PencilTap);
            onTap();
        }

        private static PlacePersonView? Find(PlaceView place, int id)
        {
            if (place.Lead != null && place.Lead.Id == id)
            {
                return place.Lead;
            }

            foreach (PlacePersonView person in place.People)
            {
                if (person.Id == id)
                {
                    return person;
                }
            }

            return null;
        }

        private static string Capitalized(string text) =>
            text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);
    }
}
