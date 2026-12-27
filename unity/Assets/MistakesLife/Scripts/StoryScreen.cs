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
    /// pantalla principal o en Tu vida. Es tu expediente de vida a pantalla completa, sin franja: tu ficha y,
    /// debajo, tu línea de vida, tu diario, tu carpeta, tus costumbres y tus sellos. Antes estas cosas estaban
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
            _subtitle.text = presenter.Text("ui.historia.linea");
            bool agile = presenter.Session.Pace == LifePace.Agile;

            // El expediente: papel beige con tu nombre, de dónde eres y cómo vives, y la puerta a tu ficha.
            RectTransform file = UiFactory.Column(_body, "Expediente", 0, 10, Theme.Paper);
            file.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(44, 44, 36, 36);
            TextMeshProUGUI kicker = UiFactory.Label(file, presenter.Text("ui.historia.expediente"), TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold, Face.Mono);
            kicker.characterSpacing = 2f;
            UiFactory.Label(file, life.PlayerName, TextSize.Title, Theme.PaperInk, FontStyles.Normal, Face.Title);
            string pace = presenter.Text(agile ? "ui.nacer.agil" : "ui.nacer.intensa");
            UiFactory.Label(file, presenter.Text("ui.historia.datos", life.AgeInYears, life.Place) + " · " + pace, TextSize.Body, Theme.PaperInk);
            Button sheet = UiFactory.MakeButton(file, presenter.Text("ui.historia.ficha"), Theme.PaperOption, Theme.PaperInk, () => Choose("ficha"));
            sheet.gameObject.name = "Ver tu ficha";

            Wishes(presenter);
            Door(presenter, Icons.History, presenter.Text("ui.historia.linea_vida"), presenter.Text("ui.historia.linea_vida_linea"), "linea");
            Door(presenter, Icons.History, presenter.Text("ui.historia.diario"), presenter.Text("ui.historia.diario_linea"), "diario");
            Door(presenter, Icons.Folder, presenter.Text("ui.carpeta.titulo"), presenter.FolderCount(), "carpeta");
            if (agile || presenter.YourHabits().Count > 0)
            {
                Door(presenter, Icons.Settings, presenter.Text("ui.costumbre.lista.titulo"), presenter.Text("ui.historia.costumbres_linea"), "costumbres");
            }

            // Los sellos se ponen al cerrar la vida (en Tu familia): aquí solo se dice dónde, sin puerta.
            Door(presenter, Icons.Ring, presenter.Text("ui.historia.sellos"), presenter.Text("ui.historia.sellos_linea"), null);
            if (life.Phase == LifePhase.Living)
            {
                Door(presenter, Icons.History, presenter.Text("ui.boton.volver_pasado"), presenter.Text("ui.historia.pasado"), "pasado");
            }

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

        /// <summary>Una puerta: ícono, nombre, una línea y la flecha (sin flecha ni toque si es solo un aviso).</summary>
        private void Door(LifePresenter presenter, string icon, string title, string line, string? door)
        {
            RectTransform row = UiFactory.Child(_body, title);
            Image back = UiFactory.RoundedImage(row.gameObject, Theme.StoryCard);
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(28, 16, 26, 26);
            layout.spacing = 28;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            row.gameObject.AddComponent<LayoutElement>().minHeight = UiFactory.MinButtonHeight + 40;

            RectTransform chip = UiFactory.Child(row, "Icono");
            UiFactory.RoundedImage(chip.gameObject, Theme.StoryChip);
            LayoutElement chipSize = chip.gameObject.AddComponent<LayoutElement>();
            chipSize.minWidth = chipSize.preferredWidth = 104;
            chipSize.minHeight = chipSize.preferredHeight = 104;
            Icons.Center(chip, icon, 60f, Theme.YoursInk);

            RectTransform text = UiFactory.Column(row, "Texto", 0, 6);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(text, title, TextSize.Emphasis, Theme.Ink, FontStyles.Bold);
            UiFactory.Label(text, line, TextSize.Body, Theme.MutedInk);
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
            ProfileScreen.PortraitImage(top, _portrait, 120);
            RectTransform names = UiFactory.Column(top, "Nombre", 0, 2);
            names.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            _title = UiFactory.Label(names, string.Empty, TextSize.Title, Theme.Ink, FontStyles.Normal, Face.Title);
            _subtitle = UiFactory.Label(names, string.Empty, TextSize.Note, Theme.MutedInk);

            // La tuerca (boceto 3A): los ajustes de esta vida se abren encima, sin salir de tu historia.
            RectTransform gear = UiFactory.Child(top, "Ajustes");
            Image gearBack = gear.gameObject.AddComponent<Image>();
            gearBack.sprite = Icons.Get(Icons.Disc);
            gearBack.color = Theme.StoryChip;
            LayoutElement gearSize = gear.gameObject.AddComponent<LayoutElement>();
            gearSize.minWidth = gearSize.preferredWidth = Pieces.ButtonHeight;
            gearSize.minHeight = gearSize.preferredHeight = Pieces.ButtonHeight;
            Icons.Center(gear, Icons.Gear, 72f, Theme.Ink);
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
            back.color = Theme.StoryChip;
            LayoutElement size = close.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = Pieces.ButtonHeight;
            size.minHeight = size.preferredHeight = Pieces.ButtonHeight;
            Button button = close.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.onClick.AddListener(Close);
            TextMeshProUGUI mark = UiFactory.Label(close, "×", TextSize.BigTitle, Theme.Ink, FontStyles.Bold);
            UiFactory.Stretch(mark.rectTransform);
            mark.alignment = TextAlignmentOptions.Center;

            _body = UiFactory.ScrollColumn(_layer, "Lista", 0, 20);
            ((RectTransform)_body.parent!.parent!).GetComponent<Image>().color = Color.clear;
            _body.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 0, 48);
            _layer.gameObject.SetActive(false);
        }
    }
}
