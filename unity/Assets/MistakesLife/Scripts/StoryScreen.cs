#nullable enable

using System.Collections.Generic;
using System.Linq;
using System;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Worlds;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// "Tu historia" (idea 53, boceto MA3 aprobado por Isaias el 14-12-2026): se abre al tocar tu foto, en la
    /// pantalla principal o en Tu vida. A pantalla completa y sin franja (boceto 3A del 27-12-2026): tu línea de vida,
    /// tu diario, tu carpeta, tus costumbres, tu ficha y tus sellos. Antes estas cosas estaban
    /// mezcladas en "Más" con los módulos y el menú del juego. Solo junta las puertas: cada pantalla sigue siendo
    /// la de siempre.
    /// </summary>
    public sealed class StoryScreen
    {
        private readonly Transform _parent;
        private readonly Texture _portrait;
        private RectTransform? _layer;
        private RectTransform _body = null!;
        private TextMeshProUGUI _title = null!;
        private TextMeshProUGUI _subtitle = null!;

        public StoryScreen(Transform parent, Texture portrait)
        {
            _parent = parent;
            _portrait = portrait;
        }

        /// <summary>Se llama al tocar una puerta: "ficha", "linea", "diario", "carpeta", "costumbres", "pasado" o "ajustes".</summary>
        public Action<string>? DoorChosen { get; set; }

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        public void Show(LifePresenter presenter)
        {
            Ensure();
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            Draw(presenter);
        }

        public void Close()
        {
            if (_layer == null || !_layer.gameObject.activeSelf)
            {
                return;
            }

            Sounds.Play(Sound.WoodKnock);
            _layer.gameObject.SetActive(false);
        }

        private void Draw(LifePresenter presenter)
        {
            UiFactory.Clear(_body);
            _body.anchoredPosition = Vector2.zero;
            LifeSnapshot life = presenter.Snapshot();
            _title.text = presenter.Text("ui.historia.titulo");
            _subtitle.text = presenter.Text("ui.historia.linea", life.PlayerName.Split(' ')[0], life.AgeInYears, life.Place.Split(',')[0]);
            bool agile = presenter.Session.Pace == LifePace.Agile;

            Door("🌅", presenter.Text("ui.historia.linea_vida"), presenter.Text("ui.historia.linea_vida_linea"), "linea");
            Door("📖", presenter.Text("ui.historia.diario"), presenter.Text("ui.historia.diario_linea"), "diario");
            Door("🗂", presenter.Text("ui.carpeta.titulo"), presenter.FolderCount(), "carpeta");
            if (agile || presenter.YourHabits().Count > 0)
            {
                Door("👥", presenter.Text("ui.costumbre.lista.titulo"), presenter.Text("ui.historia.costumbres_linea"), "costumbres");
            }

            Door("🪪", presenter.Text("ui.historia.ficha"), presenter.Text("ui.historia.ficha_linea", presenter.Text(agile ? "ui.nacer.agil" : "ui.nacer.intensa")), "ficha");
            if (life.Phase == LifePhase.Living)
            {
                Door("⏳", presenter.Text("ui.boton.volver_pasado"), presenter.Text("ui.historia.pasado"), "pasado");
            }

            // Los sellos se ponen al cerrar la vida (en Tu familia): aquí solo se dice dónde, sin puerta.
            Door("⭐", presenter.Text("ui.historia.sellos"), presenter.Text("ui.historia.sellos_linea"), null);
            Wishes(presenter);

            LayoutRebuilder.ForceRebuildLayoutImmediate(_body);
        }

        /// <summary>Lo que quieres en esta etapa (idea 58): hasta dos deseos en papel, con estrella los que persigues.</summary>
        private void Wishes(LifePresenter presenter)
        {
            List<WishView> wishes = presenter.Wishes().Where(w => w.Open).OrderByDescending(w => w.Highlighted).Take(2).ToList();
            if (wishes.Count == 0)
            {
                return;
            }

            RectTransform note = UiFactory.Column(_body, "Lo que quieres", 0, 12, Theme.Paper);
            note.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(44, 44, 26, 30);
            UiFactory.Label(note, presenter.Text("ui.historia.deseos"), TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold, Face.Mono);
            foreach (WishView wish in wishes)
            {
                UiFactory.Label(note, wish.Highlighted ? "★  " + wish.Text : wish.Text, TextSize.Body, Theme.PaperInk, wish.Highlighted ? FontStyles.Bold : FontStyles.Normal);
            }
        }

        /// <summary>Una puerta: su dibujo, el nombre, una línea y la flecha (sin flecha ni toque si es solo un aviso).</summary>
        private void Door(string emoji, string title, string line, string? door)
        {
            RectTransform row = UiFactory.Child(_body, title);
            Image back = Pieces.Soft(row.gameObject, Theme.StoryCard, 40f);
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(28, 16, 26, 26);
            layout.spacing = 28;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            row.gameObject.AddComponent<LayoutElement>().minHeight = UiFactory.MinButtonHeight + 40;

            Pieces.EmojiIcon(row, emoji, 94f);
            RectTransform text = UiFactory.Column(row, "Texto", 0, 6);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(text, title, TextSize.Subtitle, Theme.Ink, FontStyles.Normal, Face.Title);
            UiFactory.Label(text, line, TextSize.Emphasis, Theme.MutedInk);
            if (door == null)
            {
                return;
            }

            TextMeshProUGUI arrow = UiFactory.Label(row, "›", TextSize.BigTitle, Theme.MutedInk, FontStyles.Bold);
            arrow.alignment = TextAlignmentOptions.Center;
            LayoutElement arrowSize = arrow.gameObject.AddComponent<LayoutElement>();
            arrowSize.minWidth = arrowSize.preferredWidth = 64;
            Button button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.onClick.AddListener(() => Choose(door));
        }

        private void Choose(string door)
        {
            Sounds.Play(Sound.PageTurn);
            _layer!.gameObject.SetActive(false);
            DoorChosen?.Invoke(door);
        }

        private void Ensure()
        {
            if (_layer != null)
            {
                return;
            }

            _layer = UiFactory.Overlay(_parent, "Tu historia", Theme.StoryBack);
            VerticalLayoutGroup page = _layer.gameObject.AddComponent<VerticalLayoutGroup>();
            page.padding = new RectOffset(36, 36, 36, 0);
            page.spacing = 24;
            page.childControlWidth = true;
            page.childControlHeight = true;
            page.childForceExpandWidth = true;
            page.childForceExpandHeight = false;

            // Arriba, compacto y sin franja: tu foto, el nombre de la pantalla y cerrar.
            RectTransform top = UiFactory.Child(_layer, "Arriba");
            HorizontalLayoutGroup row = top.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 24;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            Pieces.FaceShape(top, _portrait, 140f, Theme.Accent);
            RectTransform names = UiFactory.Column(top, "Nombre", 0, 2);
            names.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            _title = UiFactory.Label(names, string.Empty, TextSize.BigTitle, Theme.Ink, FontStyles.Normal, Face.Title);
            _subtitle = UiFactory.Label(names, string.Empty, TextSize.Emphasis, Theme.MutedInk);

            // La tuerca (boceto 3A): los ajustes de esta vida se abren encima, sin salir de tu historia.
            RectTransform gear = UiFactory.Child(top, "Ajustes");
            Image gearBack = gear.gameObject.AddComponent<Image>();
            gearBack.sprite = Icons.Get(Icons.Disc);
            gearBack.color = Theme.StoryRing;
            LayoutElement gearSize = gear.gameObject.AddComponent<LayoutElement>();
            gearSize.minWidth = gearSize.preferredWidth = Pieces.ButtonHeight;
            gearSize.minHeight = gearSize.preferredHeight = Pieces.ButtonHeight;
            RectTransform hollow = UiFactory.Child(gear, "Fondo");
            UiFactory.Stretch(hollow);
            hollow.offsetMin = new Vector2(8f, 8f);
            hollow.offsetMax = new Vector2(-8f, -8f);
            Image inside = hollow.gameObject.AddComponent<Image>();
            inside.sprite = Icons.Get(Icons.Disc);
            inside.color = Theme.StoryCard;
            inside.raycastTarget = false;
            Icons.Center(gear, Icons.Gear, 76f, Theme.StoryRing);
            Button gearButton = gear.gameObject.AddComponent<Button>();
            gearButton.targetGraphic = gearBack;
            gearButton.onClick.AddListener(() =>
            {
                Sounds.Play(Sound.PencilTap);
                DoorChosen?.Invoke("ajustes");
            });

            RectTransform close = UiFactory.Child(top, "Cerrar");
            Image back = close.gameObject.AddComponent<Image>();
            back.sprite = Icons.Get(Icons.Disc);
            back.color = Theme.StoryCard;
            LayoutElement size = close.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = Pieces.ButtonHeight;
            size.minHeight = size.preferredHeight = Pieces.ButtonHeight;
            Button button = close.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.onClick.AddListener(Close);
            TextMeshProUGUI mark = UiFactory.Label(close, "×", TextSize.RoundMark, Theme.Ink, FontStyles.Bold);
            UiFactory.Stretch(mark.rectTransform);
            mark.alignment = TextAlignmentOptions.Center;

            _body = UiFactory.ScrollColumn(_layer, "Lista", 0, 20);
            ((RectTransform)_body.parent!.parent!).GetComponent<Image>().color = Color.clear;
            _body.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 0, 48);
            _layer.gameObject.SetActive(false);
        }
    }
}
