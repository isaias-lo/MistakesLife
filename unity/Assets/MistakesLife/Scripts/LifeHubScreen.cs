#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// "Tu vida" por lugares (opción A elegida por Isaias el 16-12-2026, bocetos de la ronda 2; reemplaza a los cinco
    /// grupos del 14-12, que eran un menú de menús). Toda la pantalla, sin franja azul: arriba tu foto (abre Tu
    /// historia), la lupa y cerrar; después tu tiempo libre del mes con sus relojes (idea 65) y lo que quieres en esta
    /// etapa (idea 58). Luego cada lugar de tu vida con su foto 3D, su color y lo que puedes HACER ahí: una acción se
    /// toca y sale la carta al centro con lo que cuesta y lo que cambia (idea 60) y "Hacerlo"; una actividad del barrio
    /// abre el mapa en ese lugar para elegir con quién vas (idea 62); una puerta abre su módulo, con el logo de la app
    /// si pasa en una (idea 63); lo que todavía no puedes va apagado con su requisito real (idea 59).
    /// Solo dibuja lo que da <see cref="LifePresenter.LifePlaces"/>.
    /// </summary>
    public sealed class LifeHubScreen
    {
        /// <summary>Alto de la foto de cada lugar.</summary>
        private const float PhotoHeight = 300f;

        private readonly Transform _parent;
        private readonly Texture _portrait;
        private readonly PeoplePhotos _faces;
        private RectTransform? _layer;
        private RectTransform _body = null!;
        private RectTransform _searchBox = null!;
        private TMP_InputField _search = null!;
        private TextMeshProUGUI _title = null!;
        private TextMeshProUGUI _subtitle = null!;
        private TextMeshProUGUI _closeMark = null!;
        private RectTransform? _card;
        private LifePresenter? _presenter;
        private bool _searching;
        private string _query = string.Empty;

        public LifeHubScreen(Transform parent, Texture portrait, Transform studioOwner)
        {
            _parent = parent;
            _portrait = portrait;
            _faces = new PeoplePhotos(studioOwner);
        }

        /// <summary>Se llama al tocar una puerta, con el id del módulo ("salud", "donde_vives", "tiempo_libre"…).</summary>
        public Action<string>? ModuleChosen { get; set; }

        /// <summary>Se llama al tocar una actividad del barrio: abre el mapa en ese lugar con esa actividad (lugar, actividad).</summary>
        public Action<string, string>? PlaceChosen { get; set; }

        /// <summary>Se llama al tocar tu foto: abre Tu historia.</summary>
        public Action? PhotoChosen { get; set; }

        /// <summary>Se llama después de hacer una acción (cambió tu tiempo libre, tu plata, tus barras).</summary>
        public Action? Changed { get; set; }

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        /// <summary>Abre Tu vida.</summary>
        public void Show(LifePresenter presenter)
        {
            Ensure();
            _presenter = presenter;
            _searching = false;
            _query = string.Empty;
            _search.SetTextWithoutNotify(string.Empty);
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            Draw();
        }

        /// <summary>Para las capturas: baja hasta un lugar ("barrio", "pega") y, si se pide, abre la carta de su primera acción.</summary>
        public bool PrepareForCapture(string placeId, bool card)
        {
            if (_presenter == null || !IsOpen)
            {
                return false;
            }

            LifePlaceView? place = _presenter.LifePlaces().Places.FirstOrDefault(p => p.Id == placeId);
            if (place == null)
            {
                return false;
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(_body);
            Transform? target = _body.Find(place.Title);
            if (target is RectTransform rect)
            {
                _body.anchoredPosition = new Vector2(0f, Mathf.Max(0f, -rect.anchoredPosition.y - rect.rect.height * (1f - rect.pivot.y) - 24f));
            }

            if (card && place.Rows.FirstOrDefault(r => r.Kind == LifeDoView.ActionKind && r.CanAfford) is LifeDoView action)
            {
                ShowCard(_presenter, place, action);
            }

            return true;
        }

        public void Close()
        {
            if (_layer == null || !_layer.gameObject.activeSelf)
            {
                return;
            }

            Sounds.Play(Sound.WoodKnock);
            CloseCard();
            _layer.gameObject.SetActive(false);
        }

        /// <summary>Atrás: de la búsqueda vuelve a los lugares; de los lugares, cierra.</summary>
        private void Back()
        {
            if (_card != null)
            {
                CloseCard();
                return;
            }

            if (_presenter != null && _searching)
            {
                Sounds.Play(Sound.PageTurn);
                _searching = false;
                Draw();
                return;
            }

            Close();
        }

        private void ToggleSearch()
        {
            Sounds.Play(Sound.PencilTap);
            _searching = !_searching;
            _query = string.Empty;
            _search.SetTextWithoutNotify(string.Empty);
            Draw();
            if (_searching)
            {
                _search.ActivateInputField();
            }
        }

        private void Draw()
        {
            if (_presenter == null)
            {
                return;
            }

            LifePresenter presenter = _presenter;
            UiFactory.Clear(_body);
            _body.anchoredPosition = Vector2.zero;
            LifePlacesView view = presenter.LifePlaces();
            HashSet<string> seen = Seen(presenter, view);
            LifeSnapshot life = presenter.Snapshot();
            _searchBox.gameObject.SetActive(_searching);
            _closeMark.text = _searching ? "‹" : "×";
            _title.text = presenter.Text("ui.vida.titulo");
            _subtitle.text = _searching ? presenter.Text("ui.vida.buscar") : presenter.Text("ui.vida.quien", ShortName(life.PlayerName), life.AgeInYears, life.Place);

            if (_searching)
            {
                DrawSearch(presenter, view, seen);
            }
            else
            {
                if (view.FreeTime != null)
                {
                    FreeTimeStrip(presenter, view.FreeTime);
                }

                if (view.Wishes.Count > 0)
                {
                    WishesBlock(presenter, view.Wishes);
                }

                foreach (LifePlaceView place in view.Places)
                {
                    PlaceCard(presenter, place, seen);
                }

                TextMeshProUGUI foot = UiFactory.Label(_body, presenter.Text("ui.vida.pie"), TextSize.Note, Theme.MutedInk);
                foot.margin = new Vector4(8f, 6f, 8f, 0f);
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(_body);
        }

        // ─── Arriba: tu tiempo libre y lo que quieres ───

        /// <summary>Tu tiempo libre del mes (idea 65): el reloj rosa con el número y un reloj por cada uno. Se toca y abre "Tu tiempo libre".</summary>
        private void FreeTimeStrip(LifePresenter presenter, FreeTimeView free)
        {
            RectTransform box = UiFactory.Column(_body, "Tu tiempo libre", 0, 12, Theme.LifeHubCard);
            box.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(36, 36, 26, 28);
            RectTransform line = Row(box, "Cuanto te queda", 20);
            Pieces.FreeTimeChip(line, free.Left.ToString(CultureInfo.InvariantCulture), filled: free.Left > 0, size: TextSize.Title);
            TextMeshProUGUI label = UiFactory.Label(line, free.Label, TextSize.Body, Theme.Ink, FontStyles.Bold);
            label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            Chevron(line);
            if (free.Total > 0)
            {
                Pieces.FreeTimeClocks(box, free.Left, free.Total, 40);
            }

            UiFactory.Label(box, free.Note, TextSize.Note, Theme.MutedInk);
            Touch(box, () => Choose("tiempo_libre"));
        }

        /// <summary>Lo que quieres en esta etapa (idea 58): hasta dos deseos en papel, con destacador los que persigues.</summary>
        private void WishesBlock(LifePresenter presenter, IReadOnlyList<WishView> wishes)
        {
            Kicker(presenter.Text("ui.vida.deseos"));
            foreach (WishView wish in wishes)
            {
                RectTransform note = UiFactory.Column(_body, "Deseo", 0, 0, Theme.Paper);
                note.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(36, 36, 22, 24);
                string text = wish.Highlighted ? "★  " + wish.Text : wish.Text;
                UiFactory.Label(note, text, TextSize.Body, Theme.PaperInk, wish.Highlighted ? FontStyles.Bold : FontStyles.Normal);
            }
        }

        // ─── Un lugar ───

        /// <summary>
        /// Un lugar: su foto 3D, la franja de su color con su ícono, nombre, cómo estás ahí y su número rojo; si hay
        /// alguien (tu jefatura), su cara. Debajo, una fila por cada cosa que puedes hacer.
        /// </summary>
        private void PlaceCard(LifePresenter presenter, LifePlaceView place, HashSet<string> seen)
        {
            RectTransform card = UiFactory.Column(_body, place.Title, 0, 0, Theme.LifeHubCard);
            card.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 0, 12);
            card.gameObject.AddComponent<RectMask2D>();
            bool asleep = place.AllLocked;

            Texture2D? photo = Resources.Load<Texture2D>("TuVida/" + place.Id);
            if (photo != null)
            {
                RectTransform frame = UiFactory.Child(card, "Foto");
                LayoutElement frameSize = frame.gameObject.AddComponent<LayoutElement>();
                frameSize.minHeight = frameSize.preferredHeight = asleep ? PhotoHeight * 0.5f : PhotoHeight;
                RawImage image = frame.gameObject.AddComponent<RawImage>();
                image.texture = photo;
                image.color = asleep ? Theme.LifeHubAsleep : Color.white;
                CoverCrop crop = frame.gameObject.AddComponent<CoverCrop>();
                crop.SourceAspect = (float)photo.width / photo.height;
                crop.FocusY = 0.45f;
                if (place.PersonId is int personId && _faces.Of(presenter, personId) is Texture face)
                {
                    RectTransform who = UiFactory.Child(frame, "Quien");
                    who.anchorMin = who.anchorMax = who.pivot = new Vector2(0f, 0f);
                    who.anchoredPosition = new Vector2(28f, 20f);
                    HorizontalLayoutGroup whoRow = who.gameObject.AddComponent<HorizontalLayoutGroup>();
                    whoRow.spacing = 16;
                    whoRow.padding = new RectOffset(10, 28, 10, 10);
                    whoRow.childAlignment = TextAnchor.MiddleLeft;
                    whoRow.childControlWidth = true;
                    whoRow.childControlHeight = true;
                    whoRow.childForceExpandWidth = false;
                    whoRow.childForceExpandHeight = false;
                    UiFactory.RoundedImage(who.gameObject, Theme.LifeHubShade);
                    who.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                    who.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                    ProfileScreen.PortraitImage(who, face, 84);
                    UiFactory.Label(who, place.PersonLine ?? string.Empty, TextSize.Note, Theme.LifeHubBadgeInk, FontStyles.Bold);
                }
            }

            RectTransform band = UiFactory.Child(card, "Franja");
            band.gameObject.AddComponent<Image>().color = asleep ? Theme.LifeHubChip : Theme.LifePlace(place.Id);
            HorizontalLayoutGroup bandRow = band.gameObject.AddComponent<HorizontalLayoutGroup>();
            bandRow.padding = new RectOffset(32, 32, 22, 22);
            bandRow.spacing = 24;
            bandRow.childAlignment = TextAnchor.MiddleLeft;
            bandRow.childControlWidth = true;
            bandRow.childControlHeight = true;
            bandRow.childForceExpandWidth = false;
            bandRow.childForceExpandHeight = false;
            Icons.Place(band, PlaceIcon(place.Id), 72f, Theme.LifeHubBadgeInk);
            RectTransform names = UiFactory.Column(band, "Nombre", 0, 2);
            names.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            RectTransform titleRow = Row(names, "Titulo", 16);
            UiFactory.Label(titleRow, place.Title, TextSize.Subtitle, Theme.LifeHubBadgeInk, FontStyles.Normal, Face.Title);
            if (place.Badge > 0)
            {
                Badge(titleRow, place.Badge);
            }

            UiFactory.Label(names, place.Line, TextSize.Note, Theme.LifeHubBadgeInk);

            for (int i = 0; i < place.Rows.Count; i++)
            {
                DoRow(presenter, place, place.Rows[i], card, i > 0, seen);
            }
        }

        /// <summary>Una fila: lo que haces (verbo), por qué o dónde, y a la derecha lo que cuesta o la flecha.</summary>
        private void DoRow(LifePresenter presenter, LifePlaceView place, LifeDoView row, Transform parent, bool rule, HashSet<string> seen)
        {
            RectTransform line = Row(parent, row.Verb, 24);
            HorizontalLayoutGroup layout = line.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(32, 24, 24, 24);
            line.gameObject.AddComponent<LayoutElement>().minHeight = UiFactory.MinButtonHeight + 24;
            if (rule)
            {
                RectTransform hair = UiFactory.Child(line, "Linea");
                hair.gameObject.AddComponent<Image>().color = Theme.LifeHubChip;
                hair.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                hair.anchorMin = new Vector2(0f, 1f);
                hair.anchorMax = new Vector2(1f, 1f);
                hair.offsetMin = new Vector2(32f, -2f);
                hair.offsetMax = new Vector2(-32f, 0f);
            }

            // El ícono: el logo de la app si pasa en una, el candado si todavía no, o el del lugar.
            if (row.App != null && AppLogos.Has(row.App) && !row.IsLocked)
            {
                Pieces.AppLogo(line, row.App, 88f);
            }
            else
            {
                RectTransform chip = UiFactory.Child(line, "Icono");
                UiFactory.RoundedImage(chip.gameObject, row.IsLocked ? Theme.LifeHubChip : Theme.LifePlace(place.Id));
                LayoutElement chipSize = chip.gameObject.AddComponent<LayoutElement>();
                chipSize.minWidth = chipSize.preferredWidth = 88;
                chipSize.minHeight = chipSize.preferredHeight = 88;
                CenterIcon(chip, row.IsLocked ? Icons.Lock : RowIcon(place.Id, row), 52f, row.IsLocked ? Theme.MutedInk : Theme.LifeHubBadgeInk);
            }

            RectTransform text = UiFactory.Column(line, "Texto", 0, 6);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            RectTransform titleRow = Row(text, "Verbo", 14);
            TextMeshProUGUI verb = UiFactory.Label(titleRow, row.Verb, TextSize.Emphasis, row.IsLocked ? Theme.MutedInk : Theme.Ink, FontStyles.Bold);
            verb.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            if (row.Badge > 0)
            {
                Badge(titleRow, row.Badge);
            }

            if (row.IsLocked)
            {
                UiFactory.Label(text, row.Locked!, TextSize.Note, Theme.MutedInk, FontStyles.Bold, Face.Mono);
                UiFactory.Label(text, row.Line, TextSize.Note, Theme.MutedInk);
                return;
            }

            UiFactory.Label(text, row.Blocked ?? row.Line, TextSize.Note, row.Blocked != null ? Theme.Bad : Theme.MutedInk);
            bool doable = row.Kind == LifeDoView.ActionKind || row.Kind == LifeDoView.PlaceKind;
            if (doable)
            {
                // Lo que cuesta, antes de tocar (idea 60): el reloj rosa del tiempo libre y la plata; y las veces del mes (idea 61).
                RectTransform costs = Row(text, "Costo", 14);
                if (row.FreeTimeCost > 0)
                {
                    Pieces.FreeTimeChip(costs, row.FreeTimeCost.ToString(CultureInfo.InvariantCulture), filled: row.CanAfford);
                }

                if (!string.IsNullOrEmpty(row.Price))
                {
                    UiFactory.Label(costs, row.Price!, TextSize.Note, Theme.Ink, FontStyles.Bold, Face.Mono);
                }

                if (row.Times != null)
                {
                    TimesStamp(costs, row.Times);
                }

                Pieces.Changes(text, row.Gives.Select(g => (g.Label, g.IsGood)));
            }
            else
            {
                Chevron(line);
                if (row.Kind == LifeDoView.DoorKind && !seen.Contains(DoorKey(row)))
                {
                    Pieces.Stamp(line, presenter.Text("ui.vida.nuevo"), new Vector2(1f, 1f), new Vector2(-72f, 14f), Theme.YoursInk, Theme.LifeHubCard, Face.Mono);
                }
            }

            if (!row.CanAfford)
            {
                line.gameObject.AddComponent<CanvasGroup>().alpha = Pieces.DisabledAlpha;
                return;
            }

            LifeDoView chosen = row;
            Touch(line, () =>
            {
                switch (chosen.Kind)
                {
                    case LifeDoView.ActionKind:
                        Sounds.Play(Sound.PencilTap);
                        ShowCard(presenter, place, chosen);
                        break;
                    case LifeDoView.PlaceKind:
                        Sounds.Play(Sound.PageTurn);
                        _layer!.gameObject.SetActive(false);
                        PlaceChosen?.Invoke(chosen.PlaceId!, chosen.Id);
                        break;
                    default:
                        MarkSeen(presenter, Seen(presenter, presenter.LifePlaces()), new[] { DoorKey(chosen) });
                        Choose(chosen.Id);
                        break;
                }
            });
        }

        /// <summary>El timbre de las veces del mes ("HASTA 2 AL MES", "1 DE 2"), en letra de máquina con borde amarillo.</summary>
        private static void TimesStamp(Transform parent, string text)
        {
            RectTransform stamp = UiFactory.Child(parent, "Veces");
            Image frame = stamp.gameObject.AddComponent<Image>();
            frame.sprite = Pieces.Frame;
            frame.type = Image.Type.Sliced;
            frame.fillCenter = false;
            frame.color = Theme.LifeHubStamp;
            HorizontalLayoutGroup layout = stamp.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 4, 4);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            LayoutElement size = stamp.gameObject.AddComponent<LayoutElement>();
            size.flexibleWidth = 0f;
            size.flexibleHeight = 0f;
            TextMeshProUGUI label = UiFactory.Label(stamp, text, TextSize.Note, Theme.LifeHubStamp, FontStyles.Bold, Face.Mono);
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }

        // ─── La carta al centro (regla de cartas del 11-12-2026) ───

        /// <summary>
        /// La carta de una acción: fondo oscurecido y bloqueado, la franja del lugar, lo que haces, lo que te cuesta
        /// (tiempo libre y plata), lo que cambia y las veces del mes; "Hacerlo" la hace al tiro y la misma carta
        /// cuenta qué pasó; "Ahora no" la cierra sin gastar nada.
        /// </summary>
        private void ShowCard(LifePresenter presenter, LifePlaceView place, LifeDoView action)
        {
            CloseCard();
            _card = UiFactory.Overlay(_layer!, "Carta", Theme.LifeHubShade);
            VerticalLayoutGroup center = _card.gameObject.AddComponent<VerticalLayoutGroup>();
            center.padding = new RectOffset(56, 56, 80, 80);
            center.childAlignment = TextAnchor.MiddleCenter;
            center.childControlWidth = true;
            center.childControlHeight = true;
            center.childForceExpandWidth = true;
            center.childForceExpandHeight = false;

            RectTransform card = UiFactory.Column(_card, "Carta de " + action.Verb, 0, 0, Theme.LifeHubCard);
            LayoutElement cardSize = card.gameObject.AddComponent<LayoutElement>();
            cardSize.flexibleHeight = 0f;
            card.gameObject.AddComponent<RectMask2D>();
            RectTransform band = UiFactory.Column(card, "Franja", 0, 4, Theme.LifePlace(place.Id));
            band.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(40, 40, 26, 26);
            UiFactory.Label(band, place.Title.ToUpperInvariant(), TextSize.Note, Theme.LifeHubBadgeInk, FontStyles.Bold, Face.Mono).characterSpacing = 2f;
            UiFactory.Label(band, action.Verb, TextSize.Title, Theme.LifeHubBadgeInk, FontStyles.Normal, Face.Title);

            RectTransform inside = UiFactory.Column(card, "Dentro", 0, 18);
            inside.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(40, 40, 28, 36);
            UiFactory.Label(inside, action.Line, TextSize.Body, Theme.Ink);

            UiFactory.Label(inside, presenter.Text("ui.vida.te_cuesta").ToUpperInvariant(), TextSize.Note, Theme.MutedInk, FontStyles.Bold, Face.Mono);
            RectTransform costs = Row(inside, "Costo", 18);
            if (action.FreeTimeCost > 0)
            {
                Pieces.FreeTimeChip(costs, action.FreeTimeCost.ToString(CultureInfo.InvariantCulture), size: TextSize.Body);
            }

            if (!string.IsNullOrEmpty(action.Price))
            {
                UiFactory.Label(costs, action.Price!, TextSize.Emphasis, Theme.Ink, FontStyles.Bold, Face.Mono);
            }

            if (action.Times != null)
            {
                TimesStamp(costs, action.Times);
            }

            UiFactory.Label(inside, presenter.Text("ui.vida.te_da").ToUpperInvariant(), TextSize.Note, Theme.MutedInk, FontStyles.Bold, Face.Mono);
            ActionsScreen.Chips(inside, action.Gives);

            RectTransform buttons = UiFactory.Column(inside, "Botones", 0, 14);
            buttons.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 12, 0);
            string id = action.Id;
            int? person = action.PersonId;
            Pieces.Button(buttons, presenter.Text("ui.vida.hacerlo"), ButtonKind.Primary, () =>
            {
                ActionResultView result = presenter.DoAction(id, person);
                Sounds.Play(Sound.PencilTap);
                ShowResult(presenter, inside, result);
                Changed?.Invoke();
            });
            Pieces.Button(buttons, presenter.Text("ui.vida.ahora_no"), ButtonKind.Secondary, () =>
            {
                Sounds.Play(Sound.PageTurn);
                CloseCard();
            });
            LayoutRebuilder.ForceRebuildLayoutImmediate(_card);
        }

        /// <summary>Lo que pasó, en la misma carta: el recorte con cuándo y qué, lo que cambió de verdad y "Listo".</summary>
        private void ShowResult(LifePresenter presenter, RectTransform inside, ActionResultView result)
        {
            UiFactory.Clear(inside);
            Pieces.Clipping(inside, presenter.Text("ui.accion.cuando", result.DateLabel), result.Text);
            ActionsScreen.Chips(inside, result.Changes);
            if (result.TiredNote != null)
            {
                UiFactory.Label(inside, result.TiredNote, TextSize.Body, Theme.YoursInk);
            }

            UiFactory.Label(inside, result.FreeTime.Label, TextSize.Note, Theme.MutedInk);
            Pieces.Button(inside, presenter.Text("ui.boton.listo"), ButtonKind.Primary, () =>
            {
                Sounds.Play(Sound.PageTurn);
                CloseCard();
                Draw();
            });
            LayoutRebuilder.ForceRebuildLayoutImmediate(_card!);
        }

        private void CloseCard()
        {
            if (_card != null)
            {
                UnityEngine.Object.Destroy(_card.gameObject);
                _card = null;
            }
        }

        // ─── Buscar (idea 52) ───

        /// <summary>Lo que calza con lo escrito, en cualquier lugar; con la caja vacía, todo lo que se puede hacer.</summary>
        private void DrawSearch(LifePresenter presenter, LifePlacesView view, HashSet<string> seen)
        {
            string query = Plain(_query);
            bool any = false;
            foreach (LifePlaceView place in view.Places)
            {
                List<LifeDoView> found = place.Rows
                    .Where(r => query.Length == 0 || Plain(r.Verb).Contains(query) || Plain(r.Line).Contains(query) || Plain(place.Title).Contains(query))
                    .ToList();
                if (found.Count == 0)
                {
                    continue;
                }

                any = true;
                Kicker(place.Title);
                RectTransform box = UiFactory.Column(_body, place.Title, 0, 0, Theme.LifeHubCard);
                for (int i = 0; i < found.Count; i++)
                {
                    DoRow(presenter, place, found[i], box, i > 0, seen);
                }
            }

            if (!any)
            {
                UiFactory.Label(_body, presenter.Text("ui.vida.sin_resultados"), TextSize.Body, Theme.MutedInk);
            }
        }

        /// <summary>Sin tildes ni mayúsculas, para que "dónde" y "donde" sean lo mismo.</summary>
        private static string Plain(string text)
        {
            string decomposed = text.ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var plain = new StringBuilder(decomposed.Length);
            foreach (char c in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                {
                    plain.Append(c);
                }
            }

            return plain.ToString().Trim();
        }

        // ─── Timbre NUEVO (idea 49) ───

        private static string DoorKey(LifeDoView row) => row.Id + "/" + row.Verb;

        /// <summary>
        /// Las puertas que ya viste en esta vida (se guarda en el teléfono, como la configuración). La primera vez
        /// que se abre Tu vida en una vida se anotan todas, para que el timbre salga solo con lo que se abra después
        /// (firmas un arriendo, te dan tu primera pega).
        /// </summary>
        private static HashSet<string> Seen(LifePresenter presenter, LifePlacesView view)
        {
            string key = SeenKey(presenter);
            if (!PlayerPrefs.HasKey(key))
            {
                var first = new HashSet<string>(view.Places.SelectMany(p => p.Rows).Where(r => r.Kind == LifeDoView.DoorKind).Select(DoorKey));
                PlayerPrefs.SetString(key, string.Join(",", first));
                PlayerPrefs.Save();
                return first;
            }

            return new HashSet<string>(PlayerPrefs.GetString(key).Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
        }

        private static void MarkSeen(LifePresenter presenter, HashSet<string> seen, IEnumerable<string> ids)
        {
            bool changed = false;
            foreach (string id in ids)
            {
                changed |= seen.Add(id);
            }

            if (changed)
            {
                PlayerPrefs.SetString(SeenKey(presenter), string.Join(",", seen));
                PlayerPrefs.Save();
            }
        }

        private static string SeenKey(LifePresenter presenter)
        {
            LifeSnapshot life = presenter.Snapshot();
            return "tu_vida_puertas_" + life.Seed.ToString(CultureInfo.InvariantCulture) + "_" + life.Generation.ToString(CultureInfo.InvariantCulture);
        }

        // ─── Piezas ───

        private void Choose(string moduleId)
        {
            Sounds.Play(Sound.PageTurn);
            _layer!.gameObject.SetActive(false);
            ModuleChosen?.Invoke(moduleId);
        }

        private void Kicker(string text)
        {
            TextMeshProUGUI kicker = UiFactory.Label(_body, text.ToUpperInvariant(), TextSize.Note, Theme.MutedInk, FontStyles.Bold, Face.Mono);
            kicker.characterSpacing = 2f;
            kicker.margin = new Vector4(8f, 18f, 8f, 0f);
        }

        /// <summary>El número rojo: cuántas cosas esperan (con número, nunca solo un punto de color).</summary>
        private static void Badge(Transform parent, int count)
        {
            RectTransform badge = UiFactory.Child(parent, "Numero");
            UiFactory.RoundedImage(badge.gameObject, Theme.LifeHubBadge);
            HorizontalLayoutGroup layout = badge.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 4, 4);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            UiFactory.Label(badge, count.ToString(CultureInfo.InvariantCulture), TextSize.Note, Theme.LifeHubBadgeInk, FontStyles.Bold, Face.Mono);
        }

        private static void Chevron(Transform parent)
        {
            TextMeshProUGUI arrow = UiFactory.Label(parent, "›", TextSize.BigTitle, Theme.MutedInk, FontStyles.Bold);
            arrow.alignment = TextAlignmentOptions.Center;
            LayoutElement size = arrow.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = 56;
        }

        private static void Touch(RectTransform row, UnityEngine.Events.UnityAction action)
        {
            Image touch = row.GetComponent<Image>();
            if (touch == null)
            {
                touch = row.gameObject.AddComponent<Image>();
                touch.color = Color.clear;
            }

            Button button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = touch;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(action);
        }

        private static RectTransform Row(Transform parent, string name, int spacing)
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

        private static string ShortName(string fullName)
        {
            string[] parts = fullName.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return parts.Length > 0 ? parts[0] : fullName;
        }

        /// <summary>El ícono de cada lugar.</summary>
        public static string PlaceIcon(string placeId)
        {
            switch (placeId)
            {
                case "cuidarte": return Icons.Health;
                case "casa": return Icons.Home;
                case "pega": return Icons.Work;
                case "barrio": return Icons.People;
                default: return Icons.Law;
            }
        }

        /// <summary>El ícono de una fila: el de su módulo si es una puerta, el del tiempo libre si se hace, el del lugar si no.</summary>
        private static string RowIcon(string placeId, LifeDoView row)
        {
            if (row.Kind == LifeDoView.ActionKind || row.Kind == LifeDoView.PlaceKind)
            {
                return Icons.FreeTime;
            }

            switch (row.Id)
            {
                case "salud": return Icons.Health;
                case "estados": return Icons.Status;
                case "donde_vives": return Icons.Home;
                case "trabajo": return Icons.Work;
                case "barrio": return Icons.People;
                case "tramites": return Icons.Law;
                case "testamento": return Icons.Folder;
                default: return PlaceIcon(placeId);
            }
        }

        private void Ensure()
        {
            if (_layer != null)
            {
                return;
            }

            _layer = UiFactory.Overlay(_parent, "Tu vida", Theme.LifeHubBack);
            VerticalLayoutGroup page = _layer.gameObject.AddComponent<VerticalLayoutGroup>();
            page.padding = new RectOffset(36, 36, 36, 0);
            page.spacing = 24;
            page.childControlWidth = true;
            page.childControlHeight = true;
            page.childForceExpandWidth = true;
            page.childForceExpandHeight = false;

            // Arriba, compacto y sin franja: tu foto (abre Tu historia), el nombre, la lupa y cerrar.
            RectTransform top = Row(_layer, "Arriba", 24);
            // La foto va directo en la fila (dentro de otra caja con su propio orden se estiraba a lo alto).
            RawImage photo = ProfileScreen.PortraitImage(top, _portrait, 120);
            Image ring = photo.transform.parent!.parent!.GetComponent<Image>();
            ring.raycastTarget = true;
            Button photoButton = ring.gameObject.AddComponent<Button>();
            photoButton.targetGraphic = ring;
            photoButton.onClick.AddListener(() =>
            {
                Sounds.Play(Sound.PageTurn);
                PhotoChosen?.Invoke();
            });
            RectTransform names = UiFactory.Column(top, "Nombre", 0, 2);
            names.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            _title = UiFactory.Label(names, string.Empty, TextSize.Title, Theme.Ink, FontStyles.Normal, Face.Title);
            _subtitle = UiFactory.Label(names, string.Empty, TextSize.Note, Theme.MutedInk);
            CenterIcon(RoundButton(top, "Buscar", ToggleSearch), Icons.Search, 52f, Theme.Ink);
            RectTransform close = RoundButton(top, "Cerrar", Back);
            _closeMark = UiFactory.Label(close, "×", TextSize.BigTitle, Theme.Ink, FontStyles.Bold);
            UiFactory.Stretch(_closeMark.rectTransform);
            _closeMark.alignment = TextAlignmentOptions.Center;

            // La caja de buscar: aparece al tocar la lupa.
            _searchBox = UiFactory.Child(_layer, "Caja de buscar");
            Image boxBack = UiFactory.RoundedImage(_searchBox.gameObject, Theme.Paper);
            LayoutElement boxSize = _searchBox.gameObject.AddComponent<LayoutElement>();
            boxSize.minHeight = boxSize.preferredHeight = UiFactory.MinButtonHeight;
            RectTransform area = UiFactory.Child(_searchBox, "Area del texto");
            UiFactory.Stretch(area);
            area.offsetMin = new Vector2(32f, 12f);
            area.offsetMax = new Vector2(-32f, -12f);
            area.gameObject.AddComponent<RectMask2D>();
            TextMeshProUGUI placeholder = UiFactory.Label(area, string.Empty, TextSize.Emphasis, Theme.PaperMutedInk);
            UiFactory.Stretch(placeholder.rectTransform);
            placeholder.alignment = TextAlignmentOptions.MidlineLeft;
            TextMeshProUGUI typed = UiFactory.Label(area, string.Empty, TextSize.Emphasis, Theme.PaperInk);
            UiFactory.Stretch(typed.rectTransform);
            typed.alignment = TextAlignmentOptions.MidlineLeft;
            _search = _searchBox.gameObject.AddComponent<TMP_InputField>();
            _search.targetGraphic = boxBack;
            _search.textViewport = area;
            _search.textComponent = typed;
            _search.placeholder = placeholder;
            _search.fontAsset = typed.font;
            _search.pointSize = typed.fontSize;
            _search.lineType = TMP_InputField.LineType.SingleLine;
            _search.onValueChanged.AddListener(text =>
            {
                _query = text;
                Draw();
            });
            _searchBox.gameObject.SetActive(false);

            _body = UiFactory.ScrollColumn(_layer, "Lista", 0, 24);
            ((RectTransform)_body.parent!.parent!).GetComponent<Image>().color = Color.clear;
            _body.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 0, 48);
            _layer.gameObject.SetActive(false);
        }

        /// <summary>Un botón redondo del tamaño de un dedo (buscar, cerrar).</summary>
        private static RectTransform RoundButton(Transform parent, string name, UnityEngine.Events.UnityAction action)
        {
            RectTransform round = UiFactory.Child(parent, name);
            Image back = round.gameObject.AddComponent<Image>();
            back.sprite = Icons.Get(Icons.Disc);
            back.color = Theme.LifeHubChip;
            LayoutElement size = round.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = Pieces.ButtonHeight;
            size.minHeight = size.preferredHeight = Pieces.ButtonHeight;
            Button button = round.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.onClick.AddListener(action);
            return round;
        }

        /// <summary>Un ícono al centro de su cuadro (el cuadrito de una fila, un botón redondo).</summary>
        public static void CenterIcon(Transform parent, string icon, float size, Color color)
        {
            Image image = Icons.Place(parent, icon, size, color);
            image.GetComponent<LayoutElement>().ignoreLayout = true;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(size, size);
        }
    }
}
