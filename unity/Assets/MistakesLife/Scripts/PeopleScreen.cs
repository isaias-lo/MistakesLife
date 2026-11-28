#nullable enable

using System.Collections.Generic;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Tu gente (D4a, bocetos D4ListaA y D4Ficha). La lista: la franja con el título, los
    /// cercanos arriba, cada uno en su tarjeta de papel con su cara (iniciales), nombre y edad,
    /// qué es tuyo, su vida en una línea y la relación con barra y palabra; abajo "Conocidos",
    /// que parte cerrado y se abre al tocarlo. Al tocar a alguien se abre su ficha en la misma
    /// pantalla: su vida, lo que han vivido, qué pueden hacer (gasta tardes libres, con el
    /// resultado al tiro) y lo que le puedes proponer. Todo lo que dice lo da el núcleo
    /// (<see cref="LifePresenter.People"/> y <see cref="LifePresenter.PersonCard"/>).
    /// </summary>
    public sealed class PeopleScreen
    {
        private readonly Transform _parent;
        private RectTransform? _layer;
        private RectTransform _band = null!;
        private RectTransform _body = null!;
        private TextMeshProUGUI _closeLabel = null!;
        private LifePresenter? _presenter;
        private bool _acquaintancesOpen;

        public PeopleScreen(Transform parent)
        {
            _parent = parent;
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
            _closeLabel.text = presenter.Text("ui.boton.cerrar");
            if (personId.HasValue && presenter.PersonCard(personId.Value) is PersonCardView card)
            {
                DrawCard(card, null);
            }
            else
            {
                _acquaintancesOpen = false;
                DrawList();
            }
        }

        public void Close()
        {
            if (_layer != null)
            {
                _layer.gameObject.SetActive(false);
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

            _band = UiFactory.Child(_layer, "Franja");
            _band.gameObject.AddComponent<Image>().color = Theme.PeopleBand;
            VerticalLayoutGroup bandLayout = _band.gameObject.AddComponent<VerticalLayoutGroup>();
            bandLayout.padding = new RectOffset(48, 48, 44, 40);
            bandLayout.spacing = 18;
            bandLayout.childControlWidth = true;
            bandLayout.childControlHeight = true;
            bandLayout.childForceExpandWidth = true;
            bandLayout.childForceExpandHeight = false;

            _body = UiFactory.ScrollColumn(_layer, "Gente", 40, 22);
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

        /// <summary>La lista: cercanos, y Conocidos cerrado (o abierto) abajo.</summary>
        private void DrawList()
        {
            LifePresenter presenter = _presenter!;
            LifeSnapshot life = presenter.Snapshot();
            PeopleView people = presenter.People();

            UiFactory.Clear(_band);
            UiFactory.Label(_band, presenter.Text("ui.gente.titulo"), TextSize.ScreenTitle, Theme.Ink, FontStyles.Normal, Face.Title);
            UiFactory.Label(_band, life.PlayerName + " · " + presenter.Text("ui.gente.anos", life.AgeInYears), TextSize.Body, Theme.PeopleBandInk);

            UiFactory.Clear(_body);
            _body.anchoredPosition = Vector2.zero;
            if (people.Interesting.Count > 0)
            {
                // D4b2 (boceto D4b2ListaA): la gente interesante de tu horario, arriba, en tarjetas que se deslizan.
                SectionLabel(_body, presenter.Text("ui.gente.interesantes"));
                UiFactory.Label(_body, people.InterestingNote, TextSize.Note, Theme.MutedInk);
                InterestingStrip(people.Interesting);
            }

            SectionLabel(_body, presenter.Text("ui.gente.cercanos"));
            foreach (PersonRowView person in people.Close)
            {
                PersonCard(person);
            }

            // Conocidos: una fila oscura que abre o cierra la lista de abajo.
            RectTransform toggle = UiFactory.Child(_body, "Conocidos");
            Image back = UiFactory.RoundedImage(toggle.gameObject, Theme.Card);
            HorizontalLayoutGroup row = toggle.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(36, 36, 32, 32);
            row.spacing = 20;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            RectTransform words = UiFactory.Column(toggle, "Texto", 0, 4);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, people.AcquaintancesLabel, TextSize.Emphasis, Theme.Ink, FontStyles.Bold);
            UiFactory.Label(words, people.AcquaintancesNote, TextSize.Note, Theme.MutedInk);
            TextMeshProUGUI arrow = UiFactory.Label(toggle, _acquaintancesOpen ? "−" : "+", TextSize.Title, Theme.MutedInk, FontStyles.Bold);
            arrow.alignment = TextAlignmentOptions.Center;
            Button open = toggle.gameObject.AddComponent<Button>();
            open.targetGraphic = back;
            open.interactable = people.Acquaintances.Count > 0;
            open.onClick.AddListener(() =>
            {
                Sounds.Play(Sound.PageTurn);
                _acquaintancesOpen = !_acquaintancesOpen;
                DrawList();
            });

            if (_acquaintancesOpen)
            {
                foreach (PersonRowView person in people.Acquaintances)
                {
                    PersonCard(person);
                }
            }
        }

        /// <summary>
        /// La franja de "Gente que podrías conocer": tarjetas que se deslizan de lado (se ven dos
        /// y media, para que se note que hay más), con su cara, nombre y edad, su cargo, dónde la
        /// ves y "No se conocen". Se toca para abrir su ficha.
        /// </summary>
        private void InterestingStrip(IReadOnlyList<PersonRowView> people)
        {
            RectTransform strip = UiFactory.Child(_body, "Gente que podrias conocer");
            LayoutElement stripSize = strip.gameObject.AddComponent<LayoutElement>();
            stripSize.minHeight = stripSize.preferredHeight = 500;
            ScrollRect scroll = strip.gameObject.AddComponent<ScrollRect>();
            scroll.vertical = false;
            scroll.horizontal = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            RectTransform viewport = UiFactory.Child(strip, "Vista");
            UiFactory.Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = UiFactory.Child(viewport, "Tarjetas");
            content.anchorMin = new Vector2(0f, 0f);
            content.anchorMax = new Vector2(0f, 1f);
            content.pivot = new Vector2(0f, 0.5f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
            HorizontalLayoutGroup row = content.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 28;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = true;
            content.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;

            foreach (PersonRowView person in people)
            {
                RectTransform card = UiFactory.Column(content, person.Name, 0, 10, Theme.InterestingPaper);
                card.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(30, 30, 28, 28);
                Outline border = card.gameObject.AddComponent<Outline>();
                border.effectColor = Theme.InterestingBorder;
                border.effectDistance = new Vector2(3f, -3f);
                LayoutElement cardSize = card.gameObject.AddComponent<LayoutElement>();
                cardSize.minWidth = cardSize.preferredWidth = 440;

                FaceDisc(card, person, 110f);
                UiFactory.Label(card, person.Name + ", " + person.AgeInYears, TextSize.Emphasis, Theme.PaperInk, FontStyles.Bold);
                UiFactory.Label(card, person.Relation, TextSize.Body, Theme.InterestingInk, FontStyles.Bold);
                UiFactory.Label(card, person.Life, TextSize.Note, Theme.PaperMutedInk);
                UiFactory.Label(card, person.Feeling, TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold);

                Button button = card.gameObject.AddComponent<Button>();
                button.targetGraphic = card.GetComponent<Image>();
                int id = person.Id;
                button.onClick.AddListener(() =>
                {
                    Sounds.Play(Sound.PhotoClick);
                    if (_presenter!.PersonCard(id) is PersonCardView personCard)
                    {
                        DrawCard(personCard, null);
                    }
                });
            }
        }

        /// <summary>
        /// Una persona en la lista: su cara, "Nombre, edad" con lo que es tuyo al lado, su vida en
        /// una línea (si el juego sabe algo) y la relación con barra y palabra. Se toca para abrir su ficha.
        /// </summary>
        private void PersonCard(PersonRowView person)
        {
            RectTransform card = UiFactory.Child(_body, person.Name);
            Image back = UiFactory.RoundedImage(card.gameObject, Theme.Paper);
            HorizontalLayoutGroup row = card.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(30, 30, 28, 28);
            row.spacing = 28;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;

            FaceDisc(card, person, 120f);
            RectTransform words = UiFactory.Column(card, "Texto", 0, 10);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

            RectTransform head = UiFactory.Child(words, "Nombre");
            HorizontalLayoutGroup headRow = head.gameObject.AddComponent<HorizontalLayoutGroup>();
            headRow.spacing = 16;
            headRow.childAlignment = TextAnchor.MiddleLeft;
            headRow.childControlWidth = true;
            headRow.childControlHeight = true;
            headRow.childForceExpandWidth = false;
            headRow.childForceExpandHeight = false;
            TextMeshProUGUI name = UiFactory.Label(head, person.Name + ", " + person.AgeInYears, TextSize.Emphasis, Theme.PaperInk, FontStyles.Bold);
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            Chip(head, person.Relation);

            if (person.Life.Length > 0)
            {
                UiFactory.Label(words, person.Life, TextSize.Body, Theme.PaperMutedInk);
            }

            if (person.IsAlive)
            {
                RelationBar(words, person, Theme.PaperBarBack, Theme.PaperInk);
            }

            Button button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            int id = person.Id;
            button.onClick.AddListener(() =>
            {
                Sounds.Play(Sound.PhotoClick);
                if (_presenter!.PersonCard(id) is PersonCardView personCard)
                {
                    DrawCard(personCard, null);
                }
            });
        }

        /// <summary>
        /// La ficha de una persona: arriba (en la franja) su cara, nombre, qué es tuyo, edad y
        /// comuna, y la relación; abajo su vida, lo que han vivido, qué pueden hacer y lo que le
        /// puedes proponer. Si recién hiciste algo con ella, el resultado va primero.
        /// </summary>
        private void DrawCard(PersonCardView card, ActionResultView? result)
        {
            LifePresenter presenter = _presenter!;
            PersonRowView person = card.Person;

            UiFactory.Clear(_band);
            Button back = UiFactory.MakeButton(_band, presenter.Text("ui.boton.volver"), Translucent(Color.white, 0.14f), Theme.Ink, () =>
            {
                Sounds.Play(Sound.PageTurn);
                DrawList();
            }, TextSize.Note, 0, 16);
            back.GetComponent<LayoutElement>().preferredWidth = 260;
            RectTransform top = UiFactory.Child(_band, "Quien");
            HorizontalLayoutGroup topRow = top.gameObject.AddComponent<HorizontalLayoutGroup>();
            topRow.spacing = 32;
            topRow.childAlignment = TextAnchor.MiddleLeft;
            topRow.childControlWidth = true;
            topRow.childControlHeight = true;
            topRow.childForceExpandWidth = false;
            topRow.childForceExpandHeight = false;
            FaceDisc(top, person, 170f);
            RectTransform who = UiFactory.Column(top, "Nombre", 0, 6);
            who.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(who, person.Name, TextSize.BigTitle, Theme.Ink, FontStyles.Normal, Face.Title);
            UiFactory.Label(who, card.Subtitle, TextSize.Body, Theme.PeopleBandInk);
            if (person.IsAlive)
            {
                RelationBar(_band, person, Translucent(Color.white, 0.2f), Theme.Ink);
            }

            UiFactory.Clear(_body);
            _body.anchoredPosition = Vector2.zero;
            if (result != null)
            {
                RectTransform done = Section(presenter.Text("ui.accion.cuando", result.DateLabel));
                UiFactory.Label(done, result.Title, TextSize.Subtitle, Theme.PaperInk, FontStyles.Normal, Face.Title);
                UiFactory.Label(done, result.Text, TextSize.Body, Theme.PaperInk);
                ActionsScreen.Chips(done, result.Changes);
                UiFactory.Label(done, result.FreeTime.Label, TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold);
            }

            if (card.Life.Length > 0)
            {
                RectTransform lifeBox = Section(presenter.Text("ui.gente.vida.titulo"));
                UiFactory.Label(lifeBox, card.Life, TextSize.Emphasis, Theme.PaperInk);
            }

            RectTransform lived = Section(presenter.Text("ui.gente.vivido.titulo"));
            if (card.Lived.Count == 0)
            {
                UiFactory.Label(lived, presenter.Text(card.OffersHidden ? "ui.gente.vivido.nada_interesante" : "ui.gente.vivido.vacio"), TextSize.Body, Theme.PaperMutedInk);
            }

            foreach (LivedView line in card.Lived)
            {
                RectTransform row = UiFactory.Child(lived, "Vivido");
                HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                layout.spacing = 24;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = false;
                layout.childForceExpandHeight = false;
                TextMeshProUGUI when = UiFactory.Label(row, line.When, TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold);
                LayoutElement whenSize = when.gameObject.AddComponent<LayoutElement>();
                whenSize.minWidth = whenSize.preferredWidth = 170;
                UiFactory.Label(row, line.Text, TextSize.Body, Theme.PaperInk).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }

            if (card.Offers.Count > 0)
            {
                // D4b2: lo que te puede aportar, ya descubierto (después de conversar).
                RectTransform offers = Section(presenter.Text("ui.gente.aporta.titulo"));
                foreach (string offer in card.Offers)
                {
                    UiFactory.Label(offers, offer, TextSize.Body, Theme.PaperInk);
                }
            }

            if (card.Actions.Count > 0 || card.Requests.Count > 0)
            {
                Things(card);
            }

            if (card.OffersHidden)
            {
                // Antes de conversar: el recuadro oscuro, con lo que aporta todavía oculto.
                RectTransform hidden = UiFactory.Column(_body, "Aporta oculto", 0, 12, Theme.Card);
                hidden.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(36, 36, 30, 34);
                Outline dashed = hidden.gameObject.AddComponent<Outline>();
                dashed.effectColor = Theme.FadedInk;
                dashed.effectDistance = new Vector2(2f, -2f);
                UiFactory.Label(hidden, presenter.Text("ui.gente.aporta.titulo").ToUpperInvariant(), TextSize.Note, Theme.FadedInk, FontStyles.Bold).characterSpacing = 2f;
                UiFactory.Label(hidden, presenter.Text("ui.gente.aporta.oculto"), TextSize.Body, Theme.MutedInk);
            }
        }

        /// <summary>Qué pueden hacer: lo que gasta tardes libres y lo que se le puede proponer.</summary>
        private void Things(PersonCardView card)
        {
            LifePresenter presenter = _presenter!;
            PersonRowView person = card.Person;
            RectTransform things = Section(presenter.Text("ui.gente.hacer.titulo"));
            foreach (DoableActionView action in card.Actions)
            {
                DoableRow(things, card, action);
            }

            foreach (ActionView request in card.Requests)
            {
                string eventId = request.EventId;
                int personId = person.Id;
                UiFactory.MakeButton(things, request.Label, Theme.PaperOption, Theme.PaperInk, () =>
                {
                    Sounds.Play(Sound.PencilTap);
                    if (presenter.Session.Request(eventId, personId))
                    {
                        Close();
                        Changed?.Invoke();
                    }
                }, TextSize.Body, 0, 24);
            }
        }

        /// <summary>Algo que pueden hacer juntos: el nombre, lo que da en fichas y cuántas tardes cuesta. Al tocarlo se hace al tiro.</summary>
        private void DoableRow(RectTransform parent, PersonCardView card, DoableActionView action)
        {
            RectTransform row = UiFactory.Column(parent, action.Title, 0, 10, Theme.PaperOption);
            row.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(28, 28, 24, 26);
            CanvasGroup fade = row.gameObject.AddComponent<CanvasGroup>();
            fade.alpha = action.CanAfford ? 1f : 0.45f;

            RectTransform head = UiFactory.Child(row, "Nombre y costo");
            HorizontalLayoutGroup headRow = head.gameObject.AddComponent<HorizontalLayoutGroup>();
            headRow.spacing = 20;
            headRow.childControlWidth = true;
            headRow.childControlHeight = true;
            headRow.childForceExpandWidth = false;
            headRow.childForceExpandHeight = false;
            UiFactory.Label(head, action.Title, TextSize.Emphasis, Theme.PaperInk, FontStyles.Bold).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TextMeshProUGUI cost = UiFactory.Label(head, action.Cost, TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold);
            cost.textWrappingMode = TextWrappingModes.NoWrap;
            ActionsScreen.Chips(row, action.Gives);

            Button button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = row.GetComponent<Image>();
            button.interactable = action.CanAfford;
            string id = action.Id;
            int? personId = action.PersonId;
            int cardId = card.Person.Id;
            button.onClick.AddListener(() =>
            {
                ActionResultView result = _presenter!.DoAction(id, personId);
                Sounds.Play(Sound.PencilTap);
                Changed?.Invoke();
                if (_presenter.PersonCard(cardId) is PersonCardView fresh)
                {
                    DrawCard(fresh, result);
                }
            });
        }

        /// <summary>Una sección de la ficha: tarjeta de papel con su título chico en mayúscula.</summary>
        private RectTransform Section(string title)
        {
            RectTransform box = UiFactory.Column(_body, title, 0, 14, Theme.Paper);
            box.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(36, 36, 30, 34);
            UiFactory.Label(box, title.ToUpperInvariant(), TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold).characterSpacing = 2f;
            return box;
        }

        private static void SectionLabel(RectTransform parent, string text)
        {
            UiFactory.Label(parent, text.ToUpperInvariant(), TextSize.Note, Theme.MutedInk, FontStyles.Bold).characterSpacing = 2f;
        }

        /// <summary>Qué es tuyo, en una ficha chica de color ciruela claro ("Mamá", "Amistad").</summary>
        private static void Chip(RectTransform parent, string text)
        {
            RectTransform chip = UiFactory.Child(parent, text);
            UiFactory.RoundedImage(chip.gameObject, Theme.PeopleChip);
            HorizontalLayoutGroup layout = chip.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 6, 6);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            TextMeshProUGUI label = UiFactory.Label(chip, text, TextSize.Note, Theme.PeopleChipInk, FontStyles.Bold);
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }

        /// <summary>La barra de la relación (verde, amarilla o roja) con su palabra al lado. Nada de números.</summary>
        private static void RelationBar(RectTransform parent, PersonRowView person, Color back, Color ink)
        {
            RectTransform row = UiFactory.Child(parent, "Relacion");
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 20;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            RectTransform bar = UiFactory.Child(row, "Barra");
            UiFactory.RoundedImage(bar.gameObject, back);
            LayoutElement barSize = bar.gameObject.AddComponent<LayoutElement>();
            barSize.flexibleWidth = 1;
            barSize.minHeight = barSize.preferredHeight = 24;
            RectTransform fill = UiFactory.Child(bar, "Relleno");
            UiFactory.RoundedImage(fill.gameObject, person.Level == LifeBarLevel.Good ? Theme.LevelGood : person.Level == LifeBarLevel.Middle ? Theme.LevelMiddle : Theme.LevelLow);
            UiFactory.Stretch(fill);
            fill.anchorMax = new Vector2(Mathf.Clamp01(person.Closeness / 100f), 1f);
            fill.gameObject.SetActive(person.Closeness > 0);

            TextMeshProUGUI word = UiFactory.Label(row, Capitalized(person.Feeling), TextSize.Note, ink, FontStyles.Bold);
            word.textWrappingMode = TextWrappingModes.NoWrap;
        }

        /// <summary>La cara: un círculo de color con las iniciales (gris si la persona murió).</summary>
        private static void FaceDisc(RectTransform parent, PersonRowView person, float size)
        {
            RectTransform disc = UiFactory.Child(parent, "Cara");
            Image image = disc.gameObject.AddComponent<Image>();
            image.sprite = Icons.Get(Icons.Disc);
            image.color = person.IsAlive ? Theme.PeopleFaces[Mathf.Abs(person.Id) % Theme.PeopleFaces.Length] : Theme.FadedInk;
            LayoutElement discSize = disc.gameObject.AddComponent<LayoutElement>();
            discSize.minWidth = discSize.preferredWidth = size;
            discSize.minHeight = discSize.preferredHeight = size;
            TextMeshProUGUI initials = UiFactory.Label(disc, person.Initials, Mathf.RoundToInt(size * 0.36f), Theme.PaperInk, FontStyles.Bold);
            UiFactory.Stretch(initials.rectTransform);
            initials.alignment = TextAlignmentOptions.Center;
        }

        private static string Capitalized(string text) =>
            text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);

        private static Color Translucent(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
    }
}
