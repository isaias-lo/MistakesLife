#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Tu gente en una sola pantalla (D16c, boceto A aprobado por Isaias el 27-12-2026): las caras arriba como estados,
    /// quién te necesita, adónde salir (con la foto 3D del lugar) y tu familia. Tocar a alguien o un lugar abre su
    /// ventanita (PeopleScreen.Sheet). Detrás quedan "Toda tu gente", una cuadrícula de caras con filtros, y la ficha
    /// completa de cada persona, con su expediente y lo vivido.
    /// Todo lo que dice lo da el núcleo (<see cref="LifePresenter.PeopleHome"/>, <see cref="LifePresenter.PersonSheet"/>
    /// y <see cref="LifePresenter.PersonCard"/>); las fotos, <see cref="PeoplePhotos"/> y <see cref="YearPhotos"/>.
    /// </summary>
    public sealed partial class PeopleScreen
    {
        /// <summary>Cuántas caras por fila en "Toda tu gente".</summary>
        private const int GridColumns = 4;

        /// <summary>De a cuántas caras se muestra "Toda tu gente".</summary>
        private const int GridStep = 24;

        /// <summary>Cuántos de tu familia salen en la pantalla que resume; el resto, en el árbol.</summary>
        private const int FamilyShown = 4;

        /// <summary>Medidas de las fotos de los lugares (dan para la tarjeta chica y para la ventanita).</summary>
        private const int PlaceWidth = 960;
        private const int PlaceHeight = 640;

        private readonly Transform _parent;
        private readonly PeoplePhotos _photos;
        private RectTransform? _layer;
        private RectTransform _top = null!;
        private RectTransform _body = null!;
        private LifePresenter? _presenter;
        private int _gridShown = GridStep;
        private int _filter;
        private YearPhotos? _placePhotos;

        /// <summary>Vuelve a dibujar la página en que estás (después de hacer algo).</summary>
        private System.Action _page = () => { };

        /// <summary>La página desde la que se abrió la ficha, para que Volver regrese ahí.</summary>
        private System.Action? _backFromCard;

        /// <summary>Tu familia (familias F4b): la foto, el árbol y tus papeles de familia.</summary>
        private FamilyScreen? _family;

        public PeopleScreen(Transform parent)
        {
            _parent = parent;
            _photos = new PeoplePhotos(parent);
        }

        /// <summary>Se llama después de hacer algo o pedir un momento, para que la vida se vuelva a dibujar.</summary>
        public System.Action? Changed { get; set; }

        /// <summary>Abre Mensajito en la conversación con esa persona.</summary>
        public System.Action<int>? OpenChat { get; set; }

        /// <summary>Abre "Tu tiempo libre" (al tocar la pastilla del reloj).</summary>
        public System.Action? OpenFreeTime { get; set; }

        /// <summary>Abre el mapa de tu barrio.</summary>
        public System.Action? OpenMap { get; set; }

        /// <summary>Abre el mapa en ese lugar, con esa actividad ya elegida.</summary>
        public System.Action<string, string>? OpenPlace { get; set; }

        /// <summary>Avisa que se abrió o se cerró, para marcar el botón de la barra.</summary>
        public System.Action<bool>? Toggled { get; set; }

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        /// <summary>
        /// Abre la pantalla que resume (<paramref name="personId"/> null) o directo la ficha de alguien.
        /// </summary>
        /// <param name="barRoom">Alto que se deja libre abajo para que se siga viendo la barra de grupos (0: tapa todo).</param>
        public void Show(LifePresenter presenter, int? personId = null, float barRoom = 0f)
        {
            Ensure();
            CloseSheet();
            _outside = null;
            _presenter = presenter;
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            _layer.offsetMin = new Vector2(0f, barRoom);
            Toggled?.Invoke(barRoom > 0f);
            if (personId.HasValue && presenter.PersonCard(personId.Value) is PersonCardView card)
            {
                _backFromCard = Close;
                DrawCard(card, null);
            }
            else
            {
                DrawHome();
            }
        }

        /// <summary>Quién abrió la ventanita desde otra pantalla (tu sala): qué hacer si se pide un momento, y el botón que va primero.</summary>
        private OutsideSheet? _outside;

        /// <summary>
        /// Abre solo la ventanita de alguien encima de otra pantalla (tu sala en Estudios): es la misma de Tu gente.
        /// </summary>
        /// <param name="requested">Qué hacer si se le propone algo que detiene el tiempo (cerrar esa pantalla).</param>
        /// <param name="first">El texto del botón que va primero ("Estudiar Matemática"); null si no hay.</param>
        public void ShowSheet(LifePresenter presenter, int personId, System.Action requested, string? first = null, int freeTime = 0, System.Action? onFirst = null)
        {
            _presenter = presenter;
            _photos.Trim();
            _page = () => { };
            _outside = new OutsideSheet(requested, first, freeTime, onFirst);
            OpenPerson(personId);
        }

        private sealed class OutsideSheet
        {
            public OutsideSheet(System.Action requested, string? first, int freeTime, System.Action? onFirst)
            {
                Requested = requested;
                First = first;
                FreeTime = freeTime;
                OnFirst = onFirst;
            }

            public System.Action Requested { get; }

            public string? First { get; }

            public int FreeTime { get; }

            public System.Action? OnFirst { get; }
        }

        public void Close()
        {
            CloseSheet();
            _family?.Close();
            if (_layer != null && _layer.gameObject.activeSelf)
            {
                _layer.gameObject.SetActive(false);
                _photos.Clear();
                _placePhotos?.Clear();
                Toggled?.Invoke(false);
            }
        }

        private YearPhotos PlacePhotos => _placePhotos ??= new YearPhotos(_parent, PlaceWidth, PlaceHeight, Theme.PlacePhotoBack, 0f) { ShowMark = false };

        private void Ensure()
        {
            if (_layer != null)
            {
                return;
            }

            _layer = UiFactory.Overlay(_parent, "Tu gente", Theme.Background);
            VerticalLayoutGroup page = _layer.gameObject.AddComponent<VerticalLayoutGroup>();
            page.childControlWidth = true;
            page.childControlHeight = true;
            page.childForceExpandWidth = true;
            page.childForceExpandHeight = false;

            _top = UiFactory.Column(_layer, "Arriba", 0, 0);
            _body = UiFactory.ScrollColumn(_layer, "Gente", 38, 30);
            ((RectTransform)_body.parent!.parent!).GetComponent<Image>().color = Color.clear;
        }

        /// <summary>Deja la página en blanco, con su franja de arriba: el título y a dónde lleva Volver.</summary>
        private void StartPage(string title, System.Action back)
        {
            _photos.Trim();
            UiFactory.Clear(_top);
            FreeTimeView? free = _presenter!.FreeTime();
            Pieces.SoftTop(_top, title, () =>
            {
                Sounds.Play(Sound.PageTurn);
                back();
            }, free == null ? null : _presenter.Text("ui.gente.mes", free.Left, _presenter.Text("ui.mes." + _presenter.Session.World.Date.Month)), OpenFreeTime == null ? (UnityEngine.Events.UnityAction?)null : () =>
            {
                Sounds.Play(Sound.PageTurn);
                OpenFreeTime();
            });
            UiFactory.Clear(_body);
            _body.anchoredPosition = Vector2.zero;
        }

        /// <summary>Tu gente en una pantalla: caras, quién te necesita, adónde salir y tu familia.</summary>
        private void DrawHome()
        {
            LifePresenter presenter = _presenter!;
            _page = DrawHome;
            StartPage(presenter.Text("ui.gente.titulo"), Close);
            PeopleHomeView home = presenter.PeopleHome();

            if (home.Faces.Count > 0)
            {
                RectTransform faces = Row(_body, "Caras", 12);
                foreach (PeopleFaceView face in home.Faces)
                {
                    int id = face.Id;
                    Color ring = face.Kind == PeopleFaceView.News ? Theme.Accent : face.Kind == PeopleFaceView.Far ? Theme.LevelLow : Theme.StrongRule;
                    Color note = face.Kind == PeopleFaceView.News ? Theme.YoursInk : face.Kind == PeopleFaceView.Far ? Theme.Bad : Theme.MutedInk;
                    Pieces.FaceTile(faces, _photos.Of(presenter, id), face.Name, face.Note, ring, note, () => Tap(id));
                }
            }

            if (home.Need != null)
            {
                NeedCard(home.Need);
            }

            if (home.Outings.Count > 0)
            {
                Pieces.SoftSection(_body, presenter.Text("ui.gente.salir.titulo"), presenter.Text("ui.gente.salir.barrio"), OpenMap == null ? (UnityEngine.Events.UnityAction?)null : () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    OpenMap();
                });
                RectTransform places = Row(_body, "Lugares", 26);
                foreach (OutingOfferView outing in home.Outings)
                {
                    OutingOfferView chosen = outing;
                    Pieces.PlacePhotoCard(places, PlacePhotos.Get(outing.Photo), Icons.Action(outing.Icon), outing.Place, outing.FreeTimeCost, outing.Price, () =>
                    {
                        Sounds.Play(Sound.PhotoClick);
                        OpenOuting(chosen, null, false);
                    });
                }
            }

            Pieces.SoftSection(_body, presenter.Text("ui.gente.familia.titulo"), presenter.Text("ui.gente.familia.ver"), OpenFamily);
            RectTransform? pair = null;
            for (int i = 0; i < Mathf.Min(home.Family.Count, FamilyShown); i++)
            {
                PersonRowView person = home.Family[i];
                int id = person.Id;
                if (i % 2 == 0)
                {
                    pair = Row(_body, "Familia", 26);
                }

                Pieces.FacePill(pair!, _photos.Of(presenter, id), person.Relation, presenter.PersonMood(id)?.Word ?? person.Feeling, MoodInk(person), () => Tap(id));
            }

            Pieces.SoftButton(_body, presenter.Text("ui.gente.todos", home.Everyone), false, () =>
            {
                Sounds.Play(Sound.PageTurn);
                _filter = 0;
                _gridShown = GridStep;
                DrawEveryone();
            }, icon: Icons.People);
        }

        /// <summary>Quién te necesita: su cara, por qué, y dos cosas que alcanzas a hacer ahora mismo.</summary>
        private void NeedCard(PersonNeedView need)
        {
            LifePresenter presenter = _presenter!;
            int personId = need.PersonId;
            RectTransform card = Pieces.SoftCard(_body, "Te necesita", 32);
            RectTransform head = Row(card, "Quién", 32);
            head.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            Pieces.FaceShape(head, _photos.Of(presenter, personId), 178f, null, round: false);
            RectTransform text = Column(head, "Por qué", 8);
            UiFactory.Label(text, need.Title, TextSize.Title, Theme.Ink, TMPro.FontStyles.Normal, Face.Title);
            UiFactory.Label(text, need.Detail, TextSize.Body, Theme.MutedInk);
            // La cara y el texto abren la ventanita, igual que en cualquier otra parte.
            Image touch = head.gameObject.AddComponent<Image>();
            touch.color = Color.clear;
            Button open = head.gameObject.AddComponent<Button>();
            open.targetGraphic = touch;
            open.onClick.AddListener(() => Tap(personId));

            RectTransform buttons = Row(card, "Qué hacer", 22);
            buttons.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
            for (int i = 0; i < need.Actions.Count; i++)
            {
                DoableActionView action = need.Actions[i];
                Pieces.SoftButton(buttons, action.Title, i == 0, () => Do(action.Id, personId), action.FreeTimeCost, action.Price, Icons.Action(action.Icon));
            }
        }

        private void Tap(int personId)
        {
            Sounds.Play(Sound.PhotoClick);
            OpenPerson(personId);
        }

        /// <summary>
        /// Toda tu gente: una cuadrícula de caras con filtros (familia, cercanos, conocidos y a quién podrías
        /// conocer). Tocar una cara abre su ventanita.
        /// </summary>
        private void DrawEveryone()
        {
            LifePresenter presenter = _presenter!;
            _page = DrawEveryone;
            PeopleView people = presenter.People();
            var family = new HashSet<int>(presenter.PeopleHome().Family.Select(p => p.Id));
            var groups = new List<(string Label, List<PersonRowView> People)>
            {
                (presenter.Text("ui.gente.filtro.todos"), people.Close.Concat(people.Acquaintances).ToList()),
                (presenter.Text("ui.gente.filtro.familia"), people.Close.Where(p => family.Contains(p.Id)).ToList()),
                (presenter.Text("ui.gente.filtro.cercanos"), people.Close.Where(p => !family.Contains(p.Id)).ToList()),
                (presenter.Text("ui.gente.filtro.conocidos"), people.Acquaintances.ToList()),
                (presenter.Text("ui.gente.filtro.conocer"), people.Interesting.ToList()),
            };
            groups.RemoveAll(g => g.People.Count == 0);
            StartPage(presenter.Text("ui.gente.titulo"), DrawHome);
            _filter = Mathf.Clamp(_filter, 0, Mathf.Max(0, groups.Count - 1));
            if (groups.Count == 0)
            {
                return;
            }

            Pieces.Tabs(_body, groups.Select(g => g.Label).ToList(), _filter, index =>
            {
                Sounds.Play(Sound.PencilTap);
                _filter = index;
                _gridShown = GridStep;
                DrawEveryone();
            });
            List<PersonRowView> shown = groups[_filter].People.Take(_gridShown).ToList();
            RectTransform? row = null;
            for (int i = 0; i < shown.Count; i++)
            {
                PersonRowView person = shown[i];
                int id = person.Id;
                if (i % GridColumns == 0)
                {
                    row = Row(_body, "Fila de caras", 14);
                }

                string note = person.IsAlive ? person.Relation : person.Life;
                Pieces.FaceTile(row!, _photos.Of(presenter, id), First(person.Name), note, null, Theme.MutedInk, () => Tap(id), 180f);
            }

            // La última fila se completa con lugares vacíos: las caras quedan todas del mismo ancho.
            for (int i = shown.Count; row != null && i % GridColumns != 0; i++)
            {
                UiFactory.Child(row, "Vacío").gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            }

            int left = groups[_filter].People.Count - shown.Count;
            if (left > 0)
            {
                Pieces.SoftButton(_body, presenter.Text("ui.gente.ver_mas") + " · " + left, false, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    _gridShown += GridStep;
                    DrawEveryone();
                });
            }
        }

        /// <summary>Abre Tu familia; desde su árbol se abre la ficha de cada persona, que al volver regresa a Tu familia.</summary>
        private void OpenFamily()
        {
            Sounds.Play(Sound.PageTurn);
            _family ??= new FamilyScreen(_parent);
            _family.Show(_presenter!, DrawHome, OpenFromFamily, () => Changed?.Invoke());
        }

        private void OpenFromFamily(int personId)
        {
            if (_presenter!.PersonCard(personId) is PersonCardView card)
            {
                _backFromCard = OpenFamily;
                DrawCard(card, null);
            }
            else
            {
                OpenFamily();
            }
        }

        /// <summary>Para las capturas: abre Tu familia en una de sus páginas ("inicio", "hace", "mes", "ficha", "album", "caso").</summary>
        public void OpenFamilyForCapture(LifePresenter presenter, string page)
        {
            Show(presenter);
            OpenFamily();
            if (page != "inicio")
            {
                _family!.ShowPageForCapture(page);
            }
        }

        /// <summary>
        /// La ficha de una persona, todo en una página: quién es, lo que recién hicieron (si
        /// vienes de hacer algo), su ficha de expediente, lo que te puede aportar, lo que pueden
        /// hacer y lo que han vivido.
        /// </summary>
        private void DrawCard(PersonCardView card, ActionResultView? result)
        {
            LifePresenter presenter = _presenter!;
            PersonRowView person = card.Person;
            int shownId = person.Id;
            _page = () =>
            {
                if (presenter.PersonCard(shownId) is PersonCardView again)
                {
                    DrawCard(again, null);
                }
            };
            StartPage(presenter.Text("ui.gente.titulo"), _backFromCard ?? DrawHome);

            // La palabra y el motivo de su cara (D15-5g): "Molesta · No fuiste a su cumpleaños (marzo)".
            PersonMoodView? mood = person.IsAlive ? presenter.PersonMood(person.Id) : null;
            string feeling = mood != null ? mood.Word + " · " + mood.Reason : Capitalized(person.Feeling);
            if (mood != null && mood.TrendWord.Length > 0)
            {
                // Cómo va desde el mes pasado (idea 28), con la flecha en la forma del texto.
                feeling = (mood.Trend > 0 ? "▲ " : mood.Trend < 0 ? "▼ " : "= ") + presenter.Text("ui.cara.va.desde", Capitalized(mood.TrendWord)) + " · " + feeling;
            }
            Pieces.PersonHead(_body, _photos.Of(presenter, person.Id), !person.IsAlive, person.Name, card.Subtitle,
                person.IsAlive ? feeling : person.Life, person.IsAlive ? person.Closeness / 100f : -1f, Tone(person), person.Icon);

            if (result != null)
            {
                Pieces.Clipping(_body, presenter.Text("ui.accion.cuando", result.DateLabel) + " · " + result.Title, result.Text);
                Pieces.Changes(_body, result.Changes.Select(c => (c.Label, c.IsGood)));
                if (result.TiredNote != null)
                {
                    // Sin energía, lo bueno rindió la mitad (12-12-2026): se dice, no se adivina.
                    UiFactory.Label(_body, result.TiredNote, TextSize.Note, Theme.YoursInk);
                }

                Pieces.FreeTimeChipLine(_body, result.FreeTime.Label, filled: result.FreeTime.Left > 0);
            }

            if (card.Facts.Count > 0)
            {
                Pieces.CaseFile(_body, card.Facts.Select(f => (f.Label, f.Value)));
            }

            // Pausa por persona (idea 45): en Vida ágil, con estrella todo lo que pase con ella te detiene.
            if (person.IsAlive && presenter.Session.Pace == MistakesLife.Core.Worlds.LifePace.Agile)
            {
                int personId = person.Id;
                string first = person.Name.Split(' ')[0];
                bool paused = presenter.IsPaused(personId);
                if (paused)
                {
                    UiFactory.Label(_body, presenter.Text("ui.costumbre.estrella.timbre"), TextSize.Emphasis, Theme.Ink, TMPro.FontStyles.Bold | TMPro.FontStyles.UpperCase, Face.Mono);
                    UiFactory.Label(_body, presenter.Text("ui.costumbre.estrella.nota", first), TextSize.Note, Theme.MutedInk);
                }

                Pieces.Button(_body, paused ? presenter.Text("ui.costumbre.estrella.quitar") : presenter.Text("ui.costumbre.estrella.poner", first),
                    ButtonKind.Secondary, () =>
                    {
                        Sounds.Play(Sound.PencilTap);
                        presenter.Session.SetPausePerson(personId, !paused);
                        if (presenter.PersonCard(personId) is PersonCardView fresh)
                        {
                            DrawCard(fresh, null);
                        }
                    });
            }

            // La racha de tu costumbre con esta persona (idea 38): se rompe cuando decides tú.
            if (person.IsAlive && presenter.HabitStreak(person.Id) is HabitStreakView streak)
            {
                Pieces.HabitStreak(_body, presenter.Text("ui.costumbre.racha.titulo"), streak.Label, streak.Choice,
                    presenter.Text("ui.costumbre.racha.nota"));
            }

            if (card.Offers.Count > 0 || card.OffersHidden)
            {
                // D4b2: lo que te puede aportar; antes de conversar todavía no se sabe.
                Pieces.Section(_body, presenter.Text("ui.gente.aporta.titulo"));
                foreach (string offer in card.Offers)
                {
                    Pieces.Row(_body, offer);
                }

                if (card.OffersHidden)
                {
                    Pieces.Row(_body, presenter.Text("ui.gente.aporta.oculto"));
                }
            }

            if (card.Actions.Count > 0 || card.Requests.Count > 0)
            {
                Things(card);
            }

            Pieces.Section(_body, presenter.Text("ui.gente.vivido.titulo"), card.Lived.Count.ToString());
            if (card.Lived.Count == 0)
            {
                UiFactory.Label(_body, presenter.Text(card.OffersHidden ? "ui.gente.vivido.nada_interesante" : "ui.gente.vivido.vacio"), TextSize.Body, Theme.MutedInk);
            }

            foreach (LivedView line in card.Lived)
            {
                Pieces.Clipping(_body, line.When, line.Text);
            }
        }

        /// <summary>Qué pueden hacer: lo que gasta tardes libres (se hace al tiro) y lo que se le puede proponer (abre un momento).</summary>
        private void Things(PersonCardView card)
        {
            LifePresenter presenter = _presenter!;
            int cardId = card.Person.Id;
            FreeTimeView? free = presenter.FreeTime();
            Pieces.Section(_body, presenter.Text("ui.gente.hacer.titulo"), free?.Label);
            foreach (DoableActionView action in card.Actions)
            {
                string id = action.Id;
                int? personId = action.PersonId;
                Pieces.ActionRow(_body, action.Title, action.Cost, null, action.Gives.Select(g => (g.Label, g.IsGood)), action.CanAfford, () =>
                {
                    ActionResultView result = presenter.DoAction(id, personId);
                    Sounds.Play(Sound.PencilTap);
                    Changed?.Invoke();
                    if (presenter.PersonCard(cardId) is PersonCardView fresh)
                    {
                        DrawCard(fresh, result);
                    }
                }, action.FreeTimeCost);
            }

            foreach (ActionView request in card.Requests)
            {
                string eventId = request.EventId;
                Pieces.Row(_body, request.Label, "›", null, RowTone.Normal, () =>
                {
                    Sounds.Play(Sound.PencilTap);
                    if (presenter.Session.Request(eventId, cardId))
                    {
                        Close();
                        Changed?.Invoke();
                    }
                });
            }
        }

        /// <summary>El color de la barra de alguien: verde si están bien, rojo si están mal, tinta al medio (y para quien murió o todavía no conoces).</summary>
        private static RowTone Tone(PersonRowView person) =>
            !person.IsAlive || person.Closeness == 0 ? RowTone.Normal
            : person.Level == LifeBarLevel.Good ? RowTone.Good
            : person.Level == LifeBarLevel.Middle ? RowTone.Normal
            : RowTone.Bad;

        /// <summary>El color de la palabra de cómo está contigo: siempre va con la palabra.</summary>
        private static Color MoodInk(PersonRowView person) =>
            person.Closeness == 0 || person.Level == LifeBarLevel.Middle ? Theme.MutedInk
            : person.Level == LifeBarLevel.Good ? Theme.Good : Theme.Bad;

        private static string First(string name) => name.Split(' ')[0];

        /// <summary>Para las capturas: "persona" (su ventanita), "mas" (todas sus opciones), "hecho" (después de hacer algo), "salir" (un lugar con alguien elegido) o "todos".</summary>
        public void ShowForCapture(string page)
        {
            PeopleHomeView home = _presenter!.PeopleHome();
            switch (page)
            {
                case "persona":
                case "mas":
                    if (home.Faces.Count > 0)
                    {
                        OpenPerson(home.Faces[0].Id, all: page == "mas");
                    }

                    break;
                case "hecho":
                    if (home.Need != null)
                    {
                        Do(home.Need.Actions[home.Need.Actions.Count - 1].Id, home.Need.PersonId);
                    }

                    break;
                case "salir":
                    if (home.Outings.Count > 0)
                    {
                        OutingOfferView outing = home.Outings[0];
                        CompanionsView with = _presenter.Companions(outing.ActivityId);
                        OpenOuting(outing, with.Tabs.SelectMany(t => t.People).Select(p => (int?)p.Id).FirstOrDefault(), false);
                    }

                    break;
                case "todos": DrawEveryone(); break;
            }
        }

        private static string Capitalized(string text) =>
            text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);
    }
}
