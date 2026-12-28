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
    /// entiende solo por el color: lo elegido lleva "✓" y los interruptores dicen "Sí" o "No". Todo del tamaño de un botón.
    /// </summary>
    public static partial class Pieces
    {
        /// <summary>Lo que mide un interruptor.</summary>
        private const int SwitchWidth = 227;

        /// <summary>El alto de la foto en la tarjeta del día o de la noche.</summary>
        private const int ModePhoto = 327;

        /// <summary>Una tarjeta de Configuración: agrupa filas de un mismo tema.</summary>
        public static RectTransform SettingsCard(Transform parent, string name)
        {
            RectTransform card = UiFactory.Column(parent, name, 0, 0);
            card.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(39, 39, 28, 28);
            Soft(card.gameObject, Theme.Card);
            return card;
        }

        /// <summary>La raya fina entre dos filas de una tarjeta.</summary>
        public static void SettingRule(Transform parent) => RuleOf(parent, Theme.Rule, ThinLine);

        /// <summary>
        /// Una fila: su ícono (si tiene), el nombre y debajo, si hace falta, qué hace. El control se agrega a la derecha
        /// en lo que devuelve.
        /// </summary>
        /// <param name="height">El alto de la fila; en cero, el de una fila que se abre o de una con dos líneas.</param>
        public static RectTransform SettingRow(Transform parent, string? icon, string title, string? line = null, int height = 0)
        {
            RectTransform row = Line(parent, title);
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 33;
            if (line != null)
            {
                // Con letra más grande o varias líneas, el texto no toca las rayas.
                layout.padding = new RectOffset(0, 0, 22, 22);
            }

            row.gameObject.AddComponent<LayoutElement>().minHeight = height > 0 ? height : line == null ? 161 : 183;
            if (icon != null)
            {
                Icons.Place(row, icon, 72f, Theme.Ink);
            }

            RectTransform words = UiFactory.Column(row, "Palabras", 0, 2);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, title, TextSize.Row, Theme.Ink, FontStyles.Bold);
            if (!string.IsNullOrEmpty(line))
            {
                UiFactory.Label(words, line!, TextSize.Emphasis, Theme.MutedInk);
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
            TextMeshProUGUI now = UiFactory.Label(row, value, TextSize.Emphasis, Theme.MutedInk);
            now.alignment = TextAlignmentOptions.Right;
            KeepWhole(now);
            Icons.Place(row, Icons.Next, 55f, Theme.MutedInk);
        }

        /// <summary>
        /// El volumen en una barra que se arrastra o se toca, con cuatro lugares (apagado, bajo, medio, alto). Al
        /// moverla suena con el volumen nuevo (idea 81) y en apagado el ícono sale tachado.
        /// </summary>
        public static void SettingVolume(Transform parent, string icon, string iconOff, string title, int level, int top, UnityAction<int> changed)
        {
            RectTransform row = Line(parent, title);
            row.GetComponent<HorizontalLayoutGroup>().spacing = 33;
            row.gameObject.AddComponent<LayoutElement>().minHeight = 139;
            Image mark = Icons.Place(row, level > 0 ? icon : iconOff, 72f, Theme.Ink);
            TextMeshProUGUI name = UiFactory.Label(row, title, TextSize.Row, Theme.Ink, FontStyles.Bold);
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
            // La línea llega a los dos bordes de la fila; lo que sobra a cada lado queda siempre bajo la perilla.
            track.sizeDelta = new Vector2(VolumeKnob, 33f);
            Soft(track.gameObject, Theme.BarBack, 16f).raycastTarget = false;
            RectTransform fill = UiFactory.Child(track, "Lleno");
            UiFactory.Stretch(fill);
            Soft(fill.gameObject, Theme.LetterChosen, 16f).raycastTarget = false;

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
            center.color = Theme.KnobCenter;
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
        private const int VolumeName = 216;

        private const float VolumeKnob = 88f;

        /// <summary>
        /// El interruptor: una píldora con "Sí" o "No" escrito adentro y la bolita al lado que corresponde. Encendido
        /// va relleno; apagado, solo el borde. Se toca entero.
        /// </summary>
        public static Button SettingSwitch(Transform parent, bool on, string yes, string no, UnityAction<bool> changed)
        {
            RectTransform pill = UiFactory.Child(parent, "Interruptor");
            Soft(pill.gameObject, on ? Theme.SoftButton : Theme.MutedInk, ButtonHeight / 2f);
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
                Soft(hollow.gameObject, Theme.Card, (ButtonHeight / 2f) - 6f);
                hollow.GetComponent<Image>().raycastTarget = false;
            }

            HorizontalLayoutGroup layout = pill.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(20, 20, 12, 12);
            layout.spacing = 22;
            layout.childAlignment = on ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            Color ink = on ? Theme.SoftButtonInk : Theme.MutedInk;
            if (on)
            {
                SwitchWord(pill, yes, ink);
            }

            // Apagado, la bolita va primero (a la izquierda), como un interruptor de verdad.
            Icons.Place(pill, Icons.Disc, 83f, ink);
            if (!on)
            {
                SwitchWord(pill, no, Theme.Ink);
            }

            return button;
        }

        private static void SwitchWord(Transform pill, string text, Color ink)
        {
            TextMeshProUGUI word = UiFactory.Label(pill, text, TextSize.Emphasis, ink, FontStyles.Bold);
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
            Image back = on ? Soft(chip.gameObject, Theme.SoftButton, CoverCorner) : Outlined(chip);
            chip.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            LayoutElement size = chip.gameObject.AddComponent<LayoutElement>();
            size.minHeight = 133;
            // Todas del mismo ancho, sin importar lo largo del nombre.
            size.minWidth = 0;
            size.preferredWidth = 0;
            size.flexibleWidth = 1;
            Color ink = on ? Theme.SoftButtonInk : Theme.Ink;
            UiFactory.Label(chip, (on ? "✓ " : string.Empty) + title, TextSize.Emphasis, ink, FontStyles.Bold).alignment = TextAlignmentOptions.Center;
            if (line != null)
            {
                UiFactory.Label(chip, line, TextSize.Note, ink).alignment = TextAlignmentOptions.Center;
            }

            Button button = chip.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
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
            layout.spacing = 22;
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
            int thick = chosen ? 11 : 4;
            RectTransform card = UiFactory.Column(parent, name, thick, 0);
            Image edge = Soft(card.gameObject, chosen ? Theme.Accent : Theme.PanelLine, ModeCorner);
            LayoutElement size = card.gameObject.AddComponent<LayoutElement>();
            size.preferredWidth = 1;
            size.flexibleWidth = 1;
            size.minHeight = size.preferredHeight = 471;
            Button button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = edge;
            button.onClick.AddListener(pick);

            // Lo de adentro se recorta con las mismas esquinas del borde.
            RectTransform inside = UiFactory.Column(card, "Adentro", 0, 0);
            inside.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;
            Soft(inside.gameObject, night ? Theme.Brand : Theme.DaySample, ModeCorner - thick).raycastTarget = false;
            inside.gameObject.AddComponent<Mask>();

            RectTransform view = UiFactory.Child(inside, "Tu casa");
            view.gameObject.AddComponent<LayoutElement>().preferredHeight = ModePhoto;
            CoverImage(view, "Foto", photo, 0.5f);
            if (night)
            {
                RectTransform shade = UiFactory.Child(view, "Noche");
                UiFactory.Stretch(shade);
                Image dark = shade.gameObject.AddComponent<Image>();
                dark.color = Theme.CoverNight;
                dark.raycastTarget = false;
            }

            Color ink = night ? Theme.BrandInk : Theme.AccentText;
            RectTransform foot = Line(inside, "Nombre");
            foot.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;
            HorizontalLayoutGroup across = foot.GetComponent<HorizontalLayoutGroup>();
            across.padding = new RectOffset(33, 33, 0, 0);
            across.spacing = 22;
            Icons.Place(foot, icon, 64f, ink);
            UiFactory.Label(foot, name, TextSize.Title, ink, FontStyles.Normal, Face.Title).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            // El lugar del ✓ existe en las dos, para que midan lo mismo.
            TextMeshProUGUI mark = UiFactory.Label(foot, "✓", TextSize.Title, ink, FontStyles.Bold);
            KeepWhole(mark);
            mark.enabled = chosen;
        }

        /// <summary>Las esquinas de la tarjeta del día y de la noche.</summary>
        private const float ModeCorner = 44f;

        /// <summary>La muestra de Ver y oír mejor: una frase con lo que sube y lo que baja, que cambian en vivo.</summary>
        public static void ReadingSample(Transform parent, string text, string gain, string loss)
        {
            RectTransform sample = UiFactory.Column(parent, "Muestra", 39, 4);
            Soft(sample.gameObject, Theme.Background, CoverCorner);
            UiFactory.Label(sample, text, TextSize.Title, Theme.Ink);
            RectTransform moved = Line(sample, "Lo que cambia");
            moved.GetComponent<HorizontalLayoutGroup>().spacing = 14;
            KeepWhole(UiFactory.Label(moved, "▲ " + gain, TextSize.Title, Theme.Good, FontStyles.Bold));
            KeepWhole(UiFactory.Label(moved, "▼ " + loss, TextSize.Title, Theme.Bad, FontStyles.Bold));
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

            RectTransform box = UiFactory.Column(layer, "Ventanita", 0, 39);
            box.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(50, 50, 55, 55);
            Soft(box.gameObject, Theme.Card, 66f);

            RectTransform head = Line(box, "Titulo");
            UiFactory.Label(head, title, TextSize.ScreenTitle, Theme.Ink, FontStyles.Normal, Face.Title)
                .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            RoundButton(head, Icons.Cross, Theme.Background, close);

            RectTransform body = UiFactory.ScrollColumn(box, "Lo de adentro", 0, 0);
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

        /// <summary>Un botón redondo con un solo dibujo (volver, cerrar).</summary>
        public static void RoundButton(Transform parent, string icon, Color color, UnityAction onClick)
        {
            RectTransform round = UiFactory.Child(parent, icon);
            Image back = round.gameObject.AddComponent<Image>();
            back.sprite = Icons.Get(Icons.Disc);
            back.color = color;
            LayoutElement size = round.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = size.minHeight = size.preferredHeight = ButtonHeight;
            Button button = round.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.onClick.AddListener(onClick);
            Icons.Center(round, icon, 64f, Theme.Ink);
        }
    }
}
