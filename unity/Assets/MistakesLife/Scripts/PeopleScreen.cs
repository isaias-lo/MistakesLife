#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Tu gente con la forma nueva (D15-3; Isaias aprobó el 29-11-2026 la lista "A, número y
    /// filas", la ficha "B, todo en una" y la foto carnet chica). Tres páginas, todas con la
    /// franja Pacífico arriba y armadas con las piezas comunes (<see cref="Pieces"/>):
    /// <list type="bullet">
    /// <item>La lista: cuántos cercanos tienes en número grande, con el aviso de quiénes llevan
    /// meses sin saber de ti; cuatro filas con su foto carnet, y el resto detrás de "Ver los N".
    /// Abajo, la gente que podrías conocer y tus conocidos, cada grupo en su propia página.</item>
    /// <item>Un grupo (conocidos o gente que podrías conocer): su número y de a cinco filas.</item>
    /// <item>La ficha: foto carnet chica, nombre y barra; su ficha de expediente (su ocupación,
    /// dónde vive); ahí mismo lo que pueden hacer, en filas; y lo vivido en recortes.</item>
    /// </list>
    /// Todo lo que dice lo da el núcleo (<see cref="LifePresenter.People"/> y
    /// <see cref="LifePresenter.PersonCard"/>); las fotos, <see cref="PeoplePhotos"/>.
    /// </summary>
    public sealed class PeopleScreen
    {
        /// <summary>Cuántos cercanos se ven antes de "Ver los N" (regla de forma 4: listas de cuatro o cinco).</summary>
        private const int CloseShown = 4;

        /// <summary>De a cuántos se muestran los conocidos.</summary>
        private const int GroupStep = 5;

        private readonly Transform _parent;
        private readonly PeoplePhotos _photos;
        private RectTransform? _layer;
        private RectTransform _top = null!;
        private RectTransform _body = null!;
        private LifePresenter? _presenter;
        private bool _allClose;
        private int _groupShown = GroupStep;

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

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        /// <summary>Abre la lista (<paramref name="personId"/> null) o directo la ficha de alguien.</summary>
        public void Show(LifePresenter presenter, int? personId = null)
        {
            Ensure();
            _presenter = presenter;
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            _allClose = false;
            if (personId.HasValue && presenter.PersonCard(personId.Value) is PersonCardView card)
            {
                _backFromCard = DrawList;
                DrawCard(card, null);
            }
            else
            {
                DrawList();
            }
        }

        public void Close()
        {
            _family?.Close();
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

            _layer = UiFactory.Overlay(_parent, "Tu gente", Theme.Background);
            VerticalLayoutGroup page = _layer.gameObject.AddComponent<VerticalLayoutGroup>();
            page.childControlWidth = true;
            page.childControlHeight = true;
            page.childForceExpandWidth = true;
            page.childForceExpandHeight = false;

            _top = UiFactory.Column(_layer, "Arriba", 0, 0);
            _body = UiFactory.ScrollColumn(_layer, "Gente", 48, 20);
            ((RectTransform)_body.parent!.parent!).GetComponent<Image>().color = Color.clear;
        }

        /// <summary>Deja la página en blanco, con su franja de arriba: el título y a dónde lleva Volver.</summary>
        private void StartPage(string title, System.Action back)
        {
            _photos.Trim();
            UiFactory.Clear(_top);
            Pieces.TopBar(_top, title, () =>
            {
                Sounds.Play(Sound.PageTurn);
                back();
            });
            UiFactory.Clear(_body);
            _body.anchoredPosition = Vector2.zero;
        }

        /// <summary>La lista: el número de cercanos, cuatro filas, y las puertas a los otros dos grupos.</summary>
        private void DrawList()
        {
            LifePresenter presenter = _presenter!;
            PeopleView people = presenter.People();
            StartPage(presenter.Text("ui.gente.titulo"), Close);

            // Tu familia (familias F4b): arriba de todo, con quién vives hoy.
            Pieces.Door(_body, presenter.Text("ui.familia.titulo"), presenter.FamilyTree().LivingWith, false, OpenFamily);

            int alive = people.Close.Count(p => p.IsAlive);
            Pieces.BigNumber(_body, presenter.Text("ui.gente.cercanos").ToUpperInvariant(), alive.ToString(),
                people.CloseNote.Length > 0 ? people.CloseNote : null);

            int shown = _allClose ? people.Close.Count : Mathf.Min(CloseShown, people.Close.Count);
            for (int i = 0; i < shown; i++)
            {
                PersonRow(people.Close[i], DrawList);
            }

            if (people.Close.Count > CloseShown)
            {
                string more = _allClose ? presenter.Text("ui.gente.ver_menos") : presenter.Text("ui.gente.ver_todos", people.Close.Count);
                Pieces.Row(_body, more, "›", null, RowTone.Normal, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    _allClose = !_allClose;
                    DrawList();
                });
            }

            if (people.Interesting.Count > 0)
            {
                // D4b2: la gente interesante de tu horario, en su propia página.
                PersonRowView first = people.Interesting[0];
                Pieces.Row(_body, presenter.Text("ui.gente.interesantes"), people.Interesting.Count + " ›", first.Name + ", " + first.Relation, RowTone.Normal, () => OpenGroup(true));
            }

            Pieces.Row(_body, people.AcquaintancesLabel, people.Acquaintances.Count > 0 ? "›" : null, people.AcquaintancesNote, RowTone.Normal,
                people.Acquaintances.Count > 0 ? () => OpenGroup(false) : (UnityEngine.Events.UnityAction?)null);
        }

        /// <summary>Abre Tu familia; desde su árbol se abre la ficha de cada persona, que al volver regresa a Tu familia.</summary>
        private void OpenFamily()
        {
            Sounds.Play(Sound.PageTurn);
            _family ??= new FamilyScreen(_parent);
            _family.Show(_presenter!, DrawList, OpenFromFamily, () => Changed?.Invoke());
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

        private void OpenGroup(bool interesting)
        {
            Sounds.Play(Sound.PageTurn);
            _groupShown = GroupStep;
            DrawGroup(interesting);
        }

        /// <summary>Un grupo en su página: tus conocidos o la gente que podrías conocer, de a cinco.</summary>
        private void DrawGroup(bool interesting)
        {
            LifePresenter presenter = _presenter!;
            PeopleView people = presenter.People();
            IReadOnlyList<PersonRowView> group = interesting ? people.Interesting : people.Acquaintances;
            string title = interesting ? presenter.Text("ui.gente.interesantes") : presenter.Text("ui.gente.conocidos.titulo");
            StartPage(title, DrawList);

            Pieces.BigNumber(_body, title.ToUpperInvariant(), group.Count.ToString(), interesting ? people.InterestingNote : people.AcquaintancesNote);
            int shown = Mathf.Min(_groupShown, group.Count);
            for (int i = 0; i < shown; i++)
            {
                PersonRow(group[i], () => DrawGroup(interesting));
            }

            if (shown < group.Count)
            {
                Pieces.Row(_body, presenter.Text("ui.gente.ver_mas"), (group.Count - shown) + " ›", null, RowTone.Normal, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    _groupShown += GroupStep;
                    DrawGroup(interesting);
                });
            }
        }

        /// <summary>
        /// Una persona en una lista: su foto carnet, "Nombre, edad", qué es tuyo con cómo están (o
        /// su vida, si murió) y la barra. Se toca para abrir su ficha.
        /// </summary>
        private void PersonRow(PersonRowView person, System.Action back)
        {
            // Con sello (D15-3g), su trabajo va escrito al lado: el ícono nunca va solo.
            string relation = person.IconWord != null ? person.Relation + " · " + person.IconWord : person.Relation;
            // Cómo está contigo (D15-5g): la palabra va junto a la cara de su foto, nunca la cara sola.
            PersonMoodView? mood = person.IsAlive ? _presenter!.PersonMood(person.Id) : null;
            string feeling = mood?.Word ?? person.Feeling;
            string line = !person.IsAlive ? person.Relation + " · " + person.Life
                : feeling.Length > 0 ? relation + " · " + feeling
                : relation;
            int id = person.Id;
            Pieces.PersonRow(_body, _photos.Of(_presenter!, id), !person.IsAlive, person.Name + ", " + person.AgeInYears, line,
                person.IsAlive ? person.Closeness / 100f : -1f, Tone(person), () =>
                {
                    Sounds.Play(Sound.PhotoClick);
                    if (_presenter!.PersonCard(id) is PersonCardView card)
                    {
                        _backFromCard = back;
                        DrawCard(card, null);
                    }
                }, person.Icon, mood != null && mood.TrendWord.Length > 0 ? mood.Trend : (int?)null, mood?.TrendWord ?? string.Empty);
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
            StartPage(presenter.Text("ui.gente.titulo"), _backFromCard ?? DrawList);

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

        private static string Capitalized(string text) =>
            text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);
    }
}
