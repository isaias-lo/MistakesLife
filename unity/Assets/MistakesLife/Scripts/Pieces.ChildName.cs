#nullable enable

using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>Las piezas de la hoja del Registro Civil para ponerle nombre a la guagua (D8-5c-2, boceto K).</summary>
    public static partial class Pieces
    {
        /// <summary>
        /// La caja de papel para escribir un nombre: del alto de un botón, con su texto de ayuda. Avisa
        /// cada vez que cambia.
        /// </summary>
        public static TMP_InputField NameBox(Transform parent, string placeholderText, int maxLetters, UnityAction<string> changed)
        {
            RectTransform box = UiFactory.Child(parent, "Escribir un nombre");
            Image back = UiFactory.RoundedImage(box.gameObject, Theme.Paper);
            LayoutElement size = box.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = UiFactory.MinButtonHeight;

            RectTransform area = UiFactory.Child(box, "Area del texto");
            UiFactory.Stretch(area);
            area.offsetMin = new Vector2(36f, 12f);
            area.offsetMax = new Vector2(-32f, -12f);
            area.gameObject.AddComponent<RectMask2D>();
            TextMeshProUGUI placeholder = UiFactory.Label(area, placeholderText, TextSize.Emphasis, Theme.PaperMutedInk);
            UiFactory.Stretch(placeholder.rectTransform);
            placeholder.alignment = TextAlignmentOptions.MidlineLeft;
            placeholder.textWrappingMode = TextWrappingModes.NoWrap;
            TextMeshProUGUI typed = UiFactory.Label(area, string.Empty, TextSize.Emphasis, Theme.PaperInk);
            UiFactory.Stretch(typed.rectTransform);
            typed.alignment = TextAlignmentOptions.MidlineLeft;
            typed.richText = false;

            TMP_InputField input = box.gameObject.AddComponent<TMP_InputField>();
            input.targetGraphic = back;
            input.textViewport = area;
            input.textComponent = typed;
            input.placeholder = placeholder;
            input.fontAsset = typed.font;
            input.pointSize = typed.fontSize;
            input.richText = false;
            input.characterLimit = maxLetters;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.onValueChanged.AddListener(changed);
            return input;
        }

        /// <summary>
        /// La inscripción de nacimiento: el papel con el nombre completo en grande (el que se está eligiendo) y,
        /// abajo, de quién es y en qué mes nació. El orden de los apellidos ya viene elegido.
        /// </summary>
        public static RectTransform BirthRecord(Transform parent, string heading, string firstName, string surnames, string line, string note)
        {
            RectTransform card = Record(parent, heading, System.Array.Empty<string>(), string.Empty);
            UiFactory.Label(card, line, TextSize.Note, Theme.PaperMutedInk, FontStyles.Normal, Face.Mono);
            TextMeshProUGUI first = UiFactory.Label(card, firstName, TextSize.BigTitle, Theme.PaperInk, FontStyles.Normal, Face.Title);
            first.richText = false;
            UiFactory.Label(card, surnames, TextSize.Title, Theme.PaperInk, FontStyles.Bold);
            UiFactory.Label(card, note, TextSize.Note, Theme.PaperMutedInk);
            return card;
        }
    }
}
