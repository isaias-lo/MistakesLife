#nullable enable

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Las piezas de Configuración (P3a, bocetos CF1 a CF7 aprobados por Isaias el 06-12-2026): la carpeta de
    /// archivador con pestañas, cada fila con su nombre, una línea que dice qué hace (idea 29) y su control,
    /// interruptores que dicen "SÍ" o "NO" adentro (nunca solo el color) y opciones con "✓" en la elegida.
    /// Todo del tamaño de un botón.
    /// </summary>
    public static partial class Pieces
    {
        /// <summary>Lo que mide un interruptor de Configuración.</summary>
        private const int SwitchWidth = 230;

        /// <summary>
        /// Las pestañas de la carpeta: la abierta del color del papel y un poco más alta; las otras más oscuras.
        /// Tocar una suena a hoja de archivador (idea 33).
        /// </summary>
        public static RectTransform FolderTabs(Transform parent, IReadOnlyList<string> names, int selected, UnityAction<int> pick)
        {
            RectTransform row = UiFactory.Child(parent, "Pestañas");
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 0, 0);
            layout.spacing = 8;
            layout.childAlignment = TextAnchor.LowerLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            for (int i = 0; i < names.Count; i++)
            {
                int index = i;
                bool open = i == selected;
                RectTransform tab = UiFactory.Child(row, names[i]);
                Image back = UiFactory.RoundedImage(tab.gameObject, open ? Theme.Paper : Theme.SettingsTab);
                UnityEngine.UI.Button button = tab.gameObject.AddComponent<UnityEngine.UI.Button>();
                button.targetGraphic = back;
                button.onClick.AddListener(() =>
                {
                    Sounds.Play(Sound.PageTurn);
                    pick(index);
                });
                LayoutElement size = tab.gameObject.AddComponent<LayoutElement>();
                size.minHeight = size.preferredHeight = open ? ButtonHeight + 16 : ButtonHeight;
                size.flexibleWidth = 1;
                TextMeshProUGUI label = UiFactory.Label(tab, names[i], TextSize.Note, open ? Theme.PaperInk : Theme.SettingsTabInk, FontStyles.Normal, Face.Title);
                UiFactory.Stretch(label.rectTransform);
                label.alignment = TextAlignmentOptions.Center;
                label.textWrappingMode = TextWrappingModes.Normal;
            }

            return row;
        }

        /// <summary>El nombre de una parte de la pestaña ("SONIDO"), en letra de máquina y apagado.</summary>
        public static TextMeshProUGUI SettingsSection(Transform parent, string title)
        {
            TextMeshProUGUI label = UiFactory.Label(parent, title, TextSize.Note, Theme.PaperMutedInk, FontStyles.UpperCase | FontStyles.Bold, Face.Mono);
            label.gameObject.AddComponent<LayoutElement>().minHeight = 70;
            label.alignment = TextAlignmentOptions.BottomLeft;
            return label;
        }

        /// <summary>
        /// Una fila de Configuración: el nombre, debajo la línea de qué hace, y a la derecha el lugar del control
        /// (lo que devuelve). Abajo, una raya fina como en una hoja.
        /// </summary>
        public static RectTransform SettingRow(Transform parent, string title, string? line)
        {
            RectTransform row = UiFactory.Child(parent, title);
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 22, 22);
            layout.spacing = 28;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            row.gameObject.AddComponent<LayoutElement>().minHeight = ButtonHeight;

            RectTransform words = UiFactory.Column(row, "Palabras", 0, 4);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, title, TextSize.Emphasis, Theme.PaperInk, FontStyles.Bold);
            if (!string.IsNullOrEmpty(line))
            {
                UiFactory.Label(words, line!, TextSize.Note, Theme.PaperMutedInk);
            }

            RectTransform rule = UiFactory.Child(row, "Raya");
            rule.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            rule.gameObject.AddComponent<Image>().color = Theme.PaperRule;
            rule.anchorMin = Vector2.zero;
            rule.anchorMax = new Vector2(1f, 0f);
            rule.offsetMin = Vector2.zero;
            rule.offsetMax = new Vector2(0f, ThinLine);
            return row;
        }

        /// <summary>
        /// El interruptor: una píldora con "SÍ" o "NO" escrito adentro y la bolita al lado que corresponde.
        /// Encendido va en Pacífico; apagado, solo el borde. Se toca entero.
        /// </summary>
        public static UnityEngine.UI.Button SettingSwitch(Transform parent, bool on, string yes, string no, UnityAction<bool> changed)
        {
            RectTransform pill = UiFactory.Child(parent, "Interruptor");
            Image back = UiFactory.RoundedImage(pill.gameObject, on ? Theme.SettingsOn : Color.clear);
            LayoutElement size = pill.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = SwitchWidth;
            size.minHeight = size.preferredHeight = ButtonHeight - 20;
            UnityEngine.UI.Button button = pill.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = back;
            button.onClick.AddListener(() =>
            {
                Sounds.Play(Sound.PencilTap);
                changed(!on);
            });

            if (!on)
            {
                RectTransform border = UiFactory.Child(pill, "Borde");
                border.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                UiFactory.Stretch(border);
                Image frame = border.gameObject.AddComponent<Image>();
                frame.sprite = Frame;
                frame.type = Image.Type.Sliced;
                frame.fillCenter = false;
                frame.color = Theme.PaperMutedInk;
                frame.raycastTarget = false;
            }

            HorizontalLayoutGroup layout = pill.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 12, 12);
            layout.spacing = 14;
            layout.childAlignment = on ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            Color ink = on ? Theme.SettingsOnInk : Theme.PaperMutedInk;
            TextMeshProUGUI word = UiFactory.Label(pill, on ? yes : no, TextSize.Note, ink, FontStyles.Normal, Face.Title);
            word.alignment = TextAlignmentOptions.Center;
            KeepWhole(word);
            RectTransform knob = UiFactory.Child(pill, "Bolita");
            Image dot = knob.gameObject.AddComponent<Image>();
            dot.sprite = Icons.Get(Icons.Disc);
            dot.color = on ? Theme.SettingsOnInk : Theme.PaperMutedInk;
            dot.raycastTarget = false;
            LayoutElement dotSize = knob.gameObject.AddComponent<LayoutElement>();
            dotSize.minWidth = dotSize.preferredWidth = 72;
            dotSize.minHeight = dotSize.preferredHeight = 72;
            if (!on)
            {
                // Apagado, la bolita va primero (a la izquierda), como un interruptor de verdad.
                knob.SetAsFirstSibling();
            }

            return button;
        }

        /// <summary>
        /// Una parte de la vida en "Qué te detiene el tiempo" (boceto CF4): una ficha del alto de un botón que se toca
        /// para encenderla o apagarla. Encendida va en Pacífico con "✓" y su nombre; apagada, solo con borde, sin ✓.
        /// Debajo, en letra chica, lo que cambia (cuántas veces te detuvo o "Al diario"): el color nunca va solo.
        /// </summary>
        public static UnityEngine.UI.Button SettingTopic(Transform parent, string title, string line, bool on, UnityAction<bool> changed)
        {
            RectTransform chip = UiFactory.Child(parent, title);
            Image back = UiFactory.RoundedImage(chip.gameObject, on ? Theme.SettingsOn : Color.clear);
            VerticalLayoutGroup layout = chip.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 14, 16);
            layout.spacing = 2;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            LayoutElement size = chip.gameObject.AddComponent<LayoutElement>();
            size.minHeight = ButtonHeight;
            // Todas del mismo ancho, sin importar lo largo del nombre.
            size.minWidth = 0;
            size.preferredWidth = 0;
            size.flexibleWidth = 1;
            if (!on)
            {
                RectTransform border = UiFactory.Child(chip, "Borde");
                border.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                UiFactory.Stretch(border);
                Image frame = border.gameObject.AddComponent<Image>();
                frame.sprite = Frame;
                frame.type = Image.Type.Sliced;
                frame.fillCenter = false;
                frame.color = Theme.PaperMutedInk;
                frame.raycastTarget = false;
            }

            Color ink = on ? Theme.SettingsOnInk : Theme.PaperMutedInk;
            TextMeshProUGUI name = UiFactory.Label(chip, (on ? "✓ " : string.Empty) + title, TextSize.Body, ink, FontStyles.Bold);
            KeepWhole(name);
            UiFactory.Label(chip, line, TextSize.Note, ink, FontStyles.Normal, Face.Mono);
            UnityEngine.UI.Button button = chip.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = back;
            button.onClick.AddListener(() =>
            {
                Sounds.Play(Sound.PencilTap);
                changed(!on);
            });
            return button;
        }

        /// <summary>
        /// Varias opciones en una franja (Apagado, Bajo, Medio, Alto): la elegida en Pacífico y con "✓"
        /// delante, las otras con su palabra. Cada una del alto de un botón.
        /// </summary>
        public static RectTransform SettingChoice(Transform parent, IReadOnlyList<string> options, int selected, UnityAction<int> pick)
        {
            RectTransform strip = UiFactory.Child(parent, "Opciones");
            Image back = UiFactory.RoundedImage(strip.gameObject, Theme.PaperOption);
            back.raycastTarget = false;
            HorizontalLayoutGroup layout = strip.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.spacing = 8;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            for (int i = 0; i < options.Count; i++)
            {
                int index = i;
                bool chosen = i == selected;
                RectTransform option = UiFactory.Child(strip, options[i]);
                Image fill = UiFactory.RoundedImage(option.gameObject, chosen ? Theme.SettingsOn : Color.clear);
                UnityEngine.UI.Button button = option.gameObject.AddComponent<UnityEngine.UI.Button>();
                button.targetGraphic = fill;
                button.onClick.AddListener(() =>
                {
                    Sounds.Play(Sound.PencilTap);
                    pick(index);
                });
                LayoutElement size = option.gameObject.AddComponent<LayoutElement>();
                size.minHeight = ButtonHeight - 16;
                size.flexibleWidth = 1;
                TextMeshProUGUI label = UiFactory.Label(option, (chosen ? "✓ " : string.Empty) + options[i], TextSize.Note,
                    chosen ? Theme.SettingsOnInk : Theme.PaperInk, chosen ? FontStyles.Bold : FontStyles.Normal);
                UiFactory.Stretch(label.rectTransform);
                label.alignment = TextAlignmentOptions.Center;
                label.margin = new Vector4(8, 0, 8, 0);
            }

            return strip;
        }

        /// <summary>Una fila que abre otra hoja: a la derecha lo que tiene elegido y la flecha.</summary>
        public static RectTransform SettingLink(Transform parent, string title, string? line, string value, UnityAction open)
        {
            RectTransform row = SettingRow(parent, title, line);
            Image touch = row.gameObject.AddComponent<Image>();
            touch.color = Color.clear;
            UnityEngine.UI.Button button = row.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = touch;
            button.onClick.AddListener(() =>
            {
                Sounds.Play(Sound.PageTurn);
                open();
            });
            TextMeshProUGUI chosen = UiFactory.Label(row, value + "  ›", TextSize.Body, Theme.PaperInk);
            chosen.alignment = TextAlignmentOptions.Right;
            KeepWhole(chosen);
            return row;
        }

        /// <summary>Una fila que solo informa (el idioma, la versión): el valor a la derecha, sin flecha.</summary>
        public static RectTransform SettingInfo(Transform parent, string title, string? line, string value)
        {
            RectTransform row = SettingRow(parent, title, line);
            TextMeshProUGUI chosen = UiFactory.Label(row, value, TextSize.Body, Theme.PaperInk, FontStyles.Normal, Face.Mono);
            chosen.alignment = TextAlignmentOptions.Right;
            KeepWhole(chosen);
            return row;
        }

        /// <summary>
        /// La muestra del diario de Ver mejor (idea 27): un recorte de papel claro con una línea de la vida y
        /// una anotación corta a mano, que cambia en vivo al cambiar la letra.
        /// </summary>
        public static RectTransform ReadingSample(Transform parent, string kicker, string text, string note, string gain, string loss)
        {
            RectTransform slip = UiFactory.Column(parent, "Muestra", 40, 12, Theme.SettingsSample);
            slip.localEulerAngles = new Vector3(0f, 0f, -0.6f);
            UiFactory.Label(slip, kicker, TextSize.Note, Theme.PaperMutedInk, FontStyles.Normal, Face.Mono);
            UiFactory.Label(slip, text, TextSize.Subtitle, Theme.PaperInk);

            // Lo que ganas (verde) y lo que se va (rojo), con flecha además del color: así se ve en vivo
            // cómo los deja el filtro para daltonismo (idea 35).
            RectTransform money = UiFactory.Child(slip, "Plata");
            HorizontalLayoutGroup moneyLayout = money.gameObject.AddComponent<HorizontalLayoutGroup>();
            moneyLayout.spacing = 16;
            moneyLayout.childControlWidth = moneyLayout.childControlHeight = true;
            moneyLayout.childForceExpandWidth = moneyLayout.childForceExpandHeight = false;
            MomentTag(money, gain, Theme.Good, Theme.GoodBandInk);
            MomentTag(money, loss, Theme.Bad, Theme.GoodBandInk);
            TextMeshProUGUI hand = UiFactory.Label(slip, note, TextSize.Handwriting, Theme.Bad, FontStyles.Normal, Face.Hand);
            hand.alignment = TextAlignmentOptions.Right;
            return slip;
        }

        /// <summary>
        /// La muestra de un tema (Oscuro, Claro) en Básico: el fondo, un papel encima con la raya amarilla y su
        /// nombre. La elegida lleva el timbre ELEGIDO; la que todavía no existe, el timbre PRONTO y no se puede tocar (sin apagarla, para que se lea).
        /// </summary>
        public static UnityEngine.UI.Button ThemeSample(Transform parent, string name, Color background, Color paper, string? stamp, bool chosen, bool available, UnityAction pick)
        {
            RectTransform card = UiFactory.Column(parent, name, 20, 14, chosen ? Theme.SettingsOn : Theme.PaperOption);
            card.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UnityEngine.UI.Button button = card.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = card.GetComponent<Image>();
            button.onClick.AddListener(pick);
            button.interactable = available;

            RectTransform view = UiFactory.Child(card, "Vista");
            view.gameObject.AddComponent<Image>().color = background;
            view.gameObject.AddComponent<LayoutElement>().minHeight = 150;
            RectTransform sheet = UiFactory.Child(view, "Papel");
            sheet.gameObject.AddComponent<Image>().color = paper;
            sheet.anchorMin = new Vector2(0.1f, 0f);
            sheet.anchorMax = new Vector2(0.75f, 0.8f);
            sheet.offsetMin = sheet.offsetMax = Vector2.zero;
            RectTransform stripe = UiFactory.Child(sheet, "Raya");
            stripe.gameObject.AddComponent<Image>().color = Theme.Accent;
            stripe.anchorMin = new Vector2(0.12f, 0.62f);
            stripe.anchorMax = new Vector2(0.6f, 0.74f);
            stripe.offsetMin = stripe.offsetMax = Vector2.zero;

            UiFactory.Label(card, name, TextSize.Emphasis, chosen ? Theme.SettingsOnInk : Theme.PaperInk, FontStyles.Normal, Face.Title);
            if (stamp != null)
            {
                Stamp(card, stamp, new Vector2(1f, 1f), new Vector2(10f, 14f), chosen ? Theme.SettingsOnInk : Theme.PaperInk,
                    chosen ? Theme.SettingsOn : Theme.Paper, Face.Mono);
            }

            return button;
        }

        /// <summary>
        /// La caja del buscador de Configuración (idea 31, de los ajustes de Android): papel con la lupa a la
        /// izquierda y lo que escribes en letra grande. Avisa cada vez que cambia lo escrito.
        /// </summary>
        public static TMP_InputField SettingsSearchBox(Transform parent, string placeholderText, UnityAction<string> changed)
        {
            RectTransform box = UiFactory.Child(parent, "Buscar un ajuste");
            Image back = UiFactory.RoundedImage(box.gameObject, Theme.Paper);
            LayoutElement size = box.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = UiFactory.MinButtonHeight;
            Image glass = Icons.Place(box, Icons.Search, 52f, Theme.PaperInk);
            glass.raycastTarget = false;
            RectTransform glassRect = glass.rectTransform;
            glassRect.anchorMin = glassRect.anchorMax = new Vector2(0f, 0.5f);
            glassRect.pivot = new Vector2(0f, 0.5f);
            glassRect.anchoredPosition = new Vector2(32f, 0f);

            RectTransform area = UiFactory.Child(box, "Area del texto");
            UiFactory.Stretch(area);
            area.offsetMin = new Vector2(108f, 12f);
            area.offsetMax = new Vector2(-32f, -12f);
            area.gameObject.AddComponent<RectMask2D>();
            TextMeshProUGUI placeholder = UiFactory.Label(area, placeholderText, TextSize.Emphasis, Theme.PaperMutedInk);
            UiFactory.Stretch(placeholder.rectTransform);
            placeholder.alignment = TextAlignmentOptions.MidlineLeft;
            placeholder.textWrappingMode = TextWrappingModes.NoWrap;
            TextMeshProUGUI typed = UiFactory.Label(area, string.Empty, TextSize.Emphasis, Theme.PaperInk);
            UiFactory.Stretch(typed.rectTransform);
            typed.alignment = TextAlignmentOptions.MidlineLeft;

            TMP_InputField input = box.gameObject.AddComponent<TMP_InputField>();
            input.targetGraphic = back;
            input.textViewport = area;
            input.textComponent = typed;
            input.placeholder = placeholder;
            input.fontAsset = typed.font;
            input.pointSize = typed.fontSize;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.onValueChanged.AddListener(changed);
            return input;
        }

        /// <summary>
        /// Un ajuste encontrado por el buscador: su nombre, en qué pestaña y parte está, y una flecha. Se toca para
        /// ir a esa fila.
        /// </summary>
        public static RectTransform SettingFound(Transform parent, string title, string where, UnityAction onClick)
        {
            RectTransform row = SettingRow(parent, title, where);
            TextMeshProUGUI arrow = UiFactory.Label(row, "›", TextSize.BigTitle, Theme.PaperInk, FontStyles.Bold);
            arrow.alignment = TextAlignmentOptions.Center;
            Image touch = row.gameObject.AddComponent<Image>();
            touch.color = Color.clear;
            UnityEngine.UI.Button button = row.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = touch;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(onClick);
            return row;
        }
    }
}
