#nullable enable

using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Las piezas de Configuración (boceto A, elegido por Isaias el 27-12-2026): una sola hoja con tarjetas, el día y
    /// la noche con tu casa de muestra, barras para el volumen y ventanitas para lo que tiene más detalle. Nada se
    /// entiende solo por el color: lo elegido lleva "✓" y los interruptores dicen "SÍ" o "NO". Todo del tamaño de un botón.
    /// </summary>
    public static partial class Pieces
    {
        /// <summary>Lo que mide un interruptor.</summary>
        private const int SwitchWidth = 230;

        /// <summary>El alto de la foto en la tarjeta del día o de la noche.</summary>
        private const int ModePhoto = 320;

        /// <summary>Una tarjeta de Configuración: agrupa filas de un mismo tema.</summary>
        public static RectTransform SettingsCard(Transform parent, string name)
        {
            RectTransform card = UiFactory.Column(parent, name, 0, 0);
            card.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(40, 40, 12, 12);
            RoundedCard(card, Theme.Card);
            return card;
        }

        /// <summary>La raya fina entre dos filas de una tarjeta.</summary>
        public static void SettingRule(Transform parent) => RuleOf(parent, Theme.Rule, ThinLine);

        /// <summary>
        /// Una fila: su ícono (si tiene), el nombre y debajo, si hace falta, qué hace. El control se agrega a la derecha
        /// en lo que devuelve.
        /// </summary>
        public static RectTransform SettingRow(Transform parent, string? icon, string title, string? line = null)
        {
            RectTransform row = Line(parent, title);
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 32;
            layout.padding = new RectOffset(0, 0, 16, 16);
            row.gameObject.AddComponent<LayoutElement>().minHeight = ButtonHeight + 32;
            if (icon != null)
            {
                Icons.Place(row, icon, 68f, Theme.Ink);
            }

            RectTransform words = UiFactory.Column(row, "Palabras", 0, 2);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, title, TextSize.Emphasis, Theme.Ink, FontStyles.Bold);
            if (!string.IsNullOrEmpty(line))
            {
                UiFactory.Label(words, line!, TextSize.Note, Theme.MutedInk);
            }

            return row;
        }

        /// <summary>Una fila que abre una ventanita: a la derecha, cómo está hoy y la flecha.</summary>
        public static void SettingDoor(Transform parent, string icon, string title, string value, UnityAction open)
        {
            RectTransform row = SettingRow(parent, icon, title);
            Image touch = row.gameObject.AddComponent<Image>();
            touch.color = Color.clear;
            Button button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = touch;
            button.onClick.AddListener(() =>
            {
                Sounds.Play(Sound.PageTurn);
                open();
            });
            TextMeshProUGUI now = UiFactory.Label(row, value, TextSize.Body, Theme.MutedInk);
            now.alignment = TextAlignmentOptions.Right;
            KeepWhole(now);
            KeepWhole(UiFactory.Label(row, "›", TextSize.BigTitle, Theme.Ink, FontStyles.Bold));
        }

        /// <summary>
        /// El volumen en una barra que se arrastra o se toca, con cuatro lugares (apagado, bajo, medio, alto). Al
        /// moverla suena con el volumen nuevo (idea 81) y en apagado el ícono sale tachado.
        /// </summary>
        public static void SettingVolume(Transform parent, string icon, string iconOff, string title, int level, int top, UnityAction<int> changed)
        {
            RectTransform row = Line(parent, title);
            row.GetComponent<HorizontalLayoutGroup>().spacing = 32;
            row.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(0, 0, 8, 8);
            Image mark = Icons.Place(row, level > 0 ? icon : iconOff, 68f, Theme.Ink);
            TextMeshProUGUI name = UiFactory.Label(row, title, TextSize.Emphasis, Theme.Ink, FontStyles.Bold);
            LayoutElement nameSize = name.gameObject.AddComponent<LayoutElement>();
            nameSize.minWidth = nameSize.preferredWidth = Settings.Scaled(VolumeName);

            RectTransform rail = UiFactory.Child(row, "Barra");
            LayoutElement railSize = rail.gameObject.AddComponent<LayoutElement>();
            railSize.flexibleWidth = 1;
            railSize.minHeight = railSize.preferredHeight = ButtonHeight;
            // Toda la altura de la fila responde al dedo, no solo la línea.
            Image touch = rail.gameObject.AddComponent<Image>();
            touch.color = Color.clear;
            // La perilla llega justo al borde de la fila, sin salirse. Lo lleno va dentro de la línea, para tener su alto.
            RectTransform room = UiFactory.Child(rail, "Recorrido");
            UiFactory.Stretch(room);
            room.offsetMin = new Vector2(VolumeKnob / 2f, 0f);
            room.offsetMax = new Vector2(-VolumeKnob / 2f, 0f);
            RectTransform track = UiFactory.Child(room, "Linea");
            track.anchorMin = new Vector2(0f, 0.5f);
            track.anchorMax = new Vector2(1f, 0.5f);
            track.sizeDelta = new Vector2(0f, 30f);
            UiFactory.RoundedImage(track.gameObject, Theme.Option).raycastTarget = false;
            RectTransform fill = UiFactory.Child(track, "Lleno");
            UiFactory.Stretch(fill);
            UiFactory.RoundedImage(fill.gameObject, Theme.LetterChosen).raycastTarget = false;

            RectTransform knob = UiFactory.Child(room, "Perilla");
            knob.sizeDelta = new Vector2(VolumeKnob, VolumeKnob - ButtonHeight);
            Image ring = knob.gameObject.AddComponent<Image>();
            ring.sprite = Icons.Get(Icons.Disc);
            ring.color = Theme.LetterChosen;
            RectTransform inside = UiFactory.Child(knob, "Centro");
            UiFactory.Stretch(inside);
            inside.offsetMin = new Vector2(14f, 14f);
            inside.offsetMax = new Vector2(-14f, -14f);
            Image center = inside.gameObject.AddComponent<Image>();
            center.sprite = Icons.Get(Icons.Disc);
            center.color = Theme.Card;
            center.raycastTarget = false;

            Slider slider = rail.gameObject.AddComponent<Slider>();
            slider.targetGraphic = ring;
            slider.fillRect = fill;
            slider.handleRect = knob;
            slider.direction = Slider.Direction.LeftToRight;
            slider.wholeNumbers = true;
            slider.minValue = 0;
            slider.maxValue = top;
            slider.SetValueWithoutNotify(level);
            slider.onValueChanged.AddListener(value =>
            {
                int now = Mathf.RoundToInt(value);
                mark.sprite = Icons.Get(now > 0 ? icon : iconOff);
                changed(now);
            });
        }

        /// <summary>El ancho del nombre delante de una barra de volumen, para que todas empiecen en el mismo lugar.</summary>
        private const int VolumeName = 220;

        private const float VolumeKnob = 88f;

        /// <summary>
        /// El interruptor: una píldora con "SÍ" o "NO" escrito adentro y la bolita al lado que corresponde. Encendido
        /// va relleno; apagado, solo el borde. Se toca entero.
        /// </summary>
        public static Button SettingSwitch(Transform parent, bool on, string yes, string no, UnityAction<bool> changed)
        {
            RectTransform pill = UiFactory.Child(parent, "Interruptor");
            RoundedCard(pill, on ? Theme.LetterChosen : Theme.MutedInk);
            LayoutElement size = pill.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = SwitchWidth;
            size.minHeight = size.preferredHeight = ButtonHeight;
            Button button = pill.gameObject.AddComponent<Button>();
            button.targetGraphic = pill.GetComponent<Image>();
            button.onClick.AddListener(() =>
            {
                Sounds.Play(Sound.PencilTap);
                changed(!on);
            });

            if (!on)
            {
                RectTransform hollow = UiFactory.Child(pill, "Hueco");
                hollow.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                UiFactory.Stretch(hollow);
                hollow.offsetMin = new Vector2(6f, 6f);
                hollow.offsetMax = new Vector2(-6f, -6f);
                RoundedCard(hollow, Theme.Card);
                hollow.GetComponent<Image>().raycastTarget = false;
            }

            HorizontalLayoutGroup layout = pill.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(22, 22, 12, 12);
            layout.spacing = 16;
            layout.childAlignment = on ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            Color ink = on ? Theme.LetterChosenInk : Theme.MutedInk;
            if (on)
            {
                SwitchWord(pill, yes, ink);
            }

            // Apagado, la bolita va primero (a la izquierda), como un interruptor de verdad.
            Icons.Place(pill, Icons.Disc, 80f, ink);
            if (!on)
            {
                SwitchWord(pill, no, ink);
            }

            return button;
        }

        private static void SwitchWord(Transform pill, string text, Color ink)
        {
            TextMeshProUGUI word = UiFactory.Label(pill, text, TextSize.Note, ink, FontStyles.Bold);
            word.alignment = TextAlignmentOptions.Center;
            KeepWhole(word);
        }

        /// <summary>
        /// Una ficha que se toca para elegirla: elegida va rellena y con "✓". Debajo, si hace falta, una línea chica
        /// (cuántas veces te detuvo ese tema, o "Al diario").
        /// </summary>
        public static void SettingChip(Transform parent, string title, string? line, bool on, UnityAction tapped)
        {
            RectTransform chip = UiFactory.Column(parent, title, 20, 2);
            RoundedCard(chip, on ? Theme.LetterChosen : Theme.Option);
            chip.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            LayoutElement size = chip.gameObject.AddComponent<LayoutElement>();
            size.minHeight = ButtonHeight;
            // Todas del mismo ancho, sin importar lo largo del nombre.
            size.minWidth = 0;
            size.preferredWidth = 0;
            size.flexibleWidth = 1;
            Color ink = on ? Theme.LetterChosenInk : Theme.Ink;
            UiFactory.Label(chip, (on ? "✓ " : string.Empty) + title, TextSize.Body, ink, FontStyles.Bold).alignment = TextAlignmentOptions.Center;
            if (line != null)
            {
                UiFactory.Label(chip, line, TextSize.Note, ink).alignment = TextAlignmentOptions.Center;
            }

            Button button = chip.gameObject.AddComponent<Button>();
            button.targetGraphic = chip.GetComponent<Image>();
            button.onClick.AddListener(() =>
            {
                Sounds.Play(Sound.PencilTap);
                tapped();
            });
        }

        /// <summary>Una fila de fichas del mismo ancho.</summary>
        public static RectTransform ChipRow(Transform parent)
        {
            RectTransform row = Line(parent, "Fichas");
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 20;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            return row;
        }

        /// <summary>Deja los botones de una fila del mismo ancho, sin importar lo largo de su texto.</summary>
        public static void SameWidth(RectTransform row)
        {
            foreach (Button button in row.GetComponentsInChildren<Button>())
            {
                LayoutElement size = button.GetComponent<LayoutElement>();
                size.preferredWidth = 1;
                size.flexibleWidth = 1;
            }
        }

        /// <summary>
        /// El día o la noche con una foto de tu casa (idea 82): así se ve antes de elegir. El elegido lleva borde
        /// amarillo y "✓".
        /// </summary>
        public static void ModeCard(Transform parent, string icon, string name, Texture? photo, bool night, bool chosen, UnityAction pick)
        {
            RectTransform card = UiFactory.Column(parent, name, 12, 0);
            // Esquinas chicas: así la foto no se sale del borde.
            UiFactory.RoundedImage(card.gameObject, chosen ? Theme.Accent : Theme.Rule);
            LayoutElement size = card.gameObject.AddComponent<LayoutElement>();
            size.preferredWidth = 1;
            size.flexibleWidth = 1;
            Button button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = card.GetComponent<Image>();
            button.onClick.AddListener(pick);

            RectTransform view = UiFactory.Child(card, "Tu casa");
            view.gameObject.AddComponent<LayoutElement>().preferredHeight = ModePhoto;
            RawImage picture = view.gameObject.AddComponent<RawImage>();
            picture.texture = photo;
            picture.color = photo != null ? Color.white : Theme.DaySample;
            picture.raycastTarget = false;
            if (night)
            {
                RectTransform shade = UiFactory.Child(view, "Noche");
                UiFactory.Stretch(shade);
                Image dark = shade.gameObject.AddComponent<Image>();
                dark.color = Theme.CoverNight;
                dark.raycastTarget = false;
            }

            Color ink = night ? Theme.BrandInk : Theme.AccentText;
            RectTransform foot = Line(card, "Nombre");
            foot.gameObject.AddComponent<Image>().color = night ? Theme.Brand : Theme.DaySample;
            HorizontalLayoutGroup across = foot.GetComponent<HorizontalLayoutGroup>();
            across.padding = new RectOffset(28, 28, 24, 24);
            Icons.Place(foot, icon, 60f, ink);
            UiFactory.Label(foot, name, TextSize.Emphasis, ink, FontStyles.Normal, Face.Title).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            // El lugar del ✓ existe en las dos, para que midan lo mismo.
            TextMeshProUGUI mark = UiFactory.Label(foot, "✓", TextSize.Emphasis, ink, FontStyles.Bold);
            KeepWhole(mark);
            mark.enabled = chosen;
        }

        /// <summary>La muestra de Ver y oír mejor: una frase, lo que sube y lo que baja y una nota a mano, que cambian en vivo.</summary>
        public static void ReadingSample(Transform parent, string text, string gain, string loss, string note)
        {
            RectTransform sample = UiFactory.Column(parent, "Muestra", 32, 6);
            RoundedCard(sample, Theme.Option);
            UiFactory.Label(sample, text, TextSize.Subtitle, Theme.Ink);
            RectTransform moved = Line(sample, "Lo que cambia");
            KeepWhole(UiFactory.Label(moved, "▲ " + gain, TextSize.Body, Theme.Good, FontStyles.Bold));
            KeepWhole(UiFactory.Label(moved, "▼ " + loss, TextSize.Body, Theme.Bad, FontStyles.Bold));
            TextMeshProUGUI hand = UiFactory.Label(moved, note, TextSize.Handwriting, Theme.Ink, FontStyles.Normal, Face.Hand);
            hand.alignment = TextAlignmentOptions.Right;
            hand.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        }

        /// <summary>
        /// Una ventanita centrada sobre la hoja oscurecida, con su título y su ×. Mide lo que mide su contenido y, si no
        /// cabe, se desliza por dentro. Tocar afuera la cierra. Devuelve la capa y la columna para llenar; al terminar
        /// se llama a <see cref="FitWindow"/>.
        /// </summary>
        public static (RectTransform Layer, RectTransform Body) SettingsWindow(Transform parent, string title, UnityAction close)
        {
            RectTransform layer = UiFactory.Overlay(parent, title, Color.clear);
            RectTransform shade = UiFactory.Child(layer, "Afuera");
            shade.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiFactory.Stretch(shade);
            shade.gameObject.AddComponent<FullBleed>();
            shade.gameObject.AddComponent<Image>().color = Theme.Shade;
            Button outside = shade.gameObject.AddComponent<Button>();
            outside.transition = Selectable.Transition.None;
            outside.onClick.AddListener(close);

            VerticalLayoutGroup center = layer.gameObject.AddComponent<VerticalLayoutGroup>();
            center.padding = new RectOffset(44, 44, 60, 60);
            center.childAlignment = TextAnchor.MiddleCenter;
            center.childControlWidth = true;
            center.childControlHeight = true;
            center.childForceExpandWidth = true;
            center.childForceExpandHeight = false;

            RectTransform box = UiFactory.Column(layer, "Ventanita", 0, 20);
            box.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(48, 48, 36, 44);
            RoundedCard(box, Theme.Card);

            RectTransform head = Line(box, "Titulo");
            UiFactory.Label(head, title, TextSize.BigTitle, Theme.Ink, FontStyles.Normal, Face.Title)
                .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            RoundButton(head, "×", Theme.Option, close);

            RectTransform body = UiFactory.ScrollColumn(box, "Lo de adentro", 0, 20);
            body.parent!.parent!.GetComponent<Image>().color = Color.clear;
            return (layer, body);
        }

        /// <summary>Deja la ventanita del alto de lo que tiene adentro.</summary>
        public static void FitWindow(RectTransform layer, RectTransform body)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(layer);
            LayoutRebuilder.ForceRebuildLayoutImmediate(body);
            LayoutElement room = body.parent!.parent!.GetComponent<LayoutElement>();
            room.flexibleHeight = 0;
            room.preferredHeight = body.rect.height;
            LayoutRebuilder.ForceRebuildLayoutImmediate(layer);
        }

        /// <summary>Un botón redondo con una sola seña (volver, cerrar).</summary>
        public static void RoundButton(Transform parent, string sign, Color color, UnityAction onClick)
        {
            RectTransform round = UiFactory.Child(parent, sign);
            Image back = round.gameObject.AddComponent<Image>();
            back.sprite = Icons.Get(Icons.Disc);
            back.color = color;
            LayoutElement size = round.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = size.minHeight = size.preferredHeight = ButtonHeight;
            Button button = round.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.onClick.AddListener(onClick);
            TextMeshProUGUI mark = UiFactory.Label(round, sign, TextSize.BigTitle, Theme.Ink, FontStyles.Bold);
            UiFactory.Stretch(mark.rectTransform);
            mark.alignment = TextAlignmentOptions.Center;
        }
    }
}
